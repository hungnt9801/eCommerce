# `ACC-001` — Xuất liệu kế toán Excel/CSV

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `ACC-001` |
| **Module** | **AccountingHub** — khuôn mới `modules/AccountingHub/eCommerce.AccountingHub.*` |
| **Giai đoạn** | **GĐ3 — Điều hành** (`docs/implementation-plan.md:114`) |
| **Ưu tiên** | **Must have** — là một trong **6** tài liệu GĐ3 |
| **Trạng thái** | 🟡 `Draft` — chờ review · 🔴 **mã đỏ cứng** (`docs/agents/uy-quyen-chu-du-an.md` §2.1): **không** tạm duyệt; người + kế toán ký **một lần** ở hàng `T-n` (`D-561` ②) — câu hỏi kế toán gom ở §15.1a |
| **Người viết / người review** | *(điền)* / **Kế toán trưởng + Kiến trúc trưởng** |
| **Phiên bản / ngày** | `v0.10 — 21/12/2026` (v0.1: 13/10/2026; v0.2–v0.4: 24/11/2026; v0.5–v0.6: 20/12/2026; v0.7–v0.9: 21/12/2026 — lịch sử §15.4) |
| **Tài liệu liên quan** | `REP-001` (read-model — **tài liệu nền bắt buộc**) · `REP-002` · `REP-003` · `PRC-001` (giá vốn — `D-186`) · `XC-001` (Money/làm tròn) · `XC-002` (outbox/inbox) · `XC-003` (khoá phân tán) · `XC-004` (phân quyền/tenant) · `XC-005` (log/metric) · `XC-006` (thuế GTGT + Mẫu 01) · `EINV-001` · `EINV-002` · `SAL-002` · `SAL-003` · `SHP-002` · `NOT-002` · `LOY-001` · `docs/implementation-plan.md` · `docs/structure-and-techstack.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `ACC-001` chốt **cách hệ thống bàn giao số liệu cho kế toán** dưới dạng **file** (CSV trước, XLSX sau): ai được xuất, xuất **từ nguồn nào**, file gồm những cột gì, **bảo đảm gì** để kế toán tin được con số, và **lưu vết** ra sao khi cơ quan thuế/kiểm toán hỏi lại.

**Nguyên tắc gốc — điều quyết định toàn bộ thiết kế:** kế toán **không** nhận "số liệu sống". Kế toán nhận **một file bất biến, có băm (hash), gắn với một kỳ đã chốt**. Nếu lần xuất sau cho ra con số khác lần trước mà không ai giải thích được thì đó là **thảm hoạ giải trình**, không phải "báo cáo bị lệch".

**Vì sao phải có tài liệu này (yêu cầu đã chốt ở kế hoạch):**

| Nguồn | Yêu cầu nguyên văn |
|---|---|
| `docs/implementation-plan.md:215` | `AccountingHub` — xuất liệu kế toán **Excel/CSV trước** (Bravo/MISA công bố hỗ trợ), API sau. **DoD:** *"File xuất được kiểm tra bằng **1 kế toán thật**; có **test đối chiếu tổng**"* |
| `docs/implementation-plan.md:441` | `ACC-001` — Xuất liệu kế toán Excel/CSV |
| `docs/structure-and-techstack.md:78` | `AccountingHub/  B6  xuất liệu kế toán (Excel/CSV trước, API sau)  (P3)` |
| `docs/business-modules-proposal.md:94` | MISA/Bravo/Fast **không công bố spec .NET**; **Bravo chính thức hỗ trợ Excel/CSV** ⇒ `P3` |
| `docs/features/reporting/rep-001-read-model-job-tong-hop.md:59` | ❌ **Định dạng file xuất kế toán** (Excel/CSV, **ánh xạ tài khoản**, Mẫu 01) — **thuộc `ACC-001`**. `REP-001` **chỉ cấp số liệu** qua API |
| `docs/features/reporting/rep-001-read-model-job-tong-hop.md:746` | *"Đường 'ra ngoài' duy nhất là **file xuất kế toán**, và việc đó do `ACC-001` làm (dựa trên `IReportFactReader`)"* |
| `docs/features/cross-cutting/XC-006-phan-loai-thue-gtgt.md:549` | Hệ thống **phải xuất được dữ liệu Mẫu 01** (thuộc `EINV-001`/`ACC-001`) — do NĐ 174/2025 yêu cầu kê khai **Mẫu số 01 Phụ lục III** |

**Hiện trạng thật của code (đã kiểm bằng `read`/`grep`/`glob` trên repo `D:\Projects\Tools\eCommerce` — không viết theo trí nhớ):**

| Hạng mục | Hiện trạng | Bằng chứng |
|---|---|---|
| Module `AccountingHub` | ❌ **chưa có trong code** — đo 20/12/2026: **0** symbol `AccountingHub`/`AccExportRuns`/`IReportFactReader` | `codegraph_explore` (mục "Đối chiếu", dòng nguồn) |
| App service xuất file | ❌ **chưa có trong code** — `0` kết quả khi tìm `Export`, `IRemoteStreamContent` trên `*.cs` | `grep` toàn repo `*.cs` |
| **Thư viện Excel/CSV** | ❌ **chưa có gói nào** — `Directory.Packages.props` **0** gói `ClosedXML`/`EPPlus`/`CsvHelper`/`MiniExcel`/`OpenXml` | `Directory.Packages.props:21-99` |
| Module `Reporting` + read-model | 🔶 **một phần** — 4 bảng `Rpt*` (`RptFactSalesLines`, `RptFactInventorySnapshots`, `RptAggDailySales`, `RptWatermarks`) + worker; ✅ **`RepPeriodClose` đã có** (as-built `WP-26`: `Mo=0/DangChot=1/DaChot=2/DaMoLai=3`; mở lại cần `eCommerce.Reports.PeriodReopen` + lý do ≥ 20). **Thiếu** `IReportFactReader` (7 method: 4 của `D-183` + `GetPeriodAsync` `D-581` + `GetSalesDocumentsAsync` `D-582` + `GetDailySalesAsync` `D-585` — đọc `RptAggDailySales` có sẵn, 0 migration), `RptFactSalesDocuments` (chiết khấu + tiền điểm + `ChannelCode` cấp chứng từ — `D-582`/`D-583`; hôm nay chiết khấu chứng từ chỉ có ở `RptAggDailySales.DocumentDiscountTotal`), `RptChannelDailyPerformance`, `RptFactInvoiceLines`, cột giá vốn — kế hoạch WP của Reporting | `modules/Reporting/eCommerce.Reporting.Domain/BangSuKien/FactSalesLine.cs:17-61` · `BangTongHop/AggDailySales.cs:19-40` · `VanHanh/RepPeriodClose.cs:17-140` · `VanHanh/RepEnums.cs:36-42` · `modules/Reporting/eCommerce.Reporting.Application/ReportAdminAppService.cs:190-291` |
| **`IReportFactReader`** (hợp đồng đọc dòng chi tiết theo kỳ) | ❌ **chưa có** — `IReportAppService` chỉ **5** method **tổng hợp** cho UI, **không** có dòng chi tiết theo kỳ (`D-183`) | `modules/Reporting/eCommerce.Reporting.Application.Contracts/IReportAppService.cs:13-29` |
| **Giá vốn (`Pricing`)** | 🔶 **đường đọc có, đường ghi/động cơ chưa** — `CostPrice`/`PrcCostPrices` + duyệt đã có; `ICostPriceAppService` **2** method đọc; **chưa có** method hợp đồng mở rộng trả `(Amount, CurrencyCode \| null)` (`D-186`) | `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs:36,68,114,121` · `modules/Pricing/eCommerce.Pricing.Application.Contracts/IPriceAppServices.cs:42,49,51` |
| **`Money`** (kernel) | ✅ **có** — `Money.Cua`, cộng/trừ/so sánh có kiểm loại tiền | `shared/eCommerce.Kernel/Money/Money.cs:23-45` |
| **Hàm tính Mẫu 01 (thuần)** | ✅ **có** — hàm thuần, không DI/DB, đã có test | `modules/Tax/eCommerce.Tax.Domain/Mau01/Mau01Part2Calculator.cs:58` · `test/eCommerce.Tests/Tax/Mau01Part2CalculatorTests.cs` |
| Chế độ cột (6) của Mẫu 01 | ✅ **có** — enum, kế toán trưởng đã chốt "Câu 1 = B" | `modules/Tax/eCommerce.Tax.Domain/Mau01/Mau01Column6Mode.cs:22-34` |
| Mã lỗi module Tax | ✅ **có** — 8 mã `eCommerce:Tax:0001…0008` | `modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:13-34` |
| Bảng `TaxRateSchedules` / `TaxClassifications` | ✅ **có** (migration đã sinh) | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:354-355` (đo 21/12/2026) · `src/eCommerce.EntityFrameworkCore/Migrations/20261013012648_Add_Tax_Module.cs:48` |
| **Snapshot thuế trên dòng đơn** | ❌ **chưa có** — `OrderLine` chỉ có `UnitPrice`, `DiscountAmount`, `TaxAmount`; **không** có `TaxRate`/`TaxClassificationId` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:808-840` (`OrderLine`; `Quantity` vẫn `int` :832) · `rep-001` F2 |
| Bảng hoá đơn điện tử | ❌ **chưa có trong code** — chỉ có đặc tả | `docs/features/einvoice/einv-001-phat-hanh-hoa-don-dien-tu.md:407-456` |
| Đăng ký permission | ✅ **có** khuôn — **1** nhóm ABP `eCommerce` (`AddGroup` :25) + permission cha/con theo khối (vd khối `Reports` :211-219) | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:23-219` |
| `[Authorize]` cấp CLASS | ✅ **có** tiền lệ + đã ghi bài học | `src/eCommerce.Application/Channels/ChannelAppService.cs:22-28` |
| Registry metric | ✅ **có** — `All` **58** tên (đo 20/12/2026), **0** tên `accounting_`; test **không** đếm cứng, chỉ đối chiếu **tập tên thật** với `All` | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:223-298` · `test/eCommerce.Tests/Observability/MetricsTests.cs` |
| Hạ tầng lưu trữ | ⚠️ chỉ có **PostgreSQL 17 + Redis 7**; **0** object storage (S3/MinIO) | `docker-compose.yml:6-40` |
| Test tích hợp có DB thật | ✅ **có** — `Testcontainers.PostgreSql 4.16.0` + schema sinh từ migration thật | `test/eCommerce.IntegrationTests/eCommerce.IntegrationTests.csproj` · `test/eCommerce.IntegrationTests/PostgreSqlSchemaFixture.cs:31-38` |

⇒ 🔴 **Hệ quả:** `ACC-001` **viết mới hoàn toàn** (module + bảng + writer + API). **Tái dùng được**: `RptFactSalesLines`/`RptFactInventorySnapshots` (`FactSalesLine.cs:17` · `FactInventorySnapshot.cs:24`), `Mau01Part2Calculator`, `Money` (`Money.cs:23`), `eCommerceMetrics`, khuôn permission/worker — và **hợp đồng `IReportFactReader`** khai ở `modules/Reporting/eCommerce.Reporting.Application.Contracts` (**phải bổ sung** — `D-183`).

**Phạm vi:**

- ✅ **Hồ sơ xuất** (`AccExportProfiles`) — kế toán tự cấu hình đích xuất, dấu phân cách, kiểu số, bộ cột; **mọi** tham số định dạng là dữ liệu, seed đúng **1** hồ sơ `csv-generic` (`D-188`).
- ✅ **Ánh xạ tài khoản** (`AccAccountMappings`) — **dữ liệu** do kế toán trưởng quản trị, **có hiệu lực theo thời gian**, **append-only**; số hiệu là **chuỗi tự do** `varchar(32)`, chỉ **1** bản `Approved` hiệu lực, seed **0** dòng (`D-187`).
- ✅ **Nhật ký lần xuất** (`AccExportRuns`) + **tệp đã sinh** (`AccExportArtifacts`) — **append-only**, có `SHA-256`, lưu trên đĩa qua **một cổng** `IAccArtifactStore` (`D-190`).
- ✅ **Writer CSV** (không cần gói NuGet, GĐ3) — **0** gói NuGet; `FormatKind = Xlsx` và hồ sơ `htkk-mau01` **fail-closed** (`D-188`/`D-189`).
- ✅ **Xuất Mẫu 01 Phụ lục III — Phần II** dùng lại **đúng** `Mau01Part2Calculator` (không viết lại công thức).
- ✅ **Bất biến "xuất lại cho ra file y hệt"** khi cùng `RunId` (khớp băm).
- ✅ **Chỉ xuất trên kỳ đã chốt** (`RepPeriodClose` của `REP-001`) — nền tảng của tính bất biến.
- ✅ Khoá phân tán, idempotency ở mọi biên vào, cách ly tenant, phân quyền, metric, test.

**Không nằm trong phạm vi:**

- ❌ **Số liệu** (doanh thu, lãi gộp, tồn kho luân chuyển) — thuộc `REP-002`/`REP-003`. `ACC-001` **chỉ đọc** qua `IReportFactReader` (`D-183`); lãi gộp dùng `GrossMargin1Amount`/`GrossMargin2Amount` ở nguồn, **không** tính lại (`D-181`).
- ❌ **Chủ động cơ giá vốn** — bảng `PrcCostPrices` + đường ghi + duyệt + định giá bình quân gia quyền di động thuộc **Pricing/`PRC-001`**; `ACC-001` **chỉ tiêu thụ**, **cấm** ghi ngược (`D-186`, `D-177`).
- ❌ **Bút toán kép/sổ cái** — GĐ3 **chưa** có sổ cái kép, chỉ công nợ + xuất file (`D-03`).
- ❌ **Phí sàn thực tế** — GĐ3 **chưa có** nguồn settlement: `ChannelFeeActualAmount` **luôn `NULL`** + cờ `SettlementPending`, **cấm** ghi `0` thay "chưa biết" (`D-179`).
- ❌ **Chốt/mở kỳ kế toán** — thuộc `REP-001` §3.3 (as-built `WP-26`, `ReportAdminAppService.cs:190-291`); `ACC-001` chỉ **đọc** trạng thái kỳ qua `IReportFactReader.GetPeriodAsync` (`D-581`).
- ❌ **Read-model & job tổng hợp** — thuộc `REP-001`. `ACC-001` **cấm** query bảng giao dịch.
- ❌ **Phát hành hoá đơn điện tử** — thuộc `EINV-001`. `ACC-001` chỉ **báo cáo tình hình sử dụng hoá đơn** khi `EINV-*` đã có (`einv-002:49`).
- ❌ **Định nghĩa luật phân loại thuế** — thuộc `XC-006`.
- ❌ **Ghi ngược vào module nguồn** — **cấm tuyệt đối** (kế thừa `rep-001:63`).
- ❌ **API đẩy dữ liệu sang Bravo/MISA** — giai đoạn sau (kế hoạch: *"Excel/CSV trước, API sau"* — `implementation-plan.md:215`).
- ❌ **`.xlsx` và mẫu HTKK/eTax ở GĐ3** — `FormatKind = Xlsx` là bước 2 (GĐ3.1) chỉ khi đủ 4 điều kiện; `htkk-mau01` **bị chặn**, chọn ⇒ `0013` (`D-188`/`D-189`).
- ❌ **Xoá artifact đã công bố** — mặc định **không xoá** (`Accounting.ArtifactRetentionMonths = 0`); bật cần kết luận `Q12` bằng văn bản + `D-xx` mới (`D-196`).
- ❌ **Tích hợp trao đổi dữ liệu với cơ quan thuế** — thuộc `EINV-002`.

### 0.1 Quyết định thiết kế (ADR ngắn)

| # | Quyết định | Phương án đã cân nhắc | Lý do chọn | Hệ quả |
|---|---|---|---|---|
| **ADR-01** | **`ACC-001` CHỈ đọc read-model qua `IReportFactReader`** — hợp đồng khai trong `modules/Reporting/eCommerce.Reporting.Application.Contracts`, cài đặt trên `Rpt*`, **in-process** (`[RemoteService(IsEnabled = false)]`), **không** mở endpoint HTTP mới, **không** thêm permission (`D-183`); **cấm** `IRepository<Rpt*>`, `Reporting.Domain` và query `OrdOrders`/`OrdOrderLines`/`InvStockLedger` ở phía `ACC-001` | (a) query thẳng bảng giao dịch cho "nhanh" · (b) đọc read-model | (a) **bị cấm** bởi `implementation-plan.md:213` (*"Không báo cáo nào query trực tiếp trên bảng giao dịch"*) và `rep-001:613`; `D-183` chốt **một** hợp đồng đọc, **một** chủ lưu vết. Ngoài ra query nặng theo kỳ 90 ngày sẽ **chặn** luồng bán hàng | Phụ thuộc `REP-001`. Nếu `REP-001` chưa xong ⇒ `ACC-001` **không thể** bắt đầu. Xuất file **không** làm chậm checkout |
| **ADR-02** | **Tách "tính số liệu" khỏi "ghi định dạng file"** — số liệu bằng **hàm thuần**, định dạng bằng lớp riêng | (a) vừa tính vừa ghi ra file · (b) tách hai tầng | Khuôn **đã có và đã chứng minh**: `Mau01Part2Calculator` là hàm thuần *"dùng chung cho mọi định dạng xuất (bảng số liệu, HTKK, eTax)"* (`Mau01Part2Calculator.cs:50-57`); `REP-003` D12 đã chốt cùng nguyên tắc (`rep-003:70`) | Đổi định dạng xuất (CSV → XLSX → HTKK) **không** đụng tới số liệu; số liệu **test được toàn bộ** không cần DB |
| **ADR-03** | **CSV là định dạng GĐ3** (cấu hình được); XLSX là **bước 2** (GĐ3.1), cần thêm **1 gói** vào `Directory.Packages.props` | (a) chỉ XLSX · (b) chỉ CSV · (c) CSV trước, XLSX sau | **`D-188`**: tham số định dạng là **dữ liệu** `AccExportProfiles`, seed **1** hồ sơ `csv-generic` (`;` · `,` · UTF-8 BOM · CRLF), **0** gói NuGet; XLSX chỉ khi đủ 4 điều kiện | GĐ3 giao **ngay** với CSV; `FormatKind = Xlsx` **fail-closed** `0013`, **0** artifact |
| **ADR-04** | 🔒 **"File nộp được luôn (HTKK/eTax)" CHƯA làm ở GĐ3** — GĐ3 giao **"bảng số liệu"** | (a) đoán định dạng HTKK rồi code · (b) **chờ file mẫu** | **`D-189`**: **cấm** dựng `.xls`/`.xlsx`/XML theo mẫu HTKK bằng suy đoán; chọn `htkk-mau01` ⇒ `0013` (dùng chung nhánh `D-188`), **0** artifact | Mở khoá chỉ khi có file mẫu thật + `D-xx` mới + P9 + golden-file; UI **không** hứa "nộp thẳng HTKK/eTax" |
| **ADR-05** | **Chỉ xuất trên kỳ `DaChot` của `REP-001`** | (a) cho xuất mọi kỳ · (b) chỉ kỳ đã chốt | `REP-001` D8: *"`ACC-001` xuất liệu cho kế toán ⇒ nếu lần xuất sau **khác** lần trước (do event đến muộn/rebuild) thì kế toán **không biết tin bản nào**, và việc giải trình thuế (`XC-006` BR-008) mất căn cứ"* (`rep-001:76`). Kỳ đã chốt ⇒ job **không ghi** vào khoảng ngày đó nữa ⇒ số liệu **đứng yên** | Xuất kỳ chưa chốt ⇒ **ném** `eCommerce:Accounting:0002`. Muốn xuất kỳ cũ đã chốt mà số đã đổi ⇒ phải **mở kỳ** — quyền hẹp `eCommerce.Reports.PeriodReopen` (`eCommerceConsts.cs:358`) + lý do ≥ 20 ký tự, giữ audit đóng kỳ (`RepPeriodClose.cs:118-140`, `D-274`). Sự kiện đến muộn cho ngày thuộc kỳ `DaChot` được Reporting **dời** sang ngày UTC+7 của mốc hệ thống (kỳ mở sau), so với `ClosedAtUtc` — **không** ghi vào kỳ đã chốt (`D-567` (2), `D-572`, `D-577`) ⇒ số kỳ chốt đứng yên |
| **ADR-06** | **File sinh ra là BẤT BIẾN, lưu append-only, có `SHA-256`, lưu đĩa qua MỘT cổng** | (a) sinh lại file mỗi lần tải · (b) **lưu file + băm** | **`D-190`**: `Disk(0)` qua `IAccArtifactStore`, `RootPath` là Setting, ghi `.tmp` + `File.Move`, tải qua app service lọc `TenantId`. **`D-196`**: artifact công bố **append-only**; job chỉ xoá tạm/mồ côi; hạn lưu mặc định **`0` = TẮT** | **Cấm** sửa/xoá artifact; sai sót ⇒ run mới + `SupersedesRunId`. Hết đĩa ⇒ run `ThatBai`, **không** tự xoá chứng từ |
| **ADR-07** | **Ánh xạ tài khoản là DỮ LIỆU do kế toán trưởng quản trị, KHÔNG hard-code** | (a) hard-code `TK 511`/`TK 3331` trong code · (b) bảng dữ liệu có hiệu lực theo thời gian | **`D-187`**: seed **0** dòng; số hiệu **chuỗi tự do** `varchar(32)` (chỉ trim + ≤ 32, **cấm** quy tắc hình thức); chỉ `Approved` hiệu lực, thiếu ⇒ `0003` + **0 file**; `LegalBasisNote` bắt buộc khi duyệt (`0012`). Cùng bài học `XC-006` **D1** (*"danh mục là **DỮ LIỆU**, **KHÔNG hard-code**"*) | Cần bảng + UI + **duyệt** + **audit**. **Test bắt buộc:** `0` literal số hiệu tài khoản trong code nghiệp vụ |
| **ADR-08** | **Mọi số tiền đi qua `decimal`, làm tròn `AwayFromZero`, làm tròn theo TỪNG DÒNG** | (a) `double` · (b) làm tròn trên **tổng** | `XC-001` BR-008 cấm `double`; BR-005 chốt *"Thuế/VAT làm tròn **theo TỪNG DÒNG**; tổng đơn = **tổng các dòng đã làm tròn** (không làm tròn tổng)"* (`XC-001-money-currency-lam-tron.md:64`). Tiền lệ **đã có trong code**: `Mau01Part2Calculator.LamTron` dùng `AwayFromZero` 0 chữ số (`Mau01Part2Calculator.cs:106-107`) | ⚠️ `Σ` các dòng đã làm tròn **có thể khác** `Round(tổng chưa làm tròn)` **1–2 đồng** — UI/file **phải** hiện tổng = **tổng các dòng** (`XC-001-money-currency-lam-tron.md:330-332`). `ACC-001` **chép** số tiền từ fact (`D-582` (2)) nên làm tròn chỉ xảy ra ở **bước in**; đối chiếu BR-08 chạy trên sổ chưa làm tròn in (ADR-09) ⇒ chênh làm tròn in **không** gây `0006`, **không** cảnh báo, **không** cột chẩn đoán (`D-586` (4)) |
| **ADR-09** | 🔒 **Cấm so sánh tiền bằng `==`**; so **hiệu tuyệt đối với `0`** trên **cùng thang** | (a) so `decimal` thô bằng `==` · (b) quy đổi minor units rồi so · (c) hiệu `Math.Abs(a − b) == 0m` trên thang chép nguyên | `XC-001` D3 + BR-003: bài học eShop *"so `ActualTotalPrice == OriginalPaymentAmount` ⇒ **vỡ ngay** với VND/payOS khi lệch làm tròn"* (`XC-001-money-currency-lam-tron.md:41,64`). Kiểm tra "tổng file khớp số liệu" **phải** dùng hiệu số tuyệt đối so với `0`, không dùng `==`. (b) bị loại: `Money.cs` **không** có API minor units (`shared/eCommerce.Kernel/Money/Money.cs:23-144`, đo 21/12/2026 — chỉ `Amount`/`Currency`, làm tròn qua `IRoundingPolicy`, `RoundingPolicy.cs:11-52`) và sổ giữ 2 chữ số — quy về đồng VND là làm tròn sổ (trái `TC-02`) | Chọn **(c)** — "so minor units" của `D-585` (2)/`D-586` (2) đọc là hiệu so với `0`, **không** quy đổi. Test viết `Assert.True(Math.Abs(a − b) == 0m)` (`BangNhau`, §14.2). **Chuẩn hoá khi đối chiếu (BR-08)** = **sổ** (số chép nguyên từ fact, chưa làm tròn in) so với read-model ở **cùng thang** (`D-586` (2)) — **cấm** so số đã in (`MoneyDecimals`, `Total*`) với read-model (`D-586` (3)) |
| **ADR-10** | **Múi giờ nghiệp vụ = `Asia/Ho_Chi_Minh`**; `FactDate` **không** lấy theo UTC | (a) dùng `UtcNow.Date` · (b) chuyển sang giờ VN | `REP-001` giả định #3: *"**Múi giờ nghiệp vụ duy nhất** là `Asia/Ho_Chi_Minh`. Nếu SAI: `FactDate` sẽ **lệch 1 ngày** cho đơn tạo gần nửa đêm ⇒ **sai kỳ thuế** (`XC-006` BR-008)"* (`rep-001:1152`) | Đơn tạo 23:30 giờ VN (16:30 UTC) **phải** nằm trong **đúng ngày VN**. Có test biên `23:59` / `00:01` |
| **ADR-11** | **Mọi entity cần `IRepository` ⇒ phải có `DbSet` trên `eCommerceDbContext` hợp nhất** | (a) DbContext riêng cho AccountingHub · (b) `DbSet` trên DbContext chung | `AddDefaultRepositories(includeAllEntities: true)` **chỉ** tạo `IRepository<T>` cho entity **có `DbSet`** — lỗi này **đã gặp thật** với `ChannelShop` (runtime: *"The requested service 'IRepository<ChannelShop, Guid>' has not been registered"*) | Phải khai `DbSet` cho **mọi** entity của `AccountingHub`. Module **không** tham chiếu DbContext của app — giữ nguyên khuôn `Tax` |
| **ADR-12** | **Module tự sở hữu hằng số của mình** (mã lỗi, khoá lock) — **khoá lock KHÔNG chứa tiền tố `ecommerce:`** | (a) dùng `eCommerceConsts` của app · (b) consts riêng của module | (a) **vi phạm** quy ước bất biến #3 (*"module gọi app **BỊ CẤM**"*) — tiền lệ `TaxErrorCodes.cs:6-8`: *"Module tự sở hữu hằng số của mình — giống cách `ChannelHubConsts` tự sở hữu lock key"*. Về **tiền tố**: `XC-003` §5.4 hệ quả #2 — *"**Tên khoá do module sinh KHÔNG chứa tiền tố** ... nếu không sẽ thành **tiền tố đôi**"* (`XC-003-khoa-phan-tan-quy-uoc.md:255-256`) | Khoá của `AccountingHub` sinh ra dạng `accounting:...` (không tiền tố). ✅ Kiểm lại 24/11/2026: `TaxLockKeys.*` và `eCommerceConsts.LockKeys.InventorySku` **không** chứa tiền tố — code đã đúng (xem **F1** §15.2) |
| **ADR-13** | **Chỉ ghi nhận doanh thu khi đơn đã được XÁC NHẬN, không theo webhook thô** | (a) tin webhook `Delivered` · (b) đối soát chủ động rồi mới ghi | `SHP-002`: webhook là **gợi ý**, không phải sự thật; GHTK **không có HMAC**. Yêu cầu nguyên văn: *"🔴 `EINV-001`/`ACC-001`: **cấm** lập chứng từ/ghi nhận doanh thu chỉ dựa vào webhook `Delivered`; **bắt buộc** có `ConfirmedAtUtc` (BR-004)"* (`shp-002:662`). `ShipmentDeliveredEto` *"kèm cờ `ConfirmedAtUtc` — consumer **phải** kiểm"* (`shp-002:633`) | Xuất liệu **chỉ** gồm đơn có `ConfirmedAtUtc`. Nếu không, số doanh thu **có thể bị thổi phồng do webhook giả mạo** ⇒ kê khai thừa thuế. Lọc này do read-model nguồn `DonHang` của `REP-002` làm (ngày = mốc `Delivered` của hãng đã kẹp của lần đối soát xác nhận, `D-567`); `ACC-001` **không** lọc lại từ ETO; đường bắt kịp khi mất ETO = đối chiếu/rebuild `REP-001` đọc lại nguồn (`D-538` (3)). Dòng nguồn `BanLe` (hoá đơn POS, `D-18`) không qua vận đơn. ⚠️ `SHP-002` **Q6** còn `Open` (`shp-002:1054`) |
| **ADR-14** | **Idempotency ở MỌI biên vào** (yêu cầu API xuất + tiêu thụ ETO + job định kỳ) | (a) chỉ chống trùng ở API · (b) mọi biên vào | Quy ước bất biến của dự án + `XC-002` BR-004. `REP-003` §7.5 đã làm mẫu cho **5** biên vào (`rep-003:547-554`). *"Khoá idempotency ở mọi biên vào (chống gửi trùng thông báo)"* | Mỗi biên vào có **khoá idempotency** + **hàng rào DB** (unique index). Redis chết ⇒ DB vẫn chặn (`XC-003` D2) |
| **ADR-15** | **Giá vốn & phí sàn: CHỈ TIÊU THỤ, không sở hữu động cơ** | (a) `ACC-001` tự tính/ghi giá vốn · (b) đọc từ read-model + hợp đồng module sở hữu | `D-186`: chủ = **Pricing/`PRC-001`**, **chỉ** Pricing ghi `PrcCostPrices`; tra cứu bổ sung **chỉ** qua **một** method hợp đồng mở rộng **additive** của `ICostPriceAppService` trả `(Amount, CurrencyCode \| null)` theo `(Sku, ngày hiệu lực)`, **chỉ** dòng `DaDuyet = true` (`IPriceAppServices.cs:42`). `D-177`: thiếu giá vốn ⇒ `CostUnitAmount = NULL` + `CostMissing = true`, **cấm `0`**; `D-179`: `ChannelFeeActualAmount` **luôn `NULL`** + `SettlementPending`, **cấm `0`** | Không có bảng/động cơ giá vốn trong `AccountingHub`; thiếu nguồn ⇒ ô **rỗng** + cờ; hồ sơ yêu cầu số **chưa có nguồn** ⇒ chặn `0011`. **`D-195`**: GĐ3 **0** dòng giá vốn — §6.4 giữ **18** cột, không cột giá vốn/cờ `CostMissing`; mở lại cần `D-xx` mới |

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `ACC-001` |
| **Use Case Name** | Bàn giao số liệu kế toán dưới dạng file **bất biến, có kiểm chứng** |
| **Description** | *"Là kế toán, tôi muốn xuất số liệu của một kỳ đã chốt ra file (CSV/Excel) theo đúng bộ cột mà phần mềm kế toán của tôi nhận được, để tôi nhập vào Bravo/MISA/HTKK và **giải trình được với cơ quan thuế** — và để **lần xuất sau không cho ra con số khác** lần trước mà không ai giải thích được."* |
| **Actor(s)** | **Kế toán** (yêu cầu xuất, tải file) · **Kế toán trưởng** (duyệt ánh xạ tài khoản, công bố file) · **Hệ thống** (sinh file, băm, lưu vết) · **Kiểm toán / cơ quan thuế** (gián tiếp — đối chiếu file đã công bố) |
| **Priority** | **Must have** |
| **Trigger** | (a) đến kỳ lập tờ khai/quyết toán; (b) kế toán trưởng chốt kỳ ở `REP-001` ⇒ có nhu cầu lấy số liệu ra; (c) yêu cầu cung cấp số liệu cho kiểm toán |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`TenantId` từ `ICurrentTenant`) — `XC-004` BR-009.<br>• **Kỳ đã `DaChot`** ở `RepPeriodClose` của `REP-001` (as-built `RepEnums.cs:40`) — **bắt buộc** (ADR-05); đọc qua `IReportFactReader.GetPeriodAsync` (`D-581`), **không** qua `IReportAdminAppService` (gắn `[Authorize(Reports.Default)]`, `ReportAdminAppService.cs:24`).<br>• **Read-model đã có số liệu** cho khoảng ngày (watermark không `IsStale`) — `rep-001:626-637`.<br>• **Ánh xạ tài khoản hiệu lực** tại ngày hạch toán — đúng **một** bản `Status = Approved` cho mỗi `SourceKind` (ADR-07; `D-187`).<br>• `<ChannelCode>` **chỉ** để đối soát/phân nhóm, **không** tham gia quyết định tài khoản — kế thừa `XC-006` §1 (*"thuế theo hàng hoá, không theo kênh bán"*). |
| **Post-Condition(s)** | • Sinh **1 hoặc nhiều** artifact bất biến, mỗi artifact có `SHA-256`.<br>• `AccExportRuns` có **tối đa 1** run **sống** (`Status ∉ {TuChoi, ThatBai, DaHuy}`) cho một `IdempotencyKey` (UNIQUE một phần §5.3, `D-587` (1)(2)); run kết thúc không thành công giữ lại làm vết, **không** giữ khoá.<br>• Mọi lần xuất **có dấu vết**: `RequestedBy`, `RequestedAtUtc`, kỳ, `AsOfUtc`, `RowCount`, `FileHash`, `CorrelationId` (`XC-005`).<br>• **Sổ của run khớp số liệu read-model, lệch 0** (BR-08, ADR-09); tổng trên file = **tổng các dòng đã in** (BR-07, ADR-08). |
| **Basic Flow** | 1. Kế toán mở **màn hình Xuất liệu kế toán**, chọn **hồ sơ xuất** + **kỳ** (Từ ngày/Đến ngày) + phạm vi (`DoanhThu` / `HoaDon` / `Mau01PhanII` / `PhiGuiTin`).<br>2. Hệ thống kiểm tra (trạng thái `KiemTra`, **trước** khi ghi run `DangTao` — §3, §4.1, `D-589` (1)), theo thứ tự, mã sai **đầu tiên** thắng: hồ sơ dùng **`FormatKind` đã hỗ trợ** (`Csv`, `0013`) + `DateFormat` hợp lệ (`0014`) + không có cột chưa nguồn (`0011`); kỳ **đã chốt** (`GetPeriodAsync`, `0002`); đọc số liệu cấp dòng của scope — `IsStale` **không** bật (`0004`), nguồn số đủ (tiền điểm khác `NULL`, `0011`); ánh xạ tài khoản **`Approved`** hiệu lực cho khoảng ngày (`0003`). Sai ⇒ một dòng run `TuChoi` + `ErrorCode` rồi ném (§3, `D-588`).<br>3. Hệ thống tạo `AccExportRun` trạng thái `YeuCau`→`KiemTra`→`DangTao` (idempotency: đã có run **sống** cùng khoá ⇒ **trả lại run đó**, không tạo mới).<br>4. Hệ thống **dùng lại** số liệu + ánh xạ đã đọc ở `KiemTra` (**không** đọc lại — `D-589` (2)), đọc `GetDailySalesAsync` để đối chiếu BR-08, áp **ánh xạ tài khoản**, ghi file **theo từng dòng** (stream, không nạp cả kỳ vào bộ nhớ).<br>5. Hệ thống tính `SHA-256`, ghi `AccExportArtifacts`, chuyển run sang `DaTao`.<br>6. Kế toán trưởng **công bố** ⇒ `DaCongBo` (bất biến, đã ghi audit).<br>7. Kế toán tải file; UI hiển thị **`AsOfUtc` + `FileHash` + `RowCount`** để đối chiếu. |
| **Alternative Flow** | **A1: Kỳ chưa chốt** ⇒ hệ thống **không** cho xuất; hiện thông điệp **chỉ rõ** kỳ và **hướng dẫn** *"vào Reporting để chốt kỳ"* (không chỉ báo "không thể xuất").<br>**A2: Xuất lại y hệt** (cùng tham số) khi đã có run **sống** ⇒ **trả lại run đó** + artifact của nó, **không** sinh file mới ⇒ kế toán **luôn** nhận đúng một con số. Run trước đã `TuChoi`/`ThatBai`/`DaHuy` ⇒ gọi lại tạo **run mới** (run cũ giữ làm vết, §3, §5.3, `D-587` (2)). Run gốc `DaCongBo` đã bị thay thế ⇒ vẫn trả run gốc **kèm** `SupersededByRunId` = run thay thế sống (`D-587` (4)) — không trả im lặng con số đã biết sai.<br>**A3: Số liệu đã công bố bị sai** ⇒ **cấm** sửa artifact; `SupersedeRunAsync` sinh **run mới** có `SupersedesRunId` + **lý do ≥ 20 ký tự** + audit (khuôn `ReopenPeriodAsync`, `rep-001:611`), khoá riêng `acc:supersede:{tenantId}:{supersedesRunId}` (§7.4, `D-587` (3)) — run gốc `DaCongBo` vẫn giữ khoá gốc; ≤ **1** run thay thế sống cho mỗi run gốc, gọi lại khi run thay thế còn sống ⇒ trả run đó (**không** ghi đè `SupersedeReason`); sửa tiếp sau khi run thay thế đã `DaCongBo` ⇒ supersede **chính run thay thế**.<br>**A4: Kế toán cần cột khác** ⇒ sửa **hồ sơ xuất** (`AccExportProfiles`), **không** sửa code.<br>**A5: Cần file nộp thẳng HTKK/eTax** ⇒ ⚠️ **CHƯA LÀM** ở GĐ3 (ADR-04) — chờ **file mẫu HTKK**; hiện giao "bảng số liệu". |
| **Exception Flow** | **E1:** kỳ **chưa chốt** ⇒ `BusinessException` `eCommerce:Accounting:0002` (`409`).<br>**E2:** **không** có ánh xạ `Status = Approved` hiệu lực cho một `SourceKind` ⇒ `eCommerce:Accounting:0003`, **0 file** — **không** tự đoán tài khoản, **không** dùng bản `Draft` (`D-187`).<br>**E3:** read-model trả `IsStale = true` (ngưỡng là Setting `Reporting:StaleSeconds` của `REP-001`, mặc định **900 s**) ⇒ `eCommerce:Accounting:0004` (`409`) kèm `lagSeconds`, **0 artifact**; Setting trống/sai/≤ 0 ⇒ dùng 900, **cấm** tắt kiểm (`D-194`).<br>**E4:** lỗi ghi file/đĩa đầy ⇒ run `ThatBai` + `ErrorCode` + metric, ghi ở UoW `requiresNew` đã `Complete` **rồi** mới ném (§3 "Ghi trạng thái lỗi rồi mới ném"); **không** để lại artifact dở dang (xoá file `.tmp`).<br>**E5:** yêu cầu xuất **trùng** đang chạy ⇒ trả run **đang chạy** (`409` + `RunId`) hoặc chờ khoá — **không** tạo 2 file.<br>**E6:** mở/khoá kỳ **đổi giữa chừng** ⇒ lúc `KiemTra` run chụp bộ ba `(PeriodId, ClosedAtUtc, SnapshotHash)` của `GetPeriodAsync`; đọc lại **ngay trước** `DangTao → DaTao` **và** trong `PublishAsync` trước `DaTao → DaCongBo`; `null` hoặc khác bất kỳ trường nào ⇒ **hệ thống huỷ** run (`DaHuy`, `CancelReason` cố định, `ErrorCode = 0005`) ở UoW `requiresNew` đã `Complete` **rồi** mới ném `eCommerce:Accounting:0005` (`D-581` (3) — bắt cả "mở lại rồi chốt lại" vì `Chot` ghi `ClosedAtUtc` mới, `RepPeriodClose.cs:100-116`; bộ ba lưu ở `AccExportRuns.Period*`, §5.2).<br>**E7:** hồ sơ dùng `FormatKind = Xlsx` hoặc `htkk-mau01` (chưa hỗ trợ ở GĐ3) ⇒ **ném** `eCommerce:Accounting:0013` "định dạng chưa hỗ trợ", **0 artifact**, **0** run `DaCongBo` (`D-188`/`D-189`). |
| **Business Rules** | • **BR-01**: Mọi số liệu **và trạng thái kỳ** xuất ra **phải** lấy từ **read-model** qua `IReportFactReader`; **cấm** query bảng giao dịch, **cấm** `IRepository<Rpt*>`/`IRepository<RepPeriodClose>`/`Reporting.Domain`, **cấm** dùng `IReportAppService`/`IReportAdminAppService` cho số kế toán (`D-183`).<br>• **BR-02**: **Chỉ** xuất được khoảng nằm **trọn** trong **một** kỳ `DaChot` (`GetPeriodAsync` trả khác `null`, `D-581` (2)); kỳ chưa chốt, khoảng vắt hai kỳ `DaChot` liền kề, hoặc chạm kỳ `Mo`/`DangChot`/`DaMoLai` ⇒ **ném** `0002`.<br>• **BR-03**: Mọi lần xuất **phải** lưu vết **append-only**: ai · khi nào · kỳ · **bộ ba kỳ chốt đã chụp** `(PeriodId, PeriodClosedAtUtc, PeriodSnapshotHash)` · hồ sơ · `RowCount` · `FileHash` · `AsOfUtc` · `CorrelationId` (artifact truy về kỳ qua `RunId`); mỗi lần tải ghi audit ABP + **đúng một** dòng `[ACC-DOWNLOAD]` (`RunId`/`ArtifactId`/`Sha256`/`SizeBytes`/`UserId`/`CorrelationId`), **0** PII (`D-192`).<br>• **BR-04**: Artifact đã `DaCongBo` **bất biến**; **cấm** sửa/xoá; hạn lưu = Setting `Accounting.ArtifactRetentionMonths` mặc định **`0` = TẮT** (không xoá), job dọn **chỉ** xoá file tạm/mồ côi (`D-190`/`D-196`); thay đổi ⇒ run mới + `SupersedesRunId` + lý do.<br>• **BR-05**: Xuất **cùng tham số** ⇒ **cùng** file (khớp `FileHash`); **cấm** sinh artifact mới khi đã có run **sống** cùng `IdempotencyKey` (UNIQUE một phần §5.3, `D-587`); run `TuChoi`/`ThatBai`/`DaHuy` không giữ khoá ⇒ xuất lại tạo run mới; tải về **đúng byte** đã băm, **cấm** bọc/gia cố (`D-192`).<br>• **BR-06**: Mọi số tiền dùng `decimal`; **cấm** `double`/`float`; **cấm** so `==` trên tiền (so hiệu số tuyệt đối).<br>• **BR-07**: Số tiền (gồm thuế) **chép** từ fact — `ACC-001` **không** tính lại thành tiền/VAT (`D-582` (2)(3)); khi **in** ra file, mỗi số tiền của **từng dòng** làm tròn `AwayFromZero` theo `MoneyDecimals` của hồ sơ, `TongThanhToan` in = các thành phần đã in; tổng của run = **tổng các dòng đã in** (`D-188` (2), `XC-001` BR-005).<br>• **BR-08**: **Bất biến tổng:** `Σ tiền thuế theo từng mức thuế suất == tổng cộng tiền thuế` (`XC-001` BR-010) và `TongThanhToan == (ThanhTienChuaThue − ChietKhau) + TienThue` — **net sau chiết khấu**, không phải thành tiền gộp (`XC-001` BR-011) — đúng trên **cả** sổ lẫn số in. **Hai thang, không trộn:** **sổ** (`AccountingLedger`) giữ số **chép nguyên** từ fact, **chưa** làm tròn in; **số in** theo BR-07. Scope `DoanhThu` đối chiếu **tách theo `SourceKind`** trên **sổ**, so với read-model ở **cùng thang** (`D-582` (3) theo `D-586` (2), ADR-09 — **cấm** so số in hay `Total*` của run với read-model, `D-586` (3)): (i) `Σ(ThanhTienChuaThue − ChietKhau)` sổ của dòng `Revenue` + `Discount` = `RevenueNet` (`D-574`) = Σ `Revenue` của `GetDailySalesAsync` (`D-585`), so **theo từng ô `(BusinessDate, Nguon)`**, ô có ở một phía mà thiếu ở phía kia ⇒ phía thiếu tính `0` (**cấm** bỏ qua ô thiếu); `DocumentDiscountTotal`/`DocumentCount` chỉ để chẩn đoán trong `WithData`/log của `0006`, không là đẳng thức, (ii) `Σ ChietKhau` sổ của dòng `LoyaltyDiscount` = Σ tiền điểm fact chứng từ, (iii) `Σ TienThue` **sổ** = Σ `VatAmount` fact (`D-586` (2)); hệ quả: net **sổ** = `RevenueNet − Σ LoyaltyDiscount` — lệch bất kỳ ⇒ `0006`, **0** artifact (đối chiếu chạy **trước** khi ghi file).<br>• **BR-09**: **Cấm hard-code** số hiệu tài khoản / mã mức thuế / tên cột / dấu phân cách / định dạng trong code nghiệp vụ — **tất cả** là dữ liệu (`AccAccountMappings`, `AccExportProfiles`, `D-188`). Số hiệu tài khoản là **chuỗi tự do** `varchar(32)`: chỉ trim khác rỗng + ≤ 32, **cấm** quy tắc hình thức; duyệt ánh xạ **bắt buộc** `LegalBasisNote` (`0012`); chỉ bản `Approved` hiệu lực, thiếu ⇒ `0003` + **0 file** (`D-187`). Hồ sơ chưa có writer ⇒ `0013` (`D-188`/`D-189`).<br>• **BR-10**: `FactDate`/ngày hạch toán theo **`Asia/Ho_Chi_Minh`**; **cấm** dùng `UtcNow.Date`.<br>• **BR-11**: **Chỉ** ghi nhận doanh thu cho đơn đã **xác nhận** (`ConfirmedAtUtc`); **cấm** dựa vào webhook thô (ADR-13).<br>• **BR-12**: Mọi biên vào **phải** idempotent (khoá + unique index DB); Redis chết ⇒ DB **vẫn** chặn.<br>• **BR-13**: Cách ly tenant tuyệt đối: file của tenant A **không** chứa **1 dòng** nào của tenant B; tải file **phải** lọc `TenantId` trên **dòng** `AccExportArtifacts` **trước khi** mở file, `StorageKey` **không** lộ ra API (`D-190`).<br>• **BR-14**: Mặc định file **0 PII** — chỉ số liệu tổng + `SoChungTu`/`SoDonHang`; **duy nhất** `Scope.HoaDon` được đúng 2 cột `TenNguoiMua`/`MstNguoiMua`, bật theo hồ sơ + permission `Export.BuyerPii` + cờ `ContainsBuyerPii` + audit; **cấm** SĐT/email/CCCD/địa chỉ; **cấm** PII trong ETO/log/metric/DTO; nguồn buyer chỉ từ `GetInvoiceLinesAsync`, thiếu ⇒ ô rỗng + cảnh báo, **cấm** bịa (căn cứ hồ sơ **P7** + `R3-5`/NĐ 13/2023 — **không** kết luận "đã tuân thủ", `D-191`).<br>• **BR-15**: **Cấm** `ACC-001` sở hữu/tính/ghi giá vốn: số giá vốn **chỉ** lấy từ read-model (`CostUnitAmount`/`CostMissing`, `D-177`); GĐ3 **0** dòng giá vốn (`D-195`); **cấm** query `PrcCostPrices`/`Pricing.Domain`.<br>• **BR-16**: Phí sàn GĐ3 **chỉ** có phí **dự kiến** + `SettlementPending`; `ChannelFeeActualAmount` **luôn** `NULL`, **cấm** ghi `0`; hồ sơ yêu cầu phí **thực tế** ⇒ chặn `0011` (`D-179`).<br>• **BR-17**: **Fail-closed khi không chắc chắn:** `IsStale = true` hoặc không đọc được `AsOfUtc` ⇒ `0004`; `FormatKind`/hồ sơ chưa hỗ trợ ⇒ `0013`; mọi nhánh này **0 artifact**, **không** xuất số 0 thay "chưa biết" (`D-188`/`D-189`/`D-194`).<br>• **BR-18**: **Huỷ run** chỉ khi **chưa công bố**: **hệ thống** huỷ `DangTao`/`DaTao` khi kỳ đổi (E6, `0005`) hoặc `DangTao` khi lệch tổng (`0006`) ⇒ `DaHuy` + `CancelReason` cố định ≥ 10 ký tự + `ErrorCode`, ghi ở UoW `requiresNew` đã `Complete` **trước** khi ném (đọc lại ở UoW mới vẫn thấy `DaHuy`); `DaTao` huỷ tay cần lý do **≥ 10 ký tự** lưu `CancelReason` (thiếu ⇒ `0007`); `DaCongBo` **cấm** huỷ (⇒ `0008`); supersede **bắt buộc** lý do **≥ 20 ký tự** lưu `SupersedeReason`. |
| **Non-Functional Requirement** | • **NFR-01**: Xuất **50.000** dòng ⇒ **< 30 s** (p95, máy dev).<br>• **NFR-02**: Bộ nhớ đỉnh khi xuất 50.000 dòng **< 200 MB** (ghi theo **stream**, không nạp cả kỳ).<br>• **NFR-03**: **Đối chiếu tổng lệch 0** (sổ thang chép nguyên ↔ read-model, BR-08) trên mẫu **1.000** dòng (DoD của `implementation-plan.md:215`).<br>• **NFR-04**: Xuất lại cùng tham số ⇒ `FileHash` **giống hệt** (**100 %**).<br>• **NFR-05**: Xử lý lại **1.000** lần cùng `IdempotencyKey` ⇒ **đúng 1** artifact.<br>• **NFR-06**: **0** literal số hiệu tài khoản trong code nghiệp vụ (test quét mã nguồn).<br>• **NFR-07**: **3** instance chạy song song ⇒ **0** artifact trùng, tổng **bằng** chạy 1 instance.<br>• **NFR-08**: Cách ly tenant: tenant A **không** thấy **1** dòng/dòng file nào của tenant B.<br>• **NFR-09**: **100 %** yêu cầu xuất đã qua `YeuCau → KiemTra` (§3) có `CorrelationId` + **đúng một** dòng `AccExportRuns` mới (`TuChoi` hoặc `DangTao`; `TuChoi` ghi ở UoW `requiresNew` trong lúc còn giữ khoá phân tán, `D-588` (1)(2)); chặn **trước** `YeuCau → KiemTra` — `403`/`0001`/`Lock:0001`/trả run sống (A2) — **0** dòng; lỗi khi ghi dòng `TuChoi` nổi lên, **không** nuốt (`D-588` (3)); mọi thất bại có metric + log ≥ `Warning`.<br>• **NFR-10**: File **mở được** bằng Excel/LibreOffice **không** hỏng dấu tiếng Việt (kiểm bằng file mẫu, xem §6.4).<br>• **NFR-11**: **0** đường sửa/xoá artifact `DaCongBo` (§13).<br>• **NFR-12**: Tải file p95 < **2 s** cho file **50 MB** (§13). |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KT(("👤 Kế toán"))
    KTT(("👤 Kế toán trưởng"))
    KTToan(("🔎 Kiểm toán / cơ quan thuế"))

    subgraph ACC["📦 AccountingHub — xuất liệu kế toán"]
        direction TB
        UC1(["«chọn kỳ và hồ sơ xuất»"])
        UC2(["«kiểm kỳ đã chốt»"])
        UC3(["«sinh file CSV»"])
        UC4(["«băm SHA-256 và lưu vết»"])
        UC5(["«công bố file»"])
        UC6(["«quản trị ánh xạ tài khoản»"])
        UC7(["«xuất Mẫu 01 Phần II»"])
        class UC1,UC2,UC3,UC4,UC5,UC6,UC7 usecase;
    end

    N1["Nguyên tắc: «chỉ đọc read-model» · «kỳ đã chốt mới được xuất»"]
    class N1 note;

    KT --- UC1
    KTT --- UC5
    KTT --- UC6
    KTToan --- UC7
    UC1 -. "«include»" .-> UC2
    UC3 -. "«include»" .-> UC4
    UC7 -. "«include»" .-> UC4
    UC2 -.- N1
```

---

## 3. Sơ đồ trạng thái (state machine)

```mermaid
stateDiagram-v2
    [*] --> YeuCau : «kế toán yêu cầu xuất»
    YeuCau --> KiemTra : «không có run sống cùng khoá, giành được khoá»
    KiemTra --> TuChoi : «kỳ chưa chốt, thiếu ánh xạ, IsStale, thiếu nguồn, hồ sơ sai - ghi UoW riêng rồi ném»
    KiemTra --> DangTao : «mọi kiểm đạt - commit run DangTao»
    DangTao --> DaTao : «ghi xong file + băm SHA-256»
    DangTao --> ThatBai : «lỗi ghi file / hết đĩa»
    DangTao --> DaHuy : «hệ thống - kỳ đổi hoặc lệch tổng, hoặc huỷ tay»
    DaTao --> DaCongBo : «kế toán trưởng công bố»
    DaTao --> DaHuy : «huỷ tay, hoặc hệ thống - kỳ đổi lúc công bố»
    TuChoi --> [*]
    ThatBai --> [*]
    DaCongBo --> [*]
    DaHuy --> [*]
```

**Bảng chuyển trạng thái & guard (mọi chuyển sai **phải ném lỗi**, không im lặng — kế thừa `XC-006` §3 và `XC-003` BR-010):**

| Từ | Sang | Guard | Nếu vi phạm |
|---|---|---|---|
| `[*]` | `YeuCau` | Có quyền `eCommerce.Accounting.Export.Request`; `FromDate <= ToDate` | `403` |
| `YeuCau` | `KiemTra` | **Không** có run **sống** cùng `IdempotencyKey` — **sống** = `Status ∉ {TuChoi, ThatBai, DaHuy}`; ba trạng thái này là **kết thúc không thành công**, nằm ngoài UNIQUE một phần §5.3 (`D-587` (1)(2)) — **và** giành được **khoá phân tán** `accounting:export:…` (ADR-12, §4.1); tiền kiểm "run sống cùng khoá" chạy lại **trong** khoá (`D-587` (5)) | Có run sống ⇒ trả **run đó** (A2), **không** tạo mới; run đó đang `DangTao` ⇒ E5 `409` + `RunId`. Không giành được khoá ⇒ **ném** `eCommerce:Lock:0001` (kế thừa `XC-003`), **không** ghi dòng (lỗi tạm, gọi lại). `INSERT` thua đua (`23505` có `ConstraintName` = hằng tên index §5.3) ⇒ đọc lại run sống ở UoW **`requiresNew: true`** mới (transaction cũ đã hỏng sau `23505`) và trả như A2 — **không** `500`; `23505` tên khác ⇒ **ném tiếp**, không nuốt (`D-587` (5)) |
| `KiemTra` | `TuChoi` | Kỳ **không** `DaChot` **hoặc** thiếu ánh xạ `Approved` hiệu lực **hoặc** `IsStale` **hoặc** hồ sơ yêu cầu nguồn **chưa có** ở GĐ3 (phí sàn thực tế, `PhiVanChuyen`) **hoặc** chứng từ có `LoyaltyDiscountAmount IS NULL` **hoặc** định dạng/hồ sơ chưa hỗ trợ **hoặc** `DateFormat` ngoài ngữ pháp — **mọi** kiểm này (kể cả đọc `GetSalesLinesAsync`/`GetSalesDocumentsAsync` và tra ánh xạ) chạy **trước** khi commit `DangTao`, theo thứ tự `0013` → `0014` → cột chưa nguồn `0011` → `GetPeriodAsync` `0002` → đọc dòng scope (`IsStale` `0004`; `LoyaltyDiscountAmount IS NULL` `0011`) → ánh xạ `Approved` `0003`, mã sai đầu tiên thắng (§4.1, `D-589` (1)) | `INSERT` **một** dòng `TuChoi` + `ErrorCode` + `CorrelationId` ở UoW `requiresNew` **trong lúc còn giữ** khoá phân tán, theo "Ghi trạng thái lỗi rồi mới ném" dưới bảng, rồi ném `BusinessException` `0002`/`0003`/`0004`/`0011`/`0013`/`0014` (`D-588` (1)); dòng `TuChoi` **không** giữ khoá (§5.3, `D-588` (4)) |
| `KiemTra` | `DangTao` | Mọi kiểm của `KiemTra` đạt; chụp bộ ba kỳ `(PeriodId, PeriodClosedAtUtc, PeriodSnapshotHash)` từ `GetPeriodAsync` vào run; dòng run `DangTao` **commit** ở UoW này (là hàng rào của §7.4 "Sinh file" và §8.2 #7); số liệu cấp dòng + snapshot ánh xạ đã đọc ở `KiemTra` là **đầu vào duy nhất** cho sổ/file — **cấm** đọc lại sau commit (`D-589` (2)) | — (kiểm sai đã đi `TuChoi`; khoá giành ở `YeuCau → KiemTra`) |
| `DangTao` | `DaTao` | Đối chiếu BR-08 trên **sổ** khớp (chạy **trước** ghi file) + ghi **đủ** artifact + `FileHash` + `GetPeriodAsync` đọc lại **khớp** bộ ba đã chụp (E6) | Lệch tổng ⇒ `0006`; kỳ đổi/`null` ⇒ `0005` — cả hai: **0** artifact, run `DaHuy` (hệ thống) theo "Ghi trạng thái lỗi rồi mới ném" dưới bảng (**không** công bố file sai) |
| `DangTao` | `ThatBai` | Lỗi I/O (đĩa đầy, mất kết nối) | Ghi `ThatBai` + `ErrorCode` theo "Ghi trạng thái lỗi rồi mới ném", metric, log `Error`; **xoá** file `.tmp` — **không** tự xoá chứng từ để "chạy tiếp" (`D-190`) |
| `DangTao` | `DaHuy` | (a) **hệ thống**: kỳ đổi (E6, `0005`) hoặc lệch tổng (`0006`); (b) **người** có quyền `eCommerce.Accounting.Export.Request`, lý do ≥ 10 ký tự lưu `CancelReason` | Người không đủ điều kiện ⇒ giữ `DangTao`; huỷ tay thiếu lý do ⇒ `0007`; hệ thống ghi `CancelReason` cố định ≥ 10 ký tự (`Hệ thống: kỳ đã đổi trạng thái (0005)` / `Hệ thống: lệch bất biến tổng (0006)`) + `ErrorCode` |
| `DaTao` | `DaCongBo` | Có quyền `eCommerce.Accounting.Export.Publish` **và** `GetPeriodAsync` đọc lại khớp bộ ba đã chụp, **trước** `UPDATE … WHERE Status = DaTao` (`D-581` (3)) | Thiếu quyền ⇒ `403`; kỳ đổi/`null` ⇒ `DaTao → DaHuy` (hệ thống) + `0005` |
| `DaTao` | `DaHuy` | (a) **hệ thống**: `PublishAsync` thấy kỳ đổi (E6, `0005`); (b) **người** yêu cầu **hoặc** kế toán trưởng, lý do ≥ 10 ký tự (lưu `CancelReason`) | Người thiếu lý do ⇒ `0007`; hệ thống ghi chuỗi cố định như trên — **không** để CHECK §5.3 ném `23514` thay `0005` |
| `DaCongBo` | *bất kỳ* | — | 🔒 **CẤM** — artifact đã công bố **bất biến**; muốn thay ⇒ run mới + `SupersedesRunId` + lý do ≥ 20 ký tự (lưu `SupersedeReason`, `0008`) |
| `ThatBai`/`TuChoi`/`DaHuy` | `[*]` | — (kết thúc không thành công: rời UNIQUE một phần §5.3 ⇒ gọi lại cùng tham số tạo **run mới**, run cũ giữ làm vết — append-only, không `DELETE`, không dùng lại dòng, `D-587` (2)) | — |

**Bất biến sau commit `DangTao` (`D-589` (3), 0 cạnh mới):** mã được phép ném **chỉ** `0005`/`0006` (⇒ `DaHuy`) hoặc lỗi I/O (⇒ `ThatBai`); ném `0002`/`0003`/`0004`/`0011`/`0013`/`0014` khi run đã `DangTao` là **lỗi cài đặt**.

**Ghi trạng thái lỗi rồi mới ném (`KiemTra` → `TuChoi`; `DangTao`/`DaTao` → `DaHuy`/`ThatBai`):** app service ABP ném `BusinessException` ⇒ UoW chính **rollback** ⇒ nếu ghi `TuChoi`/`DaHuy`/`ThatBai` trong UoW đó thì dòng/trạng thái mất, run kẹt `DangTao`/`DaTao` (hoặc `TuChoi` không để lại vết).
Vì vậy: (1) UoW chính đọc lại kỳ / đối chiếu **trước** mọi `UPDATE` dòng run (không giữ khoá dòng); (2) phát hiện lỗi ⇒ UoW chính **không** ghi gì, xoá file `.tmp`/đã ghi (bù trừ, `D-190`);
(3) mở UoW `requiresNew: true, isTransactional: true`: `TuChoi` ⇒ `INSERT` dòng mới (`Status = TuChoi`, `ErrorCode`, `CorrelationId`, bộ ba kỳ nếu đã đọc — dòng run chỉ được ghi lần đầu ở `TuChoi` hoặc `DangTao`, §4.1); `DaHuy`/`ThatBai` ⇒ `UPDATE … SET Status, CancelReason, ErrorCode WHERE Id = … AND Status = «trạng thái nguồn»`; `ThatBai` phát `AccountingExportFailedEto` (outbox) **trong** UoW này (§7.1); `CompleteAsync`; (4) **rồi** mới ném mã lỗi.
Dòng `TuChoi` ghi ở UoW `requiresNew` **trong lúc còn giữ** khoá phân tán của `YeuCau → KiemTra` (khoá nhả sau commit dòng `TuChoi`), log `Warning` mang `RunId` của dòng đó rồi mới ném (`D-588` (1)).
Lỗi khi ghi dòng `TuChoi` (DB hỏng giữa chừng) **không** nuốt — để ngoại lệ ghi nổi lên; **cấm** bắt rồi ném mã gốc như thể đã ghi (`D-588` (3)).
Tiền lệ as-built: `AddressNormalizationAppService.cs:329`, `:369-378` (`GhiLoTuChoiAsync` — **chèn** dòng lô bị từ chối ở UoW riêng `:372`, `CompleteAsync` `:375`, không bắt lỗi ghi, gọi trước `throw` `:363-366`). `UPDATE` khớp 0 dòng (đã đổi bởi luồng khác) ⇒ vẫn ném mã gốc, không ghi đè.

> ⚠️ **Vì sao `DaCongBo` là trạng thái "chết":** file đã công bố là **chứng từ đối chiếu** với cơ quan thuế/kiểm toán.
> Nếu cho sửa tại chỗ thì **không còn gì để đối chiếu** — đúng lớp lỗi mà `REP-001` D8 (`rep-001:76`) và `REP-003` §7.5 (`rep-003:554`) đã cảnh báo.
> Sửa sai sót ⇒ **run mới** và **giữ** run cũ để giải trình "đã sửa cái gì, vì sao".

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Xuất một kỳ — từ yêu cầu tới file có băm

```mermaid
sequenceDiagram
    participant KT as Kế toán
    participant API as AccountingAppService
    participant LOCK as IAbpDistributedLock
    participant REP as IReportFactReader
    participant MAP as AccAccountMappings
    participant W as CsvExportWriter
    participant ST as IAccArtifactStore
    participant DB as PostgreSQL

    KT->>API: «POST /export-runs (ho so, tu ngay, den ngay, pham vi)»
    API->>DB: «tinh IdempotencyKey, tim run SONG cung khoa (ngoai TuChoi, ThatBai, DaHuy)»
    alt «co run song»
        API-->>KT: «tra run do (A2), dang DangTao thi 409 + RunId (E5)»
    else «khong co run song»
        API->>LOCK: «TryAcquire khoa accounting:export:...»
        LOCK-->>API: «handle, null thi Lock:0001 va khong ghi dong»
        Note over API,MAP: «KiemTra D-589 - moi doc va kiem duoi day chay TRUOC khi commit DangTao, ma sai dau tien thang»
        API->>API: «kiem ho so - 0013, 0014, cot chua co nguon 0011»
        API->>REP: «GetPeriodAsync - kiem ky DaChot (D-581)»
        REP-->>API: «PeriodId, ClosedAtUtc, SnapshotHash hoac null (0002)»
        API->>REP: «GetSalesLinesAsync(tu ngay, den ngay)»
        REP-->>API: «dong fact + AsOfUtc + IsStale (0004)»
        API->>REP: «GetSalesDocumentsAsync(tu ngay, den ngay) - dong giam + KenhBan»
        REP-->>API: «SalesDocumentFact, tien diem NULL thi 0011»
        API->>MAP: «tra anh xa Approved hieu luc tai ngay hach toan»
        MAP-->>API: «TaiKhoanNo / TaiKhoanCo / MaThue, thieu thi 0003»
        alt «mot kiem sai - 0002, 0003, 0004, 0011, 0013, 0014»
            API->>DB: «UoW requiresNew - INSERT run TuChoi + ErrorCode, commit»
            API-->>KT: «BusinessException theo ma»
        else «moi kiem dat»
            API->>DB: «INSERT run DangTao + bo ba ky da chup, commit»
            API->>REP: «GetDailySalesAsync(tu ngay, den ngay) - D-585»
            REP-->>API: «DailySalesFact theo o (BusinessDate, Nguon)»
            API->>API: «dung so chep nguyen tu dong fact va anh xa da doc o KiemTra - doc mot lan, dung lai, khong doc lai - doi chieu BR-08 tren so, lech thi 0006»
            loop «ghi theo TUNG DONG (stream)»
                API->>W: «ghi mot dong, lam tron khi in (BR-07)»
            end
            W->>W: «tinh SHA-256 trong luc ghi»
            W->>ST: «ghi .tmp + File.Move atomic, StorageKey tuong doi»
            ST-->>W: «StorageKind / StorageKey / SizeBytes / Sha256»
            W-->>API: «FileHash + RowCount + tong so da in»
            API->>REP: «GetPeriodAsync doc lai truoc DaTao (E6)»
            alt «null hoac khac bo ba da chup»
                API->>DB: «UoW requiresNew - DaHuy + 0005, commit»
                API-->>KT: «eCommerce:Accounting:0005»
            else «khop»
                API->>DB: «INSERT AccExportArtifacts + UPDATE DangTao thanh DaTao»
                API-->>KT: «RunDto: AsOfUtc, FileHash, RowCount, CanhBao[]»
            end
        end
    end
```

### 4.2 Luồng dữ liệu — vì sao `ACC-001` **không** chạm DB giao dịch

| Bước | Việc | Nguồn | Ghi chú |
|---|---|---|---|
| 1 | Job tổng hợp nuôi read-model | `REP-001` (sự kiện + đối chiếu) | `rep-001:50-51` |
| 2 | Kế toán trưởng **chốt kỳ** ⇒ số liệu **đứng yên** | `RepPeriodClose` (as-built `WP-26`) | `ReportAdminAppService.cs:190-263`; ghi vào ngày thuộc kỳ `DaChot` ⇒ `Reports:0011` (`TongHopBaoCaoService.cs:464-478`) |
| 3 | `ACC-001` đọc số qua `IReportFactReader` (hợp đồng của **Reporting**, in-process — `D-183`) | **read-model** | `rep-001:613` — **cấm** query bảng giao dịch |
| 4 | Áp **ánh xạ tài khoản** `Approved` đang hiệu lực (thiếu ⇒ `0003`, **0 file**) | `AccAccountMappings` | ADR-07, `D-187` |
| 5 | Ghi file **stream** + băm qua `IAccArtifactStore` (đĩa, `RootPath` là Setting) | Writer + Store | ADR-02, `D-190` |
| 6 | Lưu vết append-only | `AccExportRuns` + `AccExportArtifacts` | ADR-06 |
| 7 | **Cấm** ghi ngược về module nguồn | — | kế thừa `rep-001:63` |

> 📌 **Vì sao tách hai tầng (số liệu / định dạng) lại quan trọng ở đây:** mục tiêu cuối của kế toán là **file nộp được luôn**
> cho HTKK/eTax (ADR-04), nhưng **định dạng** đó do **phần mềm thuế** quyết định và **đổi theo phiên bản**.
> Nếu trộn công thức vào writer thì mỗi lần HTKK nâng cấp phải **sửa lại số liệu** — sai lầm tốn kém nhất.
> `Mau01Part2Calculator` đã được thiết kế **chính xác** để tránh điều này (`Mau01Part2Calculator.cs:50-57`).

---

## 5. Mô hình dữ liệu

### 5.1 Bảng đăng ký định dạng xuất (export format registry)

**Nguồn sự thật duy nhất về định dạng.** Mọi writer **phải** nằm trong bảng này (khuôn tư duy giống **bảng đăng ký metric** `XC-005` §5.1 và **bảng đăng ký khoá** `XC-003` §5).

| Mã hồ sơ | Định dạng | Gói NuGet cần | Trạng thái | Ghi chú |
|---|---|---|---|---|
| `csv-generic` | CSV cấu hình được: **`;`** · thập phân **`,`** · **UTF-8 BOM** · **CRLF** · **không** dấu nghìn · ngày **`dd/MM/yyyy`** (`D-584`) | **Không cần** | ✅ **GĐ3 — seed DUY NHẤT** | `D-188`; mở trực tiếp bằng Excel/LibreOffice; đổi định dạng = **sửa hồ sơ** |
| `csv-bravo` | CSV (dấu/kiểu số theo hồ sơ) | **Không cần** | ⚠️ **chưa kiểm chứng — KHÔNG seed** | `D-188` (3): là **dữ liệu do kế toán tạo** khi có file thật; **cấm** đánh dấu "đã xác minh" |
| `csv-misa` | CSV (dấu/kiểu số theo hồ sơ) | **Không cần** | ⚠️ **chưa kiểm chứng — KHÔNG seed** | như trên |
| `xlsx-generic` | XLSX (OOXML) | Có — phải thêm **1 dòng** `PackageVersion` | ⛔ **chưa có ở GĐ3** → chọn ⇒ `0013` | GĐ3.1 chỉ khi đủ **4** điều kiện của `D-188` (5) |
| `htkk-mau01` | XLSX/XLS **theo mẫu HTKK** | Có | ⛔ **BỊ CHẶN** — chọn ⇒ `0013` | `D-189`: **0** writer/hồ sơ, **cấm** dựng file theo mẫu bằng suy đoán; `xlsx-generic` **không** mở khoá hồ sơ này |

> 🔒 **GĐ3 chỉ có CSV** (`D-188`): một hàm ghi thuần RFC 4180 (bọc/nhân đôi `"`, BOM **một lần**, `CRLF`, không dòng trống cuối, byte **tất định**), **0** gói NuGet; mọi tham số là dữ liệu `AccExportProfiles`; `Xlsx`/`htkk-mau01` ⇒ fail-closed `0013`, **0** artifact (`D-189`).

### 5.2 Data Dictionary

**Bảng `AccExportProfiles`** — *hồ sơ xuất do kế toán cấu hình; **dữ liệu**, không hard-code*

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✖ | tenant | bắt buộc vì entity là `IMultiTenant` (`XC-004` BR-009) |
| `Code` | `varchar(32)` | ✖ | mã hồ sơ (`csv-generic`, `csv-bravo`…) | **unique** theo tenant |
| `Name` | `varchar(128)` | ✖ | tên hiển thị | |
| `FormatKind` | `int` | ✖ | `Csv=0`, `Xlsx=1` | `Xlsx` **fail-closed** ở GĐ3 ⇒ `0013` (`D-188`) |
| `Delimiter` | `varchar(4)` | ✖ | mặc định `;` | dữ liệu, **không** literal trong code (`D-188`) |
| `DecimalSeparator` | `varchar(4)` | ✖ | mặc định `,` | ⚠️ Excel vi-VN cần `,` (`D-188`) |
| `DateFormat` | `varchar(16)` | ✖ | định dạng mọi cột **ngày** trong allowlist (GĐ3: `NgayHachToan`) | **dữ liệu, không literal — `D-584`**; không default ở DB (ctor + seed đặt); seed `csv-generic` = `dd/MM/yyyy` (mặc định TA, chưa kiểm chứng — K3). **Ngữ pháp đóng:** đúng một lần mỗi token `dd`, `MM`, `yyyy` (thứ tự bất kỳ), giữa các token cùng **một** dấu ngăn ∈ {`/`, `-`, `.`} hoặc không dấu ngăn, ≤ 10 ký tự; từ chối token giờ, `d`/`M`/`yy`, tên tháng/thứ, ngoặc, `\`, `%`, khoảng trắng, dấu ngăn trộn, chuỗi rỗng ⇒ `0014`. Kiểm ở **tạo/sửa hồ sơ** và đầu `KiemTra`; thuộc cùng tập tham số hồ sơ với `Delimiter`/`DecimalSeparator` (A2, BR-03) — artifact cũ **không** sinh lại |
| `Encoding` | `varchar(32)` | ✖ | `utf-8-bom` \| `utf-8` | mặc định `utf-8-bom`; **không BOM ⇒ mất dấu tiếng Việt** (NFR-10) |
| `MoneyDecimals` | `int` | ✖ | số chữ số thập phân của tiền | Cấu hình; **không** hard-code (ADR-08) |
| `ColumnSetJson` | `jsonb` | ✖ | danh sách cột + thứ tự + tiêu đề | 🔒 **Cấm** cột ngoài **allowlist** (§5.4) |
| `IsActive` | `bool` | ✖ | đang dùng | |

**Bảng `AccAccountMappings`** — ***đây là chỗ kế toán trưởng quyết định*** (ADR-07); **append-only, có version**

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✖ | tenant | |
| `SourceKind` | `int` | ✖ | `Revenue=0`, `Discount=1`, `ShippingFee=2`, `ChannelFee=3`, `OutputTax=4`, `ReducedTaxDiff=5`, `LoyaltyDiscount=6`, `NotificationCost=7` | tập **ĐÓNG** — xem §5.5 |
| `DebitAccount` | `varchar(32)` | ✖ | tài khoản **Nợ** — **chuỗi tự do** | chỉ kiểm trim khác rỗng + độ dài ≤ 32; **cấm** quy tắc hình thức (`D-187`) |
| `CreditAccount` | `varchar(32)` | ✖ | tài khoản **Có** — **chuỗi tự do** | như trên; **cấm** hard-code |
| `TaxRateCode` | `varchar(32)` | ✔ | mã mức thuế | tra `TaxRateSchedules.Code` (`modules/Tax/eCommerce.Tax.Domain/RateSchedules/TaxRateSchedule.cs`) |
| `EffectiveFrom` / `EffectiveTo` | `date` | ✖ / ✔ | hiệu lực | **không** chồng khung (kế thừa `XC-006` BR-009) |
| `LegalBasisNote` | `varchar(512)` | ✔ | căn cứ (thông tư, quyết định) | **bắt buộc khi duyệt** `Approved`; rỗng ⇒ `0012` (`D-187`) |
| `Status` | `int` | ✖ | `Draft=0`, `Approved=1`, `Superseded=2`, `Expired=3`, `Cancelled=4` | **chỉ `Approved`** hiệu lực tại ngày hạch toán (kế thừa `XC-006` §3) |
| `ApprovedBy` / `ApprovedAtUtc` | `uuid` / `timestamptz` | ✔ | ai duyệt · khi nào | |
| `Version` | `int` | ✖ | phiên bản | append-only |

**Bảng `AccExportRuns`** — *nhật ký mỗi lần xuất; **append-only***

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✖ | tenant | |
| `ProfileId` | `uuid` | ✖ | hồ sơ xuất | FK nội bộ module |
| `Scope` | `int` | ✖ | `DoanhThu=0`, `HoaDon=1`, `Mau01PhanII=2`, `PhiGuiTin=3` | tập **ĐÓNG** |
| `PeriodFrom` / `PeriodTo` | `date` | ✖ | kỳ xuất | **bắt buộc tường minh** — **cấm** khoảng mở (kế thừa `REP-001` D10, `rep-001:78`) |
| `PeriodId` / `PeriodClosedAtUtc` / `PeriodSnapshotHash` | `uuid` / `timestamptz` / `varchar(64)` | ✔ | **bộ ba kỳ chốt** chụp từ `GetPeriodAsync` lúc `KiemTra` (`D-581` (3)) | `NULL` chỉ khi run dừng ở `YeuCau`/`KiemTra`/`TuChoi`; mọi trạng thái khác **bắt buộc** đủ ba (CHECK §5.3). Đọc lại trước `DaTao` và trong `PublishAsync` so **cả ba** ⇒ bắt "mở lại **rồi chốt lại**" (`ClosedAtUtc`, `SnapshotHash` mới); `PeriodSnapshotHash` = 64 hex như `RepPeriodClose.SnapshotHash` (`RepPeriodClose.cs:33,142-158`); truy vết BR-03 |
| `Status` | `int` | ✖ | theo §3 | |
| `IdempotencyKey` | `varchar(256)` | ✖ | khoá chống trùng — run thường `acc:export:{tenantId}:{scope}:{profileId}:{from}:{to}`, run thay thế `acc:supersede:{tenantId}:{supersedesRunId}` (§7.4) — tất định, **không** thêm bộ đếm lần thử (`D-587` (3)) | **unique một phần** theo tenant: chỉ run **sống** (`Status ∉ {TuChoi, ThatBai, DaHuy}`, §5.3); nhiều run kết thúc không thành công được trùng khoá; `DaCongBo` giữ khoá **vĩnh viễn** (`D-587` (2)) |
| `RequestedBy` / `RequestedAtUtc` | `uuid` / `timestamptz` | ✖ | ai · khi nào | |
| `AsOfUtc` | `timestamptz` | ✔ | **tuổi dữ liệu** tại lúc xuất | kế thừa `REP-001` D7 (`rep-001:75`) |
| `RowCount` | `bigint` | ✔ | số dòng đã ghi | |
| `TotalNet` / `TotalTax` / `TotalGross` | `numeric(18,4)` | ✔ | tổng **số đã in** — `TotalNet = Σ(ThanhTienChuaThue − ChietKhau)` (**net sau chiết khấu**), `TotalTax = Σ TienThue`, `TotalGross = Σ TongThanhToan`, Σ trên **mọi** dòng của file (§6.4), mỗi số hạng đã làm tròn in (BR-07, `D-188` (2)) = số kế toán thấy khi cộng file | **bất biến** BR-08 ⇒ `TotalGross = TotalNet + TotalTax` (`TC-03`; dòng giảm có `TienThue = 0`). **Không** đối chiếu với read-model hay với Σ sổ (`D-586` (3)): BR-08 (i)–(iii) chạy trên **sổ** (thang chép nguyên, ADR-09); ba cột này có thể khác Σ sổ tối đa `½ × 10^−MoneyDecimals` × số dòng (ADR-08) — chênh này **không** kiểm, **không** `0006`, **không** cảnh báo (`D-586` (4)). Theo sổ: `Σ(Revenue + Discount) = RevenueNet` (`D-574`), `Σ LoyaltyDiscount` = Σ tiền điểm fact chứng từ ⇒ net **sổ** = `RevenueNet − Σ LoyaltyDiscount` (`D-582` (3) theo `D-586` (2); doanh thu kế toán `D-166` (2)); **không** so net thẳng với `RevenueNet` — `RevenueNet` read-model **gộp** điểm (`AnhXaNguonBanHang.cs:37-46,76-85` chỉ chép `DiscountTotal`, không đọc `PointsUsedAmount`); lệch ⇒ `0006` |
| `FileHash` | `varchar(64)` | ✔ | `SHA-256` của artifact | so khớp khi xuất lại |
| `PublishedBy` / `PublishedAtUtc` | `uuid` / `timestamptz` | ✔ | công bố | |
| `SupersedesRunId` | `uuid` | ✔ | run bị thay thế | chỉ điền khi sinh run mới; đi kèm `SupersedeReason`; khoá của run mang cột này = `acc:supersede:{tenantId}:{SupersedesRunId}` ⇒ ≤ **1** run thay thế sống mỗi run gốc (`D-587` (3)). Chiều ngược `ExportRunDto.SupersededByRunId` **tính khi đọc** từ cột này, **0** cột mới (`D-587` (4)) |
| `CancelReason` | `varchar(512)` | ✔ | lý do huỷ run | **bắt buộc khi `Status = DaHuy`** (≥ 10 ký tự); người thiếu ⇒ `0007`; hệ thống ghi chuỗi cố định (§3) |
| `WarningsJson` | `jsonb` | ✔ | cảnh báo **không chặn** xuất | mảng `{code, count}`, `code` thuộc tập **đóng** `KenhBanRong` (`D-583` (2)) · `NguoiMuaThieu` (`D-191`); **0** PII, **0** số chứng từ; `NULL` = không cảnh báo; `GetRunAsync` trả lại ở `CanhBao[]` |
| `SupersedeReason` | `varchar(512)` | ✔ | lý do thay thế run | **bắt buộc khi `SupersedesRunId` khác `NULL`** (≥ 20 ký tự) |
| `ErrorCode` | `varchar(64)` | ✔ | mã lỗi nếu `ThatBai`/`TuChoi`/`DaHuy` do hệ thống | `eCommerce:Accounting:*` — `TuChoi`: `0002`/`0003`/`0004`/`0011`/`0013`/`0014` (đúng **một** mã — mã sai đầu tiên của `KiemTra`, `D-588` (1), `D-589` (1)); `DaHuy`: `0005`/`0006`; `ThatBai`: lỗi I/O. Ghi ở UoW `requiresNew` trước khi ném (§3); `403`/`0001`/`Lock:0001`/A2 **không** sinh dòng (`D-588` (2)) |
| `CorrelationId` | `varchar(64)` | ✖ | nối chuỗi log | `XC-005` BR-002 |

**Bảng `AccExportArtifacts`** — *tệp đã sinh; **bất biến***

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính | |
| `TenantId` | `uuid` | ✖ | tenant | |
| `RunId` | `uuid` | ✖ | FK nội bộ, **cascade** | |
| `FileName` | `varchar(256)` | ✖ | tên file tải về | **tất định** (chứa kỳ + `RunId` rút gọn) |
| `ContentType` | `varchar(128)` | ✖ | `text/csv`, `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` | |
| `StorageKind` | `int` | ✖ | `Disk=0`, `Database=1`, `ObjectStorage=2` | GĐ3 ghi **`Disk=0`** qua `IAccArtifactStore`; `ObjectStorage` **giữ chỗ** (`D-190`) |
| `StorageKey` | `varchar(512)` | ✖ | `{TenantId:N}/{yyyy}/{MM}/{RunId:N}/{FileName}` | tương đối; làm sạch `/\`/`..`/tuyệt đối/control; ra ngoài root ⇒ từ chối; **cấm** lộ ra API (`D-190`) |
| `SizeBytes` | `bigint` | ✖ | kích thước | tính trong lúc ghi |
| `Sha256` | `varchar(64)` | ✖ | băm nội dung | ⭐ cột **đối chiếu** chính; tải = **đúng byte** này (`D-192`) |
| `ContainsBuyerPii` | `bool` | ✔ | file chứa tên/MST người mua | nullable, mặc định `NULL`/`false`; chỉ `Scope.HoaDon` bật (`D-191`) |
| `CreatedAtUtc` | `timestamptz` | ✖ | thời điểm sinh | |

### 5.3 Index & ràng buộc

| Loại | Cột / biểu thức | Mục đích |
|---|---|---|
| **UNIQUE** | `AccExportProfiles (TenantId, Code)` | một mã hồ sơ / tenant |
| **UNIQUE một phần** | `AccExportRuns (TenantId, IdempotencyKey) NULLS NOT DISTINCT WHERE Status NOT IN (TuChoi, ThatBai, DaHuy)` (giá trị số theo enum; tên `UX_AccExportRuns_Tenant_IdempotencyKey_Live` là **hằng** trên entity) | ⭐ **hàng rào cuối** chống xuất trùng (BR-05, NFR-05) cho run **sống**; run kết thúc không thành công rời index ⇒ xuất lại cùng tham số tạo run mới, không `23505` (`D-587` (1)(2)). ⚠️ Filter viết dạng **loại trừ** `NOT IN` (không liệt kê trạng thái sống): giá trị enum thêm cuối dải (`D-17`) **mặc định giữ khoá** (fail-closed); thêm một trạng thái kết thúc không thành công mới ⇒ migration mới tạo lại index + dòng `D-xx`. App bắt `23505` **chỉ khi** `ConstraintName` = hằng tên index ⇒ đọc lại ở UoW `requiresNew` ⇒ trả run sống (A2); tên khác ⇒ ném tiếp. Khuôn as-built: `UX_AddrUnitMappingImports_Tenant_SourceHash_Applied` — `HasFilter` + SQL thô `NULLS NOT DISTINCT`, lô bị từ chối cùng hash vẫn ghi được (`AddressDbContextModelCreatingExtensions.cs:347-351`, hằng `UnitMappingImport.TenIndexUniqueLoDaAp` `UnitMappingImport.cs:18-19`), bắt `23505` theo tên (`LaTrungHashLoDaAp`, `AddressNormalizationAppService.cs:380-395`), đọc lại ở UoW mới (`:316-321` → `:329`) |
| **EXCLUDE** hoặc **UNIQUE** + guard | `AccAccountMappings (TenantId, SourceKind)` + `daterange(EffectiveFrom, EffectiveTo, '[]')` | **chặn chồng khung hiệu lực** (kế thừa `XC-006` BR-009 — dùng `EXCLUDE USING gist`) |
| CHECK | `AccAccountMappings.EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom` | dữ liệu hợp lệ |
| CHECK | `AccExportRuns.PeriodTo >= AccExportRuns.PeriodFrom` | kỳ hợp lệ |
| CHECK | `AccExportRuns.Status <> DaHuy OR char_length(CancelReason) >= 10` | huỷ **phải** có lý do lưu vết (BR-18; `D-190`) |
| CHECK | `AccExportRuns.SupersedesRunId IS NULL OR char_length(SupersedeReason) >= 20` | thay thế **phải** có lý do ≥ 20 ký tự (BR-18) |
| CHECK | `AccExportRuns.Status IN (YeuCau, KiemTra, TuChoi) OR (PeriodId IS NOT NULL AND PeriodClosedAtUtc IS NOT NULL AND PeriodSnapshotHash IS NOT NULL)` (giá trị số theo enum) | run đã qua `KiemTra` **phải** mang bộ ba kỳ để `PublishAsync` so được (`D-581` (3), BR-03) |
| INDEX | `AccExportRuns (TenantId, Scope, PeriodFrom, PeriodTo)` | tra lịch sử theo kỳ |
| **UNIQUE** | `AccExportArtifacts (TenantId, RunId, FileName)` | lấy file của một run (tiền tố `(TenantId, RunId)` dùng được cho tra cứu) **và** chặn 2 luồng ghi trùng artifact cho 1 run — hàng rào DB của §8.2 #7 |
| **KHÔNG** FK chéo miền | — | **cấm** FK tới `OrdOrders`/`EInvInvoices` — kế thừa `REP-001` D14 (`rep-001:82`): liên kết bằng **giá trị tham chiếu mềm** |

> ✅ **Đã kiểm chứng (`D-171`, 24/11/2026):** `CREATE EXTENSION btree_gist` + `EXCLUDE USING gist` **chạy thật** trên PostgreSQL 17 (migration `Add_Tax_Module.cs:118-130`, `PostgreSqlSchemaTests` 96/96 pass, lỗi `23P01`).
> `ACC-001` dùng cùng khuôn cho `AccAccountMappings`; vì `EXCLUDE` **không** có mệnh đề `WHERE`, phải mã hoá `Status` vào khoá (`D-171` (2)) — chọn cách ở WP, kèm **4 ca đối chứng** trước `migrations add` (`D-171` (3)).

### 5.4 Allowlist cột xuất — **cấm** đưa cột ngoài danh sách

Kế toán có thể cấu hình cột (`ColumnSetJson`), nhưng **chỉ** trong **allowlist**. Lý do: file xuất chứa dữ liệu khách hàng và **bị gửi ra ngoài** (email, kiểm toán) ⇒ đây là **biên rò dữ liệu**, không phải chuyện tiện lợi (kế thừa tư duy `XC-005` D6, `XC-005-observability-log-metric.md:56`).

| Nhóm | Cột **được** phép | Cột **CẤM** vào file | Lý do |
|---|---|---|---|
| Đơn | `SoDonHang`, `NgayHachToan`, `KenhBan` | `TienTe` | GĐ3 **đơn tiền tệ VND** — 18 cột (`D-195`); đơn vị tiền do `Money` + cấu hình tenant quyết định, **không** thành cột; đa tiền tệ ⇒ `D-xx` mới |
| Hàng | `MaSKU`, `TenHangHoa`, `SoLuong`, `DonGiaChuaThue` | ảnh, mô tả dài | không cần cho hạch toán |
| Tiền | `ThanhTienChuaThue`, `ChietKhau`, `TienThue`, `TongThanhToan`, `PhiSan`, `PhiVanChuyen` | — | `decimal` + làm tròn theo dòng |
| Thuế | `MaThue`, `ThueSuat`, `TienThueTheoMuc` | — | khớp `XC-001` BR-010 |
| Hạch toán | `TaiKhoanNo`, `TaiKhoanCo`, `DienGiai` | — | từ `AccAccountMappings` |
| Người mua | `TenNguoiMua`, `MstNguoiMua` (**duy nhất** `Scope.HoaDon`, **không** có trong `ColumnSetJson` mặc định, bật theo hồ sơ + permission `Export.BuyerPii`) | `SoDienThoai`, `Email`, `SoCanCuoc`, `DiaChiDayDu`, mọi PII khác | 🔒 **BR-14** — mặc định **TẮT**; cờ `ContainsBuyerPii` + audit; cột ngoài allowlist ⇒ `0009`, **0** file (`D-191`) |

> 🔒 **Căn cứ PII:** hồ sơ **P7** + `R3-5` (NĐ 13/2023) — **không** phải `XC-005` BR-005 (log) hay `XC-004` BR-014 (redirect URI); **không** kết luận "đã tuân thủ" (`D-191`). Scope `DoanhThu`/`Mau01PhanII`/`PhiGuiTin`: **0** cột người mua; buyer **chỉ** từ `GetInvoiceLinesAsync`, thiếu ⇒ ô rỗng + cảnh báo, **cấm** bịa.

### 5.5 Ánh xạ `SourceKind` → nguồn số liệu (registry)

| `SourceKind` | Nguồn số liệu | Đã có trong code? | Ghi chú |
|---|---|---|---|
| `Revenue` | `RptFactSalesLines` qua `IReportFactReader.GetSalesLinesAsync` (`D-183`) | 🔶 bảng **có** (`FactSalesLine.cs:17`), **hợp đồng đọc chưa có** | doanh thu = `Σ thành tiền dòng − chiết khấu chứng từ`, VAT tách (`D-47`; `ReportingConsts.cs:13`); chiết khấu **dòng** ở cột `ChietKhau` của dòng `Revenue` |
| `Discount` | chiết khấu **cấp chứng từ**: `RptFactSalesDocuments.DocumentDiscount` qua `GetSalesDocumentsAsync` (`D-582` (4)) | ❌ bảng + method **chưa có** (kế hoạch `WP-34`, chủ = Reporting) | **đúng một** dòng mỗi chứng từ khi > 0, **không** phân bổ xuống dòng hàng (`D-582` (1), `D-570` (4)) |
| `ShippingFee` | ❌ **chưa có nguồn** — fact dòng **không** có phí ship thu khách (`AnhXaNguonBanHang.cs:68-120` không đọc `ShippingTotal`; `D-574` (1)(2): ship thu là cột thông tin riêng, không thuộc doanh thu ròng) | ❌ chưa | GĐ3 scope `DoanhThu` sinh **0** dòng `ShippingFee` (không đòi ánh xạ của nó); hồ sơ có cột `PhiVanChuyen` ⇒ `0011`, **cấm** ghi `0` (BR-16/BR-17); mở cần nguồn read-model + `D-xx` mới |
| `ChannelFee` | `RptChannelDailyPerformance` (`ChannelFeeEstimatedAmount`; `ChannelFeeActualAmount` **luôn `NULL`** + `SettlementPending`) | ❌ chưa | **Cấm** đọc `Order.ChannelFeeAmount` (BR-01/`D-183`); **cấm** ghi `0` thay "chưa biết" (`D-179`); kỳ chốt **trước** `WP-33` **không** có số `REP-003` (cờ đọc, `D-572` (2)) ⇒ hồ sơ cần phí sàn cho kỳ đó ⇒ `0011` |
| `OutputTax` / `ReducedTaxDiff` | `Mau01Part2Calculator` | ✅ **CÓ** (`Mau01Part2Calculator.cs:58`) | ⚠️ **chặn một phần** bởi F2 (`OrderLine` thiếu snapshot thuế) |
| `LoyaltyDiscount` | `RptFactSalesDocuments.LoyaltyDiscountAmount` qua `GetSalesDocumentsAsync` (`D-582` (4)) — **dòng giảm riêng** của scope `DoanhThu` | ❌ bảng + method **chưa có** (kế hoạch `WP-34`) | **Đã chốt** `D-166`: giảm trừ doanh thu khi điểm **được dùng cho đơn bán**; **đúng một** dòng mỗi chứng từ khi > 0, **cấm** cộng vào `Discount`; thiếu ánh xạ ⇒ `0003`. **Giá trị tiền:** `BanLe` = snapshot `RetailBill.PointsUsedAmount` (`RetailBill.cs:232`); `DonHang` **chưa** có snapshot (`LoyRedemptions.Amount` là **điểm**, `D-492` (1)(c)) ⇒ Reporting ghi `NULL` ⇒ `0011`, **cấm** tự quy đổi; tỉ lệ + nơi giữ = câu kế toán **K6** (`D-500`); cách Reporting biết đơn có lần tiêu = `arch` chốt ở DoR `WP-34` |
| `NotificationCost` | read-model (scope `PhiGuiTin` qua `IReportFactReader`) | ❌ chưa | **`D-193`**: **chi phí kỳ** (không vào giá vốn); kỳ = `OccurredAtUtc` UTC+7; giữ đúng 8 cột sổ chi phí, **không** `OrderId`, **cấm** join sổ chi phí với bảng đơn; thuế GTGT đầu vào thuộc Phần I Mẫu 01 ⇒ **0** dòng thuế mua vào; số hiệu Nợ/Có = `D-187` |

**Nguồn cột `KenhBan` theo dòng (`D-583` (2)) — kênh **không** tham gia chọn `AccAccountMappings` (§1, `XC-006`):**

| Dòng | `KenhBan` | Rỗng/thiếu ⇒ |
|---|---|---|
| Gắn chứng từ `DonHang` (`Revenue`, `Discount`, `LoyaltyDiscount`, …) | `SalesDocumentFact.ChannelCode` (nối dòng fact ↔ chứng từ theo `(Nguon, DocumentId)`, `FactSalesLine.cs:28,30`) | `ChannelCode IS NULL` ⇒ ô **rỗng** + **một** cảnh báo `KenhBanRong` (đếm số chứng từ) lưu ở `AccExportRuns.WarningsJson` (§5.2), file **vẫn** sinh; **cấm** điền giá trị đoán |
| Gắn chứng từ `BanLe` (hoá đơn POS, `D-18`) | chuỗi **`BanLe`** (read-model giữ `ChannelCode = NULL`, **cấm** sentinel — `D-180` (2)) | — |
| `ChannelFee` | `RptChannelDailyPerformance.ChannelCode` (grain ngày × kênh × shop, `D-180`) | — |
| Không gắn chứng từ/kênh theo bản chất (`NotificationCost`) | ô **rỗng**, **không** cảnh báo | — |

> 📌 **Giá vốn (bút toán 632/156) — TẠM ĐÓNG bởi `D-195`:** GĐ3 **0** giá trị `SourceKind.CostPrice`, **0** cột giá vốn/`CostMissing` ở §6.4; giá vốn ở báo cáo (`D-177`/`D-181`/`D-186`). Mở lại cần đủ 4 điều kiện của `D-195` (fact có cột giá vốn, `PRC-001` có đường ghi, ánh xạ Nợ/Có do kế toán trưởng cấp, thiếu ⇒ `NULL` **cấm `0`**). Lãi gộp (`GrossMargin1/2`, `D-181`) **không** phải số liệu kế toán ⇒ **không** xuất.

### 5.6 ⚠️ CƠ CHẾ TIỀN TỐ KHOÁ THẬT (kế thừa `XC-003` §5.4)

Khoá Redis **không** bằng đúng chuỗi hàm sinh khoá trả về. ABP ghép thêm tiền tố theo công thức **không có dấu phân cách**:

```
khoá_thật = AbpDistributedLockOptions.KeyPrefix + tên_khoá
```

**Bằng chứng trong code (đã kiểm bằng `read`):**

| Hạng mục | Giá trị | File |
|---|---|---|
| `KeyPrefix` | `"ecommerce:"` (chữ thường, **có** dấu `:`) — khoá lock; cache dùng cùng tiền tố (:249) | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:264` |
| Cách ghép | *"ABP ghép tiền tố với tên khoá **KHÔNG có dấu phân cách**: `KeyPrefix + name`"* | `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:256` |
| ✅ Mẫu **ĐÚNG** — khoá module **không** chứa tiền tố | `channel:{channelCode}:{shopId}:token-refresh` ⇒ khoá thật `ecommerce:channel:…` | `modules/ChannelHub/eCommerce.ChannelHub.Domain/ChannelHubConsts.cs:23` |
| 🔒 Quy tắc | *"**Tên khoá do module sinh KHÔNG chứa tiền tố** … nếu không sẽ thành **tiền tố đôi**"* | `docs/features/cross-cutting/XC-003-khoa-phan-tan-quy-uoc.md:255-256` |

⇒ **Khoá của `ACC-001` PHẢI** sinh dạng **`accounting:…`** (không tiền tố):

| Khoá (mẫu) | Hàm sinh khoá | Dùng cho | TTL đề xuất |
|---|---|---|---|
| `accounting:export:{tenantId}:{scope}:{from}:{to}` | `AccountingLockKeys.Export(tenantId, scope, from, to)` | đảm bảo **1 kỳ chỉ 1 lần sinh file** đồng thời | **300 s** |
| `accounting:mapping:{tenantId}:{sourceKind}` | `AccountingLockKeys.AccountMapping(tenantId, sourceKind)` | sửa/duyệt ánh xạ tài khoản | **30 s** |

> ✅ **Kiểm lại 24/11/2026 (`F1` §15.2):** các hàm sinh khoá hiện có — `TaxLockKeys.Classification`/`RateSchedule` (`tax:…`) và
> `eCommerceConsts.LockKeys.InventorySku` (`inventory:…`) — **không** chứa tiền tố, đúng `XC-003` §5.4; đã có test chặn tiền tố
> (`LockKeyPrefixTests`). `ACC-001` **phải** sinh khoá dạng `accounting:…` như bảng trên.

---

## 6. Hợp đồng API

### 6.1 Application Service

```csharp
namespace eCommerce.Accounting;

/// 🔒 [Authorize] Ở CẤP CLASS — BẮT BUỘC.
/// ABP KHÔNG tự bảo vệ application service; tiền lệ lỗi đã xảy ra thật ở ChannelAppService
/// (src/eCommerce.Application/Channels/ChannelAppService.cs:22-28).
[Authorize]
public interface IAccountingExportAppService : IApplicationService
{
    Task<PagedResultDto<ExportProfileDto>> GetProfilesAsync(GetExportProfilesInput input);

    /// Hồ sơ xuất là DỮ LIỆU kế toán tạo (D-188 (1)(3), D-584 (1)). Kiểm: cột ngoài allowlist ⇒ 0009;
    /// DateFormat ngoài ngữ pháp ⇒ 0014; FormatKind khác Csv ⇒ 0013; Code trùng trong tenant ⇒ 0015
    /// (hàng rào DB: UNIQUE (TenantId, Code)); cột TenNguoiMua/MstNguoiMua cần Export.BuyerPii (403, D-191).
    Task<ExportProfileDto> CreateProfileAsync(CreateExportProfileDto input);
    /// Sửa TẠI CHỖ, áp cho run tạo SAU; run/artifact đã có KHÔNG đổi (hồ sơ đọc một lần lúc KiemTra, §8.2 #4).
    /// Kiểm như CreateProfileAsync; không xoá hồ sơ — tắt bằng IsActive = false.
    Task<ExportProfileDto> UpdateProfileAsync(Guid id, UpdateExportProfileDto input);

    /// Tạo yêu cầu xuất. Idempotent theo IdempotencyKey: có run SỐNG cùng khoá ⇒ trả LẠI run đó (BR-05, A2);
    /// run trước TuChoi/ThatBai/DaHuy ⇒ tạo run MỚI (UNIQUE một phần §5.3, D-587 (2)). Run gốc DaCongBo đã bị
    /// thay thế ⇒ vẫn trả run gốc, kèm SupersededByRunId (D-587 (4)). 23505 có ConstraintName = hằng tên index
    /// ⇒ đọc lại run sống ở UoW requiresNew: true (transaction cũ đã hỏng); 23505 tên khác ⇒ ném tiếp (D-587 (5)).
    /// KiemTra (D-589 (1)): hồ sơ 0013 → 0014 → cột chưa nguồn 0011 → GetPeriodAsync 0002 → đọc dòng scope
    /// (IsStale 0004, LoyaltyDiscountAmount NULL 0011) → ánh xạ Approved 0003; sai ⇒ INSERT dòng TuChoi ở UoW
    /// requiresNew trong lúc còn giữ khoá, lỗi ghi không nuốt, rồi mới ném (§3, D-588). Sau commit DangTao dùng lại
    /// số liệu + ánh xạ đã đọc, KHÔNG gọi lại GetSalesLinesAsync/GetSalesDocumentsAsync; chỉ đọc GetDailySalesAsync
    /// (0006) và GetPeriodAsync đọc lại (0005) (D-589 (2)(3)).
    Task<ExportRunDto> CreateRunAsync(CreateExportRunDto input);

    /// ExportRunDto.SupersededByRunId tính khi đọc ở cả GetRunAsync/GetRunsAsync (D-587 (4)).
    Task<ExportRunDto> GetRunAsync(Guid id);

    Task<PagedResultDto<ExportRunDto>> GetRunsAsync(GetExportRunsInput input);

    /// Công bố ⇒ DaCongBo (bất biến). Cần quyền riêng (BR-04). Đọc lại GetPeriodAsync TRƯỚC UPDATE … WHERE Status = DaTao;
    /// khác bộ ba Period* đã chụp / null ⇒ DaHuy (hệ thống, UoW requiresNew đã Complete) rồi ném 0005 (§3, D-581 (3)).
    Task<ExportRunDto> PublishAsync(Guid id);

    /// Huỷ khi CHƯA công bố (gồm cả `DangTao`); lý do >= 10 ký tự lưu `CancelReason` (Bảng §3).
    Task<ExportRunDto> CancelAsync(Guid id, string reason);

    /// Tải artifact đã công bố. KHÔNG sinh lại file (BR-05).
    Task<IRemoteStreamContent> DownloadArtifactAsync(Guid artifactId);

    /// Đối chiếu tổng: dựng lại SỔ (hàm thuần, số chép nguyên) từ read-model của đúng kỳ đã chụp,
    /// so BR-08 (i)–(iii) ở cùng thang (ADR-09, D-586 (2)), trả số lệch (phải = 0).
    /// KHÔNG đưa TotalNet/TotalTax/TotalGross (số in) vào đối chiếu, KHÔNG so với read-model hay Σ sổ (D-586 (3)).
    Task<ExportReconciliationDto> ReconcileRunAsync(Guid id);

    /// Sinh run mới thay thế run đã công bố (lý do >= 20 ký tự, lưu `SupersedeReason`) — CẤM sửa artifact cũ.
    /// IdempotencyKey run mới = acc:supersede:{tenantId}:{supersedesRunId} (§7.4, D-587 (3)): gọi lại (lần 2) khi run
    /// thay thế còn sống ⇒ trả run đó, KHÔNG ghi đè SupersedeReason; run thay thế TuChoi/ThatBai/DaHuy ⇒ gọi lại tạo
    /// run mới. Run gốc DaCongBo giữ khoá gốc. Sửa tiếp sau khi run thay thế DaCongBo ⇒ supersede chính run thay thế.
    Task<ExportRunDto> SupersedeRunAsync(SupersedeExportRunInput input);

    /// Ánh xạ tài khoản — kế toán nhập, kế toán trưởng duyệt (ADR-07).
    Task<PagedResultDto<AccountMappingDto>> GetMappingsAsync(GetAccountMappingsInput input);
    Task<AccountMappingDto> CreateMappingDraftAsync(CreateAccountMappingDto input);
    /// Duyệt bắt buộc có LegalBasisNote (không rỗng) — thiếu ⇒ 0012 (D-187).
    Task<AccountMappingDto> ApproveMappingAsync(Guid id);
}

/// Hợp đồng đọc read-model — do REPORTING khai (D-183), KHÔNG phải ACC-001.
/// Khai tại modules/Reporting/eCommerce.Reporting.Application.Contracts; cài đặt trên Rpt*.
/// In-process: KHÔNG kế thừa IApplicationService / hoặc [RemoteService(IsEnabled = false)] ⇒ ABP KHÔNG sinh route,
/// KHÔNG permission riêng; tenant lấy từ ICurrentTenant (không nhận tenantId — khuôn ReportAdminAppService).
/// Tên 4 method đầu chốt theo D-183; method 5 = D-581, method 6 = D-582, method 7 = D-585. Kế hoạch WP-34 — hôm nay 0 symbol.
public interface IReportFactReader
{
    Task<IReadOnlyList<«SalesFactLine»>> GetSalesLinesAsync(«kỳ»);
    Task<IReadOnlyList<«InvoiceFactLine»>> GetInvoiceLinesAsync(«kỳ»);
    Task<IReadOnlyList<«InventorySnapshotFact»>> GetInventorySnapshotsAsync(«ngày»);
    Task<IReadOnlyList<«ChannelPerformanceFact»>> GetChannelPerformanceAsync(«kỳ»);

    /// D-581: kỳ DaChot DUY NHẤT của tenant có FromDate <= from VÀ to <= ToDate, hoặc null
    /// (duy nhất nhờ EXCLUDE D-171). Vắt hai kỳ / chạm Mo, DangChot, DaMoLai ⇒ null ⇒ Accounting:0002.
    Task<PeriodCloseFact?> GetPeriodAsync(DateOnly from, DateOnly to);

    /// D-582 (4): một dòng mỗi chứng từ (RptFactSalesDocuments) — chiết khấu + tiền điểm cấp chứng từ + kênh.
    Task<IReadOnlyList<SalesDocumentFact>> GetSalesDocumentsAsync(DateOnly from, DateOnly to);

    /// D-585: một phần tử mỗi dòng RptAggDailySales có from <= BusinessDate <= to (0 cột mới, 0 migration).
    /// Revenue = RevenueNet của REP-002 (D-574) — nguồn vế phải của BR-08 (i), so theo ô (BusinessDate, Nguon).
    Task<IReadOnlyList<DailySalesFact>> GetDailySalesAsync(DateOnly from, DateOnly to);
}

public sealed record DailySalesFact(               // không lộ LineAmountTotal / VatTotal / Quantity / AggregatedAtUtc
    DateOnly BusinessDate, int Nguon, decimal Revenue, decimal DocumentDiscountTotal, int DocumentCount);

public sealed record PeriodCloseFact(              // không lộ CloseReason / ClosedBy / ReopenReason
    Guid PeriodId, DateOnly FromDate, DateOnly ToDate, int Status, DateTime ClosedAtUtc, string SnapshotHash);

public sealed record SalesDocumentFact(
    int Nguon, Guid DocumentId, string DocumentNumber, DateOnly BusinessDate, DateTime OccurredAtUtc,
    decimal DocumentDiscount,          // NOT NULL, >= 0
    decimal? LoyaltyDiscountAmount,    // NULL = chưa có nguồn tiền điểm ⇒ 0011; 0 = không tiêu điểm
    string? ChannelCode);              // D-583: DonHang = Order.ChannelCode; BanLe = null
// «SalesFactLine» tối thiểu (as-built RptFactSalesLine, FactSalesLine.cs:25-61): BusinessDate · Nguon · DocumentId
// · DocumentNumber · Sku · ProductName · Quantity (decimal) · UnitPrice · LineDiscount · LineAmount (chưa VAT)
// · VatPercent · VatAmount · AsOfUtc/IsStale (kế hoạch).

/// Hàm THUẦN — tách khỏi I/O (ADR-02). Test được toàn bộ, không cần DB.
/// Sổ giữ số tiền CHÉP NGUYÊN từ fact (D-582 (2)), KHÔNG làm tròn — đối chiếu BR-08 chạy trên sổ;
/// làm tròn MoneyDecimals chỉ ở IExportWriter khi in (BR-07).
public interface IAccountingLedgerBuilder
{
    AccountingLedger Build(IReadOnlyList<«FactLine»> facts, IReadOnlyList<AccountMapping> mappings);
}

/// Writer theo định dạng — 1 implementation cho mỗi FormatKind (ADR-03).
/// GĐ3 chỉ có Csv; FormatKind khác ⇒ ném "định dạng chưa hỗ trợ" 0013 (D-188/D-189).
public interface IExportWriter
{
    ExportFormatKind Kind { get; }
    Task<ExportWriteResult> WriteAsync(
        AccountingLedger ledger, ExportProfile profile, Stream output, CancellationToken ct = default);
}

/// Cổng DUY NHẤT ghi/đọc artifact (D-190) — cấm File.Write*/File.OpenRead rải rác.
public interface IAccArtifactStore
{
    Task<StoredArtifact> GhiAsync(Guid runId, string fileName, Stream content, CancellationToken ct = default);
    Task<Stream> MoDeDocAsync(Guid artifactId, CancellationToken ct = default);
}

public sealed record ExportWriteResult(long RowCount, string Sha256, decimal TotalNet, decimal TotalTax, decimal TotalGross); // Σ số ĐÃ IN

/// Trích — chỉ trường do D-587 thêm; các trường khác theo cột §5.2 (map tay, ghi chú #1).
public class ExportRunDto
{
    // ... Id, Status, IdempotencyKey, SupersedesRunId, AsOfUtc, RowCount, FileHash, CanhBao[] ...
    /// Id của run SỐNG duy nhất có SupersedesRunId = Id này (UNIQUE một phần §5.3 bảo đảm ≤ 1), null nếu không có.
    /// Tính khi đọc, 0 cột, 0 migration; KHÔNG lần theo chuỗi để trả run cuối (D-587 (4)).
    public Guid? SupersededByRunId { get; set; }
}
```

> 🔒 **`ACC-001` cấm** tham chiếu `Reporting.Domain`, `IRepository<Rpt*>`, `OrdOrders`/`OrdOrderLines`/`InvStockLedger`; **cấm** dùng `IReportAppService` cho số kế toán — nó chỉ có số **tổng hợp** cho UI (`IReportAppService.cs:13-29`, `D-183`).
> Việc bổ sung `IReportFactReader` thuộc **WP GĐ3 của Reporting**, không phải `ACC-001`; `ACC-001` chỉ tiêu thụ.

**Ghi chú thiết kế (đều có căn cứ):**

| # | Ghi chú | Căn cứ |
|---|---|---|
| 1 | **Không** dùng AutoMapper — **map tay** | `Directory.Packages.props:70` đã bỏ `Volo.Abp.AutoMapper` vì advisory |
| 2 | `IRemoteStreamContent` là kiểu ABP dùng cho tải file | `XC-006` §6.1 dùng cùng kiểu (`ExportMau01Async`) — `XC-006-phan-loai-thue-gtgt.md:310` |
| 3 | Mọi ghi đi qua **Unit of Work** | quy ước bất biến #8 của dự án; `rep-001:80` (D12) |
| 4 | `[Authorize]` cấp class **bắt buộc** | `ChannelAppService.cs:22-28` + `XC-006-phan-loai-thue-gtgt.md:497` |
| 5 | Khoá phân tán bao **ngoài** UoW | `XC-003` §12 (`XC-003-khoa-phan-tan-quy-uoc.md:412-413`) |

### 6.2 REST endpoint

| Method | Route | Quyền | Mô tả |
|---|---|---|---|
| `GET` | `/api/accounting/export-profiles` | `eCommerce.Accounting.Export.View` | danh sách hồ sơ xuất |
| `POST` | `/api/accounting/export-profiles` | ⭐ `eCommerce.Accounting.Profile.Manage` | tạo hồ sơ — `0009`/`0013`/`0014`/`0015`; cột người mua cần thêm `Export.BuyerPii` |
| `PUT` | `/api/accounting/export-profiles/{id}` | ⭐ `eCommerce.Accounting.Profile.Manage` | sửa hồ sơ (áp cho run tạo sau) — kiểm như tạo |
| `POST` | `/api/accounting/export-runs` | `eCommerce.Accounting.Export.Request` | tạo yêu cầu xuất (idempotent) |
| `GET` | `/api/accounting/export-runs` | `eCommerce.Accounting.Export.View` | lịch sử lần xuất |
| `GET` | `/api/accounting/export-runs/{id}` | `eCommerce.Accounting.Export.View` | chi tiết 1 lần xuất |
| `POST` | `/api/accounting/export-runs/{id}/publish` | ⭐ `eCommerce.Accounting.Export.Publish` | công bố (bất biến hoá) |
| `POST` | `/api/accounting/export-runs/{id}/cancel` | `eCommerce.Accounting.Export.Request` | huỷ khi chưa công bố |
| `GET` | `/api/accounting/artifacts/{id}/download` | `eCommerce.Accounting.Export.Download` | tải file — **lọc `TenantId`** trên dòng artifact **trước khi** mở file; trả **đúng byte** đã băm (`D-190`/`D-192`) |
| `POST` | `/api/accounting/export-runs/{id}/reconcile` | `eCommerce.Accounting.Export.Reconcile` | đối chiếu tổng (phải lệch 0) |
| `POST` | `/api/accounting/export-runs/{id}/supersede` | ⭐ `eCommerce.Accounting.Export.Publish` | sinh run thay thế |
| `GET` | `/api/accounting/account-mappings` | `eCommerce.Accounting.Mapping.View` | xem ánh xạ tài khoản |
| `POST` | `/api/accounting/account-mappings` | `eCommerce.Accounting.Mapping.Manage` | tạo bản nháp ánh xạ |
| `POST` | `/api/accounting/account-mappings/{id}/approve` | ⭐ `eCommerce.Accounting.Mapping.Approve` | duyệt ánh xạ — **bắt buộc** `LegalBasisNote`, thiếu ⇒ `0012` |

> 🔒 **Bảng này là bề mặt ra ngoài DUY NHẤT của `ACC-001`.** `IReportFactReader` **không** có endpoint và **không** có permission riêng — in-process theo `D-183`; cửa quyền duy nhất là các endpoint xuất ở trên.
> **Tải file (`D-192`):** audit mỗi lần tải qua audit log ABP + đúng một dòng `[ACC-DOWNLOAD]` (không PII); **không** mã hoá/ZIP, **không** bọc lại byte (phá `FileHash`); OPS: HTTPS + **cấm** thư mục tĩnh.

### 6.3 Mã lỗi nghiệp vụ

| Mã | HTTP | Khi nào | Thông điệp |
|---|---|---|---|
| `eCommerce:Accounting:0001` | `400` | Tham số kỳ không hợp lệ (`PeriodTo < PeriodFrom`), thiếu hồ sơ | `Kỳ xuất không hợp lệ: từ {from} đến {to}.` |
| `eCommerce:Accounting:0002` | `409` | Kỳ **chưa chốt** | `Kỳ {from}–{to} chưa được chốt; hãy chốt kỳ ở Reporting trước khi xuất liệu.` |
| `eCommerce:Accounting:0003` | `400` | **Thiếu** ánh xạ `Status = Approved` hiệu lực (hoặc chỉ có `Draft`/hết hiệu lực) | `Chưa có ánh xạ tài khoản cho {sourceKind} trong khoảng {from}–{to}.` — **0 file** (`D-187`) |
| `eCommerce:Accounting:0004` | `409` | Read-model trả `IsStale = true` (hoặc không đọc được `AsOfUtc`/`IsStale`) | `Số liệu tổng hợp đã cũ ({lagSeconds} giây); chưa thể xuất liệu.` — **0 artifact**, fail-closed (`D-194`) |
| `eCommerce:Accounting:0005` | `409` | Kỳ bị **đổi trạng thái** giữa chừng | `Kỳ đã thay đổi trạng thái trong khi đang xuất; yêu cầu đã bị huỷ.` |
| `eCommerce:Accounting:0006` | `500` | **Lệch tổng** khi đối chiếu BR-08 trên **sổ** (thang chép nguyên — **không** phải chênh làm tròn in, `D-586` (4)) | `Số liệu không khớp bất biến tổng; file đã bị huỷ.` — run `DaHuy` (hệ thống), **0** artifact |
| `eCommerce:Accounting:0007` | `400` | Huỷ **thiếu lý do** | `Cần nêu lý do huỷ (tối thiểu 10 ký tự).` |
| `eCommerce:Accounting:0008` | `409` | Sửa artifact **đã công bố** | `Không thể sửa file đã công bố; hãy tạo bản thay thế.` |
| `eCommerce:Accounting:0009` | `400` | Cột cấu hình **ngoài allowlist** | `Cột {column} không được phép xuất ra file.` |
| `eCommerce:Accounting:0010` | `400` | Trùng khung hiệu lực ánh xạ | `Khoảng hiệu lực ánh xạ bị chồng với bản ghi đã có.` |
| `eCommerce:Accounting:0011` | `409` | Hồ sơ yêu cầu số **chưa có nguồn** ở GĐ3 (phí sàn thực tế khi `SettlementPending`; phí sàn của kỳ chốt trước `WP-33`; tiền điểm của đơn chưa có snapshot — K6; cột `PhiVanChuyen` — fact không có phí ship, §5.5) | `Chưa có nguồn {nguon} cho kỳ {from}–{to}; không xuất số 0 thay cho "chưa biết".` |
| `eCommerce:Accounting:0012` | `400` | Duyệt ánh xạ khi `LegalBasisNote` rỗng | `Cần nêu căn cứ pháp lý (thông tư/quyết định) khi duyệt ánh xạ tài khoản.` (`D-187`) |
| `eCommerce:Accounting:0013` | `400` | Hồ sơ/`FormatKind` **chưa hỗ trợ** ở GĐ3 (`Xlsx`, `htkk-mau01`) | `Định dạng {format} chưa được hỗ trợ; hãy dùng hồ sơ CSV.` — **0 artifact** (`D-188`/`D-189`) |
| `eCommerce:Accounting:0014` | `400` | `AccExportProfiles.DateFormat` **ngoài ngữ pháp đóng** (§5.2) — lúc tạo/sửa hồ sơ **hoặc** đầu `KiemTra` của run | `Định dạng ngày {format} không hợp lệ; chỉ dùng dd, MM, yyyy với một dấu ngăn / - .` — hồ sơ **không** lưu, **0 artifact** (`D-584` (2); số kế tiếp sau `0013`, `D-581`…`D-583` không mở mã mới) |
| `eCommerce:Accounting:0015` | `409` | Tạo/sửa hồ sơ với `Code` **đã có** trong tenant (UNIQUE `(TenantId, Code)` §5.3 là hàng rào cuối; `23505` ⇒ dịch sang mã này) | `Mã hồ sơ {code} đã tồn tại.` — hồ sơ **không** lưu |

### 6.4 Đặc tả file CSV (GĐ3) — ✅ **đã chốt kỹ thuật, chưa kiểm chứng với Bravo/MISA**

> ⚠️ **Trạng thái: chưa kiểm chứng với Bravo/MISA.** Cột và kiểu số của họ *"không công bố spec .NET"* — chỉ biết **Bravo chính thức hỗ trợ Excel/CSV** (`docs/business-modules-proposal.md:94`).
> Bảng dưới là **mặc định của TA** (18 cột, **0** cột giá vốn — `D-195`), **không** phải spec Bravo/MISA (`D-188` (7)); khớp cột với phần mềm kế toán **phải** xác minh bằng **1 file thật** (DoD `implementation-plan.md:215`).

| # | Cột | Kiểu | Bắt buộc | Nguồn | Ghi chú |
|---|---|:--:|:--:|---|---|
| 1 | `STT` | int | ✖ | sinh | |
| 2 | `NgayHachToan` | ngày theo `AccExportProfiles.DateFormat` (mặc định `csv-generic` `dd/MM/yyyy`, `D-584`); in `InvariantCulture` | ✖ | `BusinessDate` của fact (**giờ VN**, ngày đích tất định do Reporting gán — `D-567`/`D-577`) | ADR-10; `ACC-001` **không** tính lại ngày |
| 3 | `SoChungTu` | string | ✖ | `AccExportRuns.Id` rút gọn | truy vết về run |
| 4 | `SoDonHang` | string | ✖ | `RptFactSalesLine.DocumentNumber` (`FactSalesLine.cs:35`) | số đơn (`DonHang`) **hoặc** số hoá đơn bán lẻ (`BanLe`, `D-18`) |
| 5 | `KenhBan` | string | ✖ | `SalesDocumentFact.ChannelCode` (`DonHang`) · chuỗi `BanLe` (POS) · `RptChannelDailyPerformance.ChannelCode` (`ChannelFee`) — bảng §5.5 (`D-583`) | `DonHang` có `ChannelCode NULL` ⇒ ô **rỗng** + cảnh báo, file vẫn sinh, **cấm** đoán; **không** vào ánh xạ tài khoản |
| 6 | `MaSKU` | string | ✖ | `RptFactSalesLine.Sku` (`:43`) | |
| 7 | `TenHangHoa` | string | ✖ | `RptFactSalesLine.ProductName` (`:45`) | |
| 8 | `SoLuong` | `numeric(18,3)` | ✖ | `RptFactSalesLine.Quantity` (`:47`, `decimal`) | **Không** `int` (`D-31`) — nguồn `OrderLine.Quantity` vẫn `int` (`Order.cs:832`), fact đã `decimal` |
| 9 | `DonGiaChuaThue` | decimal | ✖ | `RptFactSalesLine.UnitPrice` (`:49`) | |
| 10 | `ThanhTienChuaThue` | decimal | ✖ | chép `RptFactSalesLine.LineAmount + LineDiscount` (`:51,54`) | **trước** chiết khấu dòng; **không** nhân lại `SoLuong × DonGiaChuaThue` (`SoLuong` `decimal(18,3)` làm tròn khác nguồn `AnhXaNguonBanHang.cs:112-120`) ⇒ `ThanhTien − ChietKhau = LineAmount` từng dòng (`D-582` (2)) |
| 11 | `ChietKhau` | decimal | ✖ | dòng `Revenue`: `RptFactSalesLine.LineDiscount` (`:51`); dòng giảm: số tiền của chứng từ | chiết khấu **dòng** ở dòng hàng; chiết khấu + tiền điểm cấp **chứng từ** = **dòng giảm riêng** (bảng dưới, `D-582` (1)) |
| 12 | `MaThue` | string | ✖ | `AccAccountMappings.TaxRateCode` | ví dụ `VAT8` |
| 13 | `ThueSuat` | decimal | ✖ | chép `RptFactSalesLine.VatPercent` (`FactSalesLine.cs:56`, nullable) | **phần trăm**; `NULL` ⇒ ô **rỗng** (dòng `DonHang` hôm nay `NULL` — `AnhXaNguonBanHang.cs:101`, F4); **không** tra `TaxRateSchedules` (số thuế là số **chép**, không tính lại) |
| 14 | `TienThue` | decimal | ✖ | **chép** `RptFactSalesLine.VatAmount` (`FactSalesLine.cs:58`) — **không** tính `ThanhTien × ThueSuat` | BR-07: chỉ **làm tròn khi in** theo `MoneyDecimals`; sổ giữ số chép nguyên cho BR-08 (iii); dòng giảm `0` (K8) |
| 15 | `TongThanhToan` | decimal | ✖ | tính từ **các số đã in** của dòng | `(ThanhTienChuaThue − ChietKhau) + TienThue` — **net sau chiết khấu** (BR-08); tính trên số in ⇒ bất biến dòng đúng trên file |
| 16 | `TaiKhoanNo` | string | ✖ | `AccAccountMappings` | **không** hard-code |
| 17 | `TaiKhoanCo` | string | ✖ | `AccAccountMappings` | **không** hard-code |
| 18 | `DienGiai` | string | ✖ | template trong hồ sơ | |

**Quy tắc kỹ thuật file (bắt buộc):**

| # | Quy tắc | Lý do |
|---|---|---|
| 1 | **UTF-8 có BOM** (`EF BB BF`) — BOM **một lần** ở đầu stream | ⚠️ **Không BOM ⇒ Excel mở ra mất dấu tiếng Việt** — kiểm bằng `TC-16` (NFR-10); `D-188` |
| 2 | Dòng tiêu đề **đúng** thứ tự cột trong hồ sơ | `ColumnSetJson` |
| 3 | Trường chứa dấu phân cách / `"` / xuống dòng ⇒ **bọc trong `"`** và nhân đôi `"` | RFC 4180 |
| 4 | Số thập phân **không** dùng dấu phân cách nghìn | tránh Excel hiểu sai (`D-188`) |
| 5 | Kết thúc dòng `CRLF` | Excel/Win (`D-188`) |
| 6 | **Không** dòng trống cuối file | một số parser kế toán hiểu là dòng rỗng |
| 7 | **Tất định**: cùng dữ liệu + cùng hồ sơ ⇒ **byte y hệt** — số in **invariant** rồi **thay dấu** theo hồ sơ; **cấm** `ToString()` culture; số lượng giữ **3** chữ số | NFR-04; `D-188` (2) |
| 8 | **Đơn tiền tệ VND** — file **không** có cột `TienTe` (bộ 18 cột, `D-195`); đơn vị tiền do `Money` + cấu hình tenant quyết định, **không** thành cột; đa tiền tệ ⇒ `D-xx` mới | `XC-001` giả định #2/#3 (`XC-001-money-currency-lam-tron.md:618`); `D-195` |
| 9 | **Ngày in `InvariantCulture`**: `DateOnly.ToString(profile.DateFormat, CultureInfo.InvariantCulture)` — trong định dạng tuỳ biến .NET `/` là "dấu ngăn ngày **của culture**" ⇒ không invariant thì máy culture khác cho byte khác; **0** literal định dạng ngày trong `modules/AccountingHub/**/*.cs` trừ seed contributor; không áp cho `StorageKey`/tên file và DTO API | NFR-04, BR-09; `D-584` (3)(4), `D-55` |

**Biểu diễn dòng giảm cấp chứng từ (`D-582` (1) — 0 cột mới, vẫn 18 cột):** mỗi chứng từ có chiết khấu chứng từ > 0 ⇒ **một** dòng `SourceKind.Discount`; có tiền điểm > 0 ⇒ **một** dòng `SourceKind.LoyaltyDiscount` riêng; số `0` ⇒ **không** sinh dòng.

| Cột | Giá trị ở dòng giảm |
|---|---|
| `NgayHachToan` / `SoDonHang` / `KenhBan` | `BusinessDate` / `DocumentNumber` / theo §5.5 — cùng chứng từ với dòng hàng |
| `MaSKU` / `TenHangHoa` / `SoLuong` / `DonGiaChuaThue` / `MaThue` / `ThueSuat` | rỗng |
| `ThanhTienChuaThue` | `0` |
| `ChietKhau` | số tiền (dương) |
| `TienThue` | `0` — `ACC-001` **không** tính lại VAT sau chiết khấu chứng từ (chép VAT fact, BR-07); câu thuế ⇒ **K8** |
| `TongThanhToan` | `−số tiền` |
| `TaiKhoanNo` / `TaiKhoanCo` | `AccAccountMappings` của **đúng** `SourceKind` (thiếu `Approved` ⇒ `0003`) |
| `DienGiai` | template hồ sơ |

> Dấu/cách hiển thị dòng giảm khi nhập phần mềm kế toán đích thuộc hồ sơ cột (K3/K7) — **chưa xác minh**; mặc định như bảng trên.

> 🔒 **Cột thiếu nguồn:** GĐ3 **0** cột giá vốn/`CostMissing` (`D-195`); phí sàn **thực tế** **luôn** rỗng; thiếu số liệu ⇒ ô **rỗng** + cảnh báo, **cấm** ghi `0` thay "chưa biết" (`D-177`/`D-179`/`D-191`).
> Đơn giá/giá vốn đi qua `Money` khi cộng (không cộng `decimal` trần khác loại tiền — `Money.cs:23-45`).

> 📌 **Ghi rõ chênh lệch (theo thói quen tốt của SRS gốc):** với VND, **tổng các dòng đã làm tròn** có thể **khác**
> `Round(tổng chưa làm tròn)` **1–2 đồng**. File **phải** ghi tổng = **tổng các dòng** (BR-07) — đúng `XC-001` BR-005
> và cảnh báo ở `XC-001-money-currency-lam-tron.md:330-332`. Nếu kế toán đối chiếu bằng cách làm tròn **tổng**,
> họ sẽ thấy lệch và tưởng là lỗi. Ví dụ: hai dòng POS 12.345 đ VAT 8 % ⇒ fact `VatAmount = 987,60` mỗi dòng
> (`TinhTienHoaDon.cs:105` làm tròn 2 chữ số) ⇒ file in `988 + 988 = 1.976` (`TotalTax` của run), sổ `1.975,20` = Σ `VatAmount`
> ⇒ BR-08 (iii) lệch **0** vì so **sổ**, không so `1.976` (ADR-09). Chênh `1.976 − 1.975,20` là hệ quả biết trước của làm tròn
> từng dòng: **không** `0006`, **không** cảnh báo, **không** cột/trường chẩn đoán (`D-586` (4)).

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Sự kiện phát ra (ETO)

| ETO | Phát khi | Ai tiêu thụ | Payload | Ghi chú |
|---|---|---|---|---|
| `AccountingExportPublishedEto` | `DaTao → DaCongBo` | `NOT-*` (gửi thông báo cho kế toán trưởng) — `REP-*` **không** tiêu thụ (Reporting không phụ thuộc ngược Accounting, `D-183` (4)(ii)) | **chỉ tham chiếu**: `TenantId`, `RunId`, `Scope`, `PeriodFrom`, `PeriodTo`, `FileHash`, `RowCount`, `CorrelationId` | 🔒 **Cấm** nhét số liệu/dòng vào ETO — kế thừa `REP-003`: *"Payload **chỉ mang tham chiếu** … **cấm** nhét số liệu vào ETO (> 100 KB ⇒ `eCommerce:Messaging:0007`)"* (`rep-003:523`) |
| `AccountingExportFailedEto` | `DangTao → ThatBai` | `NOT-*` | `RunId`, `ErrorCode`, `CorrelationId` | phát (outbox) **trong** UoW `requiresNew` ghi `ThatBai` (§3) — phát ở UoW chính thì rollback cùng lệnh ném ⇒ mất sự kiện |

📌 **Cơ chế: Outbox của ABP + relay** — chi tiết ở `XC-002`. Không ghi trực tiếp vào bus.

### 7.2 Sự kiện / dữ liệu nhận vào (dùng để **đánh dấu** kỳ cần xuất lại)

| Nguồn | Loại | Dùng để | Chống trùng |
|---|---|---|---|
| ~~`ReportingRunPublishedEto`~~ | — | **Bỏ (20/12/2026):** `REP-003` v0.8 §7.2 "không áp dụng ở v1" — vòng đời publish đã bỏ (`D-575` (4)). Kỳ "sẵn sàng" = kỳ `DaChot` đọc qua `GetPeriodAsync` (`D-581`), **không** qua ETO | — |
| `OrderStatusChangedEto` | nội bộ (`SAL-003`) | ⚠️ **ghi nhận** biến động để **cảnh báo kỳ cũ bị ảnh hưởng**; **cấm** ghi vào run đã công bố | theo `(AggregateId, Axis)` + `AggregateVersion` (`sal-003-state-machine-4-truc.md:618`) |
| `ShipmentDeliveredEto` | nội bộ (`SHP-002`) | **chỉ** đánh dấu kỳ; điều kiện ghi nhận doanh thu (`ConfirmedAtUtc`) do read-model `REP-001`/`REP-002` giữ, ETO **không** phải nguồn số (`D-538` (3)) | `ShipmentId` + `ConfirmedAtUtc` — ETO v1 **không** có `AggregateVersion` (`D-538`) |
| `ShipmentReturnedEto` | nội bộ (`SHP-002`) | giảm trừ doanh thu | `shp-002:634` |
| `EInvoiceSentToTaxAuthorityEto` | nội bộ (`EINV-002`) | báo cáo **tình hình sử dụng hoá đơn** theo kỳ | theo `SubmissionId` (`einv-002:471`) |
| Webhook bên ngoài | — | **Không áp dụng** — `ACC-001` **không** nhận webhook trực tiếp | — |

> ⚠️ **`ACC-001` KHÔNG tự tiêu thụ ETO để ghi số.** Nguồn số liệu **duy nhất** là **read-model** (`BR-01`).
> Các ETO trên chỉ dùng để **đánh dấu/cảnh báo**. Ghi số trực tiếp từ ETO sẽ **phá** ADR-01 và tạo **nguồn sự thật thứ hai**.
> **Đường bắt kịp (`D-538` (3)):** mất ETO ⇒ chỉ mất **cảnh báo**; số vẫn đúng vì đối chiếu/rebuild `REP-001` đọc lại `Delivered` + `ConfirmedAtUtc` từ nguồn, không chỉ từ ETO.

### 7.3 Gọi API ra ngoài

**Không áp dụng ở GĐ3 — lý do:** kế hoạch đã chốt *"Excel/CSV **trước**, API **sau**"* (`implementation-plan.md:215`); `MISA/Bravo/Fast` **không công bố spec .NET** (`business-modules-proposal.md:94`).
`ACC-001` bàn giao qua **file**; **không** có đường tự động gửi ra ngoài — người có quyền tải rồi tự gửi, đường ra duy nhất là `DownloadArtifactAsync` (`D-192`). Việc tích hợp API là **giai đoạn sau**, khi có spec chính thức.

### 7.4 Idempotency ở **mọi biên vào** (ADR-14)

| Biên vào | Idempotency key | Hàng rào DB | Ghi chú |
|---|---|---|---|
| API yêu cầu xuất | `acc:export:{tenantId}:{scope}:{profileId}:{from}:{to}` | **UNIQUE một phần** `(TenantId, IdempotencyKey) WHERE Status NOT IN (TuChoi, ThatBai, DaHuy)` (§5.3) | Có run **sống** ⇒ **trả run đó** (BR-05, A2); run gốc đã bị thay thế ⇒ trả run gốc kèm `SupersededByRunId`; run trước kết thúc không thành công ⇒ run **mới**; thua đua `INSERT` ⇒ `23505` đúng tên index ⇒ đọc lại ở UoW `requiresNew` ⇒ trả run thắng, tên khác ⇒ ném tiếp (`D-587` (2)(4)(5)) |
| Thay thế (supersede) | `acc:supersede:{tenantId}:{supersedesRunId}` | cùng UNIQUE một phần | **một** run thay thế sống cho mỗi run gốc; gọi lại ⇒ trả run thay thế, **không** ghi đè `SupersedeReason`; run thay thế hỏng ⇒ gọi lại tạo run mới; sửa tiếp sau `DaCongBo` ⇒ supersede chính run thay thế (`D-587` (3)) |
| Công bố | `acc:publish:{tenantId}:{runId}` | `UPDATE … WHERE Status = DaTao` | `UPDATE … WHERE` là hàng rào **nguyên tử** |
| Huỷ | `acc:cancel:{tenantId}:{runId}` | `UPDATE … WHERE Status IN (DangTao, DaTao)` | phủ huỷ tay run `DangTao` (§3, `TC-34`) — khớp 0 dòng ⇒ ném lỗi, không im lặng |
| Tiêu thụ ETO (đánh dấu) | `{EventType}:{AggregateId}:{AggregateVersion}` | **UNIQUE** khoá nghiệp vụ | kế thừa `XC-002` BR-007 · `rep-003:551` |
| Sinh file (job/worker) | `acc:generate:{runId}` | Trạng thái `DangTao` + khoá phân tán | Redis chết ⇒ trạng thái + unique index **vẫn** chặn |
| Tải file | — | — | thao tác **chỉ đọc**; nhưng **mỗi** lần tải ghi audit + một dòng `[ACC-DOWNLOAD]` (`D-192`) |

> 🔒 **Lock KHÔNG thay thế idempotency** — hai cơ chế giải hai bài toán khác nhau (`XC-003` §7.3, `XC-003-khoa-phan-tan-quy-uoc.md:328-337`).
> Redis chết ⇒ `AbortOnConnectFail = false` ⇒ app **vẫn chạy** nhưng lock **vô hiệu** — nên **hàng rào cuối** phải là **unique index** (`eCommerceHttpApiHostModule.cs:274-282`, `AbortOnConnectFail = false` ở :278).

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến

| # | Bất biến | Cơ chế bảo vệ |
|---|---|---|
| 1 | **Sổ** của run (số chép nguyên, chưa làm tròn in) **khớp** read-model, **lệch 0** — đối chiếu **tách theo `SourceKind`** ở **cùng thang** (BR-08 (i)–(iii), `D-582` (3) theo `D-586` (2), ADR-09): `Σ(Revenue + Discount) = RevenueNet` = Σ `Revenue` của `GetDailySalesAsync` (`D-585`), so theo ô `(BusinessDate, Nguon)`, ô thiếu một phía = 0, `Σ LoyaltyDiscount` = Σ tiền điểm fact chứng từ, `Σ TienThue` sổ = Σ `VatAmount`; số **in** (`TotalNet`/`TotalTax`/`TotalGross`) = Σ dòng đã in (BR-07, `D-188` (2)), **không** dùng để đối chiếu, chênh in − sổ **không** `0006` (`D-586` (3)(4)) | Đối chiếu trong lúc sinh, **trước** ghi file (lệch ⇒ `0006`, run `DaHuy` hệ thống, **0** artifact); `PublishAsync` **không** tính lại mà so bộ ba kỳ (`D-581` (3)) — bộ ba khớp ⇒ read-model của kỳ chốt không đổi (ADR-05) ⇒ kết quả đối chiếu không đổi; `ReconcileRunAsync` để kế toán chạy lại bất kỳ lúc nào |
| 2 | `Σ tiền thuế theo từng mức == tổng cộng tiền thuế` | Bất biến **trước khi ghi** file; kế thừa `XC-001` BR-010 (`XC-001-money-currency-lam-tron.md:64`) |
| 3 | `TongThanhToan == (ThanhTienChuaThue − ChietKhau) + TienThue` (**net** sau chiết khấu) — đúng cả dòng giảm (`0 − số tiền + 0`) | Kế thừa `XC-001` BR-011 |
| 4 | Một `IdempotencyKey` ⇒ **tối đa 1** run **sống** ⇒ artifact mới chỉ sinh cho run đó; run `TuChoi`/`ThatBai`/`DaHuy` không giữ khoá (artifact của run `DaTao` bị huỷ tay vẫn giữ, append-only — BR-04) | **UNIQUE một phần** dạng loại trừ (§5.3, `D-587` (1)) — DB là hàng rào cuối; `TC-12` (ii)–(x) |
| 5 | Artifact `DaCongBo` **không** sửa/xoá được | Guard state machine ném `0008`; **cấm** API ghi đè |
| 6 | **Không** xuất kỳ chưa chốt | Guard ném `0002`; kết hợp `RepPeriodClose` |
| 7 | **0** literal số hiệu tài khoản trong code nghiệp vụ | Test quét mã nguồn (`NFR-06`) — khuôn `XC-006` NFR-008 (`XC-006-phan-loai-thue-gtgt.md:565`) |
| 8 | **0** `double`/`float` trong biểu thức tiền | Test reflection/quét (`XC-001` BR-008) |
| 9 | Mọi yêu cầu qua `YeuCau → KiemTra` **có** `CorrelationId` + **đúng một** dòng `AccExportRuns` mới (`TuChoi` hoặc `DangTao`); chặn trước cạnh đó (`403`/`0001`/`Lock:0001`/A2) **0** dòng (NFR-09, `D-588` (2)) | Middleware `XC-005` + UoW cùng transaction; `TuChoi`/`ThatBai`/`DaHuy` ở UoW `requiresNew` trước khi ném (§3), `TuChoi` ghi khi còn giữ khoá, lỗi ghi không nuốt (`D-588` (1)(3)); `TC-15` |
| 10 | `AccAccountMappings` **append-only** | Chỉ tạo mới + `Superseded`; test chặn `DELETE` (khuôn `XC-006` §8.1 bất biến 7) |
| 11 | File **không** chứa cột ngoài allowlist | Validate `ColumnSetJson` ⇒ `0009` |
| 12 | Tenant A **không** thấy dòng/file nào của tenant B | Filter `IMultiTenant` + test 2 tenant (`NFR-08`) |
| 13 | Số liệu **thiếu nguồn** ghi `NULL`/rỗng + cờ, **không** ghi `0`; GĐ3 **0** dòng giá vốn (`D-195`) | Guard đọc read-model: `SettlementPending`/buyer thiếu ⇒ ô rỗng (`D-179`/`D-191`); test `TC-24` |
| 14 | Artifact `DaCongBo` **không** bị job chạm; hạn lưu Setting `Accounting.ArtifactRetentionMonths` mặc định **`0` = TẮT** | `AccArtifactRetentionJob` **chỉ** xoá `.tmp`/mồ côi > `TempTtlHours` (24) (`D-190`/`D-196`); test `TC-32` |
| 15 | `StorageKey` **không** thoát khỏi `RootPath` | làm sạch `/`, `\`, `..`, tuyệt đối, ký tự điều khiển; resolve ra ngoài root ⇒ **từ chối** (`D-190`); test `TC-29` |

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 kế toán cùng bấm xuất 1 kỳ | **Khoá phân tán** `accounting:export:{tenantId}:{scope}:{from}:{to}` (ADR-12) + **UNIQUE một phần** `IdempotencyKey` (§5.3) là chốt cuối; tiền kiểm run sống chạy lại **trong** khoá; thua đua ⇒ `23505` có `ConstraintName` = hằng tên index ⇒ đọc lại run sống ở UoW **`requiresNew: true`** mới (transaction cũ đã hỏng, đọc trong nó ⇒ `25P02`) ⇒ trả run thắng như A2 (đang `DangTao` ⇒ `409` + `RunId`); `23505` tên khác ⇒ **ném tiếp**, không nuốt (`D-587` (5); khuôn `AddressNormalizationAppService.cs:316-321` → `:329`, `:380-395`) |
| 2 | Xuất nặng (50.000 dòng) chạy 2 instance | Khoá phân tán **bao ngoài** UoW (`XC-003` §12); ghi theo **cửa sổ** để không giữ transaction dài |
| 3 | Công bố **đồng thời** 2 lần | `UPDATE … WHERE Status = DaTao` — nguyên tử; lần 2 **0 dòng** ⇒ ném `0008` |
| 4 | Sửa ánh xạ **đúng lúc** đang xuất | Ánh xạ đọc **1 lần** ở `KiemTra` (**snapshot** đầu run, dùng lại sau `DangTao`, `D-589` (2)) ⇒ file không "nửa cũ nửa mới" (kế thừa `XC-001` §8.2 và `XC-006` §8.2) |
| 5 | Kỳ bị **mở lại** (hoặc mở lại rồi chốt lại) giữa chừng | `KiemTra` chụp `(PeriodId, ClosedAtUtc, SnapshotHash)` vào `AccExportRun`; đọc lại `GetPeriodAsync` **ngay trước** `DangTao → DaTao` và trong `PublishAsync` trước `DaTao → DaCongBo` (cùng giao dịch với `UPDATE … WHERE Status = …`); `null` hoặc khác một trường ⇒ huỷ run `DaHuy` + `0005` (`D-581` (3)). Đọc lại **trước** `UPDATE` dòng run; khác ⇒ UoW chính không ghi, `DaHuy` ghi ở UoW `requiresNew` đã `Complete` **rồi** mới ném (§3 "Ghi trạng thái lỗi rồi mới ném") — ghi cùng UoW với lệnh ném thì rollback mất `DaHuy`. `MoLai` **giữ** `ClosedAtUtc`/`SnapshotHash` (`RepPeriodClose.cs:118-140`) ⇒ phải dựa vào `null`, không chỉ so băm. `ACC-001` **không** giành khoá kỳ của Reporting (`D-572` (3)); khoảng hở còn lại truy vết được vì run mang bộ ba `Period*` (BR-03, `D-581` (3)), artifact truy về run qua `RunId` |
| 6 | Redis chết | Fail-open (app chạy) + **DB là hàng rào cuối** (unique index + `UPDATE … WHERE`) — `XC-003` D2 |
| 7 | 2 luồng cùng ghi artifact cho 1 run | Cấm bởi trạng thái `DangTao` + khoá; unique `(TenantId, RunId, FileName)` |

**Chiến lược transaction:** phạm vi khoá **bao ngoài** Unit of Work (`await using` ở tầng app service)
⇒ khoá được nhả **sau** khi transaction kết thúc (`XC-003-khoa-phan-tan-quy-uoc.md:412-413`).
Sinh file theo **cửa sổ**, mỗi cửa sổ **commit** rồi sang cửa sổ sau (kế thừa `REP-001` D12, `rep-001:80`).

### 8.3 Bảng ánh xạ module → đoạn khoá

| Module / project | Đoạn `<module>` trong khoá |
|---|---|
| `modules/AccountingHub/*` | `accounting` |

> 📌 **Việc cần làm để giữ nhất quán:** bổ sung dòng này vào **bảng ánh xạ module → đoạn khoá** của `XC-003` §5
> (hiện bảng đó có `channel` · `tax` · `messaging` · `inventory` · `order` · `payment` — `XC-003-khoa-phan-tan-quy-uoc.md:218-225`).
> `REP-001` cũng đã ghi nhận việc tương tự cho `reporting` (`rep-001:819`) ⇒ **gộp một lần sửa** cho cả `reporting` và `accounting`.

---

## 9. Phân quyền

| Permission | Nhóm | Method được gán | Vai trò mặc định | Ghi chú |
|---|---|---|---|---|
| `eCommerce.Accounting.Export.View` | Accounting | `GetProfilesAsync`, `GetRunsAsync`, `GetRunAsync` | Kế toán · Kế toán trưởng | chỉ đọc |
| ⭐ `eCommerce.Accounting.Profile.Manage` | Accounting | `CreateProfileAsync`, `UpdateProfileAsync` | **Kế toán trưởng** | hồ sơ quyết định cột/định dạng của **mọi** file sau đó (A4, `D-188` (3), `D-584` (1)); bật cột người mua cần **thêm** `Export.BuyerPii` |
| `eCommerce.Accounting.Export.Request` | Accounting | `CreateRunAsync`, `CancelAsync` | Kế toán | sinh yêu cầu xuất |
| ⭐ `eCommerce.Accounting.Export.Publish` | Accounting | `PublishAsync`, `SupersedeRunAsync` | **Kế toán trưởng** | 🔒 **bất biến hoá** số liệu ⇒ quyền **hẹp nhất** (khuôn `rep-001:832`) |
| `eCommerce.Accounting.Export.Download` | Accounting | `DownloadArtifactAsync` | Kế toán · Kế toán trưởng | ⚠️ lọc `TenantId` trước khi mở file + audit `[ACC-DOWNLOAD]` (`D-190`/`D-192`) |
| ⭐ `eCommerce.Accounting.Export.BuyerPii` | Accounting | bật cột `TenNguoiMua`/`MstNguoiMua` (chỉ `Scope.HoaDon`) | **admin tenant** (cấp thêm là hành động có chủ) | mặc định **TẮT**; thiếu quyền ⇒ `403`; audit ai bật/xuất/tải (`D-191`) |
| `eCommerce.Accounting.Export.Reconcile` | Accounting | `ReconcileRunAsync` | Kế toán trưởng | |
| `eCommerce.Accounting.Mapping.View` | Accounting | `GetMappingsAsync` | Kế toán · Kế toán trưởng | |
| `eCommerce.Accounting.Mapping.Manage` | Accounting | `CreateMappingDraftAsync` | Kế toán | nhập bản nháp |
| ⭐ `eCommerce.Accounting.Mapping.Approve` | Accounting | `ApproveMappingAsync` | **Kế toán trưởng** | ảnh hưởng **toàn bộ** sổ sách — khuôn `TaxClassification.Approve` (`eCommerceConsts.cs:147`) |

> 🔒 `D-183`: **không** thêm permission nào ở Reporting cho hợp đồng đọc; cửa quyền duy nhất là **10** permission ở bảng trên (đều thuộc Accounting). Quyền đọc của Reporting (`eCommerce.Reports` + 5 quyền hẹp, `eCommerceConsts.cs:340-362`) **không** thay được `Export.View` — người chỉ xem báo cáo **không** được tải file kế toán.

**Cách khai báo (bắt buộc, theo khuôn có sẵn):**

| Việc | File | Bằng chứng hiện trạng |
|---|---|---|
| Khai hằng số permission | `src/eCommerce.Domain.Shared/eCommerceConsts.cs` — thêm `public static class Accounting` vào `Permissions` | khuôn `TaxClassification` ở `eCommerceConsts.cs:142-147`, `Reports` ở `:340-362`; ⚠️ **chưa có trong code — kế hoạch GĐ3** |
| **Đăng ký** permission | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs` — thêm khối cha/con dưới **nhóm duy nhất** `eCommerce` như khối `Reports` `:211-219` | 🚨 **BẮT BUỘC**: permission **không** được định nghĩa ⇒ ABP **luôn** từ chối ⇒ `403` kể cả admin (lỗi đã ghi trong XML doc của file: `eCommercePermissionDefinitionProvider.cs:8-11`) |
| `[Authorize]` **cấp class** | `AccountingExportAppService` | ⭐ **BẮT BUỘC** — lỗi đã xảy ra thật ở `ChannelAppService` (`ChannelAppService.cs:22-28`) |

> 📌 **Ghi chú kế thừa:** `XC-004` yêu cầu **test quét mã nguồn** chứng minh mọi `*AppService` có `[Authorize]` cấp class
> (`rep-001:843`). `AccountingExportAppService` **phải** nằm trong phạm vi test đó.

---

## 10. UI Mockup & mapping dữ liệu

| Vùng UI | Thành phần | Dữ liệu | Nguồn | Quy tắc |
|---|---|---|---|---|
| **Danh sách hồ sơ xuất** | bảng + trạng thái + form tạo/sửa (`CreateProfileAsync`/`UpdateProfileAsync`, quyền `Profile.Manage` — thiếu ⇒ nút ẩn, API `403`) | mã, định dạng, dấu phân cách, định dạng ngày (`DateFormat`), số cột | `AccExportProfiles` | `IsActive = false` ⇒ **ẩn** khỏi ô chọn khi tạo run; sửa `DateFormat` ngoài ngữ pháp ⇒ `0014`, mã trùng ⇒ `0015`, **không** lưu (`D-584`); form ghi rõ "chỉ áp cho lần xuất sau" |
| **Tạo yêu cầu xuất** | chọn hồ sơ + kỳ + phạm vi | — | — | ⚠️ **chỉ cho chọn kỳ `DaChot`**; kỳ chưa chốt **hiện mờ + hướng dẫn** "vào Reporting để chốt kỳ" (A1) |
| **Cảnh báo tuổi dữ liệu** | nhãn vàng | `AsOfUtc`, `LagSeconds`, `IsStale` | `AccExportRuns` / watermark | ⭐ **BẮT BUỘC hiển thị `AsOfUtc`** — kế thừa `REP-001` D7 (`rep-001:75`); `IsStale` ⇒ **chặn** nút xuất |
| **Chi tiết lần xuất** | bảng tổng | `RowCount`, `TotalNet`, `TotalTax`, `TotalGross`, `FileHash` | `AccExportRuns` | hiện `FileHash` **rút gọn** + nút copy **đầy đủ** để đối chiếu với kiểm toán |
| **Đối chiếu tổng** | nút + kết quả | số lệch | `ReconcileRunAsync` | `lệch != 0` ⇒ **cảnh báo chặn** + **không** cho công bố (khuôn `XC-006` §10, `XC-006-phan-loai-thue-gtgt.md:513-514`) |
| **Tải file** | nút | `FileName`, `SizeBytes`, `Sha256` | `AccExportArtifacts` | tải lại **luôn** cho ra **cùng** file (BR-05); mỗi lần tải ghi audit `[ACC-DOWNLOAD]` (`D-192`) |
| **Bật cột người mua** | công tắc trong hồ sơ `HoaDon` | `ContainsBuyerPii` | `AccExportProfiles` | **mặc định TẮT**; cần `Export.BuyerPii`, thiếu ⇒ `403`; bật ⇒ audit (`D-191`) |
| **Công bố** | nút + hộp thoại xác nhận | — | — | hiện rõ **ảnh hưởng**: "sẽ bất biến hoá N dòng, kỳ X–Y; **không sửa được** sau khi công bố" |
| **Ánh xạ tài khoản** | bảng + lọc theo `SourceKind` | Nợ/Có/mã thuế/hiệu lực/trạng thái | `AccAccountMappings` | dòng `Approved` **chỉ đọc** (nút Sửa bị ẩn) — khuôn `XC-006` §10 (`XC-006-phan-loai-thue-gtgt.md:506`) |
| **Cảnh báo cột bị cấm** | nhãn đỏ | tên cột | allowlist §5.4 | chọn cột ngoài allowlist ⇒ **không** cho lưu hồ sơ (`0009`) |

**Trạng thái rỗng:** khi **chưa có kỳ nào đã chốt** ⇒ hiện **hướng dẫn thiết lập**
(*"Chưa có kỳ kế toán nào được chốt. Vào Reporting → Chốt kỳ để bắt đầu."*), **không** hiện bảng trống vô nghĩa.

> 📌 **Ghi rõ:** UI **không** được phép hứa "file nộp thẳng HTKK/eTax" ở GĐ3 — đó là GĐ3.1 và **đang bị chặn** (`D-189`); hồ sơ `htkk-mau01`/`xlsx-generic` khi chọn ⇒ báo "định dạng chưa hỗ trợ" (`0013`).
> Nếu hiện nhầm, kế toán sẽ tin và **phát hiện sai vào lúc nộp tờ khai**.

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| **Migration mới** | **Có** — tạo `AccExportProfiles`, `AccAccountMappings`, `AccExportRuns` (kèm `PeriodId`/`PeriodClosedAtUtc`/`PeriodSnapshotHash`, `WarningsJson` nullable — bảng chưa có ⇒ cùng migration), `AccExportArtifacts` (kèm cột `ContainsBuyerPii` nullable) + index + CHECK (+ `EXCLUDE` cho ánh xạ nếu PostgreSQL hỗ trợ); UNIQUE **một phần** `UX_AccExportRuns_Tenant_IdempotencyKey_Live` (§5.3) khai `HasFilter` rồi migration thay bằng SQL thô `NULLS NOT DISTINCT … WHERE "Status" NOT IN («số của» TuChoi, ThatBai, DaHuy)` — khuôn `AddressDbContextModelCreatingExtensions.cs:347-351`; index nằm **trong chính** migration tạo bảng của `WP-34` (bảng `AccExportRuns` chưa có trong code — `D-587` (1)), **0** migration thêm, **0** cột cho `SupersededByRunId` (tính khi đọc, `D-587` (4)); thêm trạng thái kết thúc không thành công về sau ⇒ migration mới tạo lại index |
| **`DbSet` trên DbContext hợp nhất** | ⭐ **BẮT BUỘC** — thêm 4 `DbSet` vào `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs` (khối "AccountingHub") + gọi `builder.ConfigureAccounting()`. **Thiếu ⇒ runtime ném** *"The requested service 'IRepository<AccExportRun, Guid>' has not been registered"* — lỗi này **đã gặp thật** với `ChannelShop` (`eCommerceDbContext.cs:335-337`, đo 21/12/2026) |
| **Package mới** | ⬜ **GĐ3.1** (XLSX) — thêm **1 dòng** `PackageVersion` vào `Directory.Packages.props`. GĐ3 (**CSV**) **không** cần gói nào (`Directory.Packages.props:21-99`) |
| **Module mới** | `modules/AccountingHub/` với 4 project theo khuôn **bắt buộc** của `structure-and-techstack.md:87-90`: `eCommerce.AccountingHub.Domain` · `.Application` · `.Application.Contracts` · `.EntityFrameworkCore` — ⚠️ dùng **đúng tiền tố** `eCommerce.AccountingHub.*` (bài học F5 của `rep-001:1142`: đã có **thư mục mồ côi** do đổi tiền tố) |
| **Seed bắt buộc** | **Đúng 1** hồ sơ `csv-generic`: `;` · thập phân `,` · `utf-8-bom` · `CRLF` · không dấu nghìn · `MoneyDecimals = 0` (`D-188`) · `DateFormat = dd/MM/yyyy` (`D-584`; cột `NOT NULL` nằm **trong** migration tạo bảng của `WP-34`, không default DB) |
| **KHÔNG seed** | 🚫 **Ánh xạ tài khoản** — **0** dòng (ADR-07, `D-187`); số hiệu là chuỗi tự do `varchar(32)`. 🚫 **Hồ sơ mang tên Bravo/MISA** — là dữ liệu kế toán tạo khi có file thật (`D-188`). ⚠️ Hệ quả: **ngay sau migrate, nút xuất sẽ ném `0003`** (0 file) cho tới khi kế toán nhập và duyệt ánh xạ ⇒ UI **phải** hướng dẫn thay vì báo lỗi khô khan (A1) |
| **Permission seed** | 10 permission (§9) — qua `eCommercePermissionDefinitionProvider` |
| **Ảnh hưởng dữ liệu cũ** | **Không** — module mới, chưa có dữ liệu |
| **Rollback** | `Down()` xoá 4 bảng. ⚠️ **Mất lịch sử lần xuất + băm** ⇒ **trước khi rollback** phải **tải và lưu** các artifact đã công bố (kế thừa cảnh báo `rep-003:674`) |
| **Dữ liệu file** | ⚠️ `StorageKind = Disk(0)` qua `IAccArtifactStore`; `RootPath` = Setting `Accounting.ArtifactStorage.RootPath` (mặc định `App_Data/acc-artifacts`, ngoài thư mục web tĩnh). Rollback **không** xoá file ⇒ tải/lưu artifact đã công bố trước; **OPS** đưa `RootPath` vào backup (`D-190`) |
| **Dọn & hạn lưu** | Job `AccArtifactRetentionJob` hằng ngày **chỉ** xoá `.tmp`/file mồ côi > `TempTtlHours` (24) **không** có dòng `AccExportArtifacts`; artifact `DaCongBo` **không xoá** (hạn lưu = Setting `Accounting.ArtifactRetentionMonths` mặc định **`0` = TẮT**) (`D-190`/`D-196`) |
| **Chủ sở hữu artifact** | `ACC-001` sinh CSV/XLSX theo `AccExportProfiles`, áp `AccAccountMappings`, ghi `AccExportRuns`/`AccExportArtifacts` **append-only** + `SHA-256`; **Reporting không** sinh artifact kế toán, **không** giữ hash (`D-183`) |

---

## 12. Xử lý lỗi & trường hợp biên

| Tình huống | Nguyên nhân | Hành vi | Phản hồi |
|---|---|---|---|
| Kỳ **chưa chốt** | kế toán xuất sớm | **Ném** `0002` + hướng dẫn chốt kỳ | `409` |
| Thiếu **ánh xạ `Approved`** | chưa cấu hình / hết hiệu lực / chỉ có `Draft` | **Ném** `0003` + chỉ rõ `SourceKind` và khoảng ngày; **0 file** (`D-187`) | `400` |
| Read-model **cũ** (`IsStale = true`) | job tổng hợp tụt lại (Setting `Reporting:StaleSeconds`, mặc định 900 s) | **Ném** `0004` + `lagSeconds`; Setting trống/sai/≤ 0 ⇒ 900; **0 artifact** (`D-194`) | `409` |
| **Lệch tổng** khi đối chiếu BR-08 trên sổ | sổ thiếu/thừa dòng, chép sai, read-model không nhất quán (**không** phải chênh làm tròn in — ADR-09) | Đối chiếu chạy **trước** ghi file ⇒ **0** artifact; run `DaHuy` (hệ thống, `ErrorCode = 0006`) ở UoW `requiresNew` rồi **ném** `0006` + log `Error` + metric. 🚨 **Không** công bố file sai | `500` |
| Đĩa đầy / lỗi ghi file | hạ tầng | Run `ThatBai` ở UoW `requiresNew` rồi mới ném; **xoá** file `.tmp`; metric `accounting_export_failed_total`; log `Error`; **không** tự xoá chứng từ (`D-190`) | — |
| Kỳ **mở lại** (hoặc mở lại rồi chốt lại) giữa chừng | kế toán trưởng mở kỳ | Bộ ba `Period*` khác ⇒ run `DaHuy` (hệ thống) ở UoW `requiresNew` rồi ném `0005`; **không** công bố | `409` |
| Hồ sơ có cột `PhiVanChuyen` | fact không có phí ship thu (§5.5, `D-574`) | **Ném** `0011`; **cấm** ghi `0` | `409` |
| Tạo/sửa hồ sơ mã **trùng** | nhập sai | **Ném** `0015`; DB chặn bằng UNIQUE `(TenantId, Code)` | `409` |
| Yêu cầu xuất **trùng** | bấm 2 lần / retry | Có run **sống** cùng khoá ⇒ trả run đó (idempotent) — **không** tạo file thứ hai; run đó `DangTao` ⇒ `409` + `RunId` (E5); thua đua `INSERT` ⇒ `23505` đúng tên index ⇒ đọc lại ở UoW `requiresNew` ⇒ như trên, `23505` tên khác ⇒ ném tiếp (`D-587` (5)) | `200` / `409` |
| Xuất lại sau run **`TuChoi`/`ThatBai`/`DaHuy`** | sửa nguyên nhân rồi bấm lại | Run cũ rời UNIQUE một phần (§5.3) ⇒ tạo run **mới** theo luồng thường; run cũ giữ làm vết; **không** `23505`/`500` (`TC-12`, `D-587` (2)) | như luồng thường |
| Xuất lại cùng tham số sau khi run gốc `DaCongBo` **đã bị thay thế** | kế toán bấm lại kỳ cũ | Trả run gốc (khoá gốc giữ vĩnh viễn) **kèm** `SupersededByRunId`; UI hiện "đã bị thay thế bởi …" — **không** trả im lặng số đã biết sai (`D-587` (4), `TC-12` (ix)) | `200` |
| Run **kẹt `DangTao`** do sự cố hạ tầng | tiến trình chết/bị kill giữa `DangTao` và `DaTao` | **Ngoài** `D-589` (không `D-xx` nào quy định hạn chạy/tự huỷ): khôi phục = **huỷ tay** `DangTao → DaHuy` (§3, lý do ≥ 10 ký tự) ⇒ run rời index ⇒ gọi lại tạo run mới; `.tmp` mồ côi do job dọn `D-190`; **không** thêm job tự huỷ (tồn đọng, §15.1 Q20) | `409` (E5) tới khi huỷ tay |
| Sửa artifact **đã công bố** | thao tác sai | **Ném** `0008`; hướng dẫn tạo bản thay thế | `409` |
| Cột **ngoài allowlist** | cấu hình hồ sơ sai | **Ném** `0009` — **cấm** lưu hồ sơ | `400` |
| Hồ sơ **yêu cầu phí sàn thực tế** | GĐ3 chưa có settlement (`SettlementPending`) | **Ném** `0011`; **cấm** xuất `0` thay "chưa biết" (`D-179`) | `409` |
| Chứng từ có `LoyaltyDiscountAmount IS NULL` trong kỳ xuất `DoanhThu` | đơn `DonHang` có lần tiêu điểm chưa có snapshot tiền (`D-492` (1)(c)), hoặc Reporting chưa có đường biết đơn có tiêu điểm (nợ `arch` DoR `WP-34`) | Phát hiện ở `KiemTra` (đọc `GetSalesDocumentsAsync` **trước** commit `DangTao` và **không** đọc lại sau đó, §4.1, `D-589` (1)(2)) ⇒ dòng `TuChoi` + `ErrorCode = 0011` (UoW `requiresNew`, `D-588`) rồi **ném** `0011`; **0** run `DangTao`, **0** file; **cấm** ghi dòng `0` (`D-582` (4)); có nguồn rồi gọi lại cùng tham số ⇒ run **mới** (không `409`) | `409` |
| `DateFormat` của hồ sơ ngoài ngữ pháp | sửa dữ liệu sai / chèn thẳng DB | **Ném** `0014` ở tạo/sửa hồ sơ **và** đầu `KiemTra`; **0** artifact (`D-584` (2)) | `400` |
| Duyệt ánh xạ **thiếu căn cứ** | `LegalBasisNote` rỗng | **Ném** `0012`; không chuyển `Approved` (`D-187`) | `400` |
| Hồ sơ/định dạng **chưa hỗ trợ** | `Xlsx` hoặc `htkk-mau01` ở GĐ3 | **Ném** `0013`; **0 artifact**, **0** run `DaCongBo` (`D-188`/`D-189`) | `400` |
| `StorageKey`/`FileName` **không an toàn** | chứa `/`, `\`, `..`, tuyệt đối, ký tự điều khiển | **Từ chối** trước khi mở file; run `ThatBai`; không thoát `RootPath` (`D-190`) | — |
| **Thiếu giá vốn** của một dòng | **chỉ khi** mở lại `D-195` | Ghi ô giá vốn **rỗng** + cờ; **cấm** ghi `0` (`D-177`); run có **cảnh báo**, vẫn công bố được nếu kế toán chấp nhận | `200` |
| Chồng **khung hiệu lực** ánh xạ | nhập sai | **Ném** `0010`; DB cũng chặn (`EXCLUDE`) | `400` |
| Khoá bận (instance khác đang xuất) | tranh chấp | **Ném** `eCommerce:Lock:0001` (kế thừa `XC-003`) | `409` |
| Redis chết | sự cố hạ tầng | **Fail-open** (app chạy) + log `Error` + metric; **unique index** vẫn chặn trùng | bình thường |
| Đơn gần nửa đêm (23:30 giờ VN) | chênh múi giờ | Phải vào **đúng ngày VN**; sai ⇒ **rơi sai kỳ thuế** (ADR-10) | — |
| Doanh thu từ webhook **chưa xác nhận** | webhook giả mạo | **Không** đưa vào file (ADR-13); log `Warning` + metric | — |
| Kế toán muốn **file HTKK** | chưa có mẫu | UI **không** hứa; chọn `htkk-mau01` ⇒ `0013` (`D-189`) | `400` |
| Tải file **sau khi rollback** | bảng đã xoá | `404` + hướng dẫn dùng bản lưu ngoài | `404` |

**Chiến lược transaction:** mọi thao tác ghi ⇒ **Unit of Work** của ABP; ghi run + artifact **trong cùng** transaction với việc đổi trạng thái; file vật lý ghi **trước** khi commit và **xoá** nếu commit thất bại (compensating action — **chưa kiểm chứng**, xem TC-19).
**Ngoại lệ có chủ:** chuyển sang `TuChoi` (`INSERT`) và `DaHuy`/`ThatBai` (`UPDATE`) do lỗi ghi ở UoW `requiresNew` đã `Complete` **trước** khi ném (§3 "Ghi trạng thái lỗi rồi mới ném"; tiền lệ `AddressNormalizationAppService.cs:329,372`). Mọi `0002`/`0003`/`0004`/`0011`/`0013`/`0014` của **run** sinh ở `KiemTra` (trước commit `DangTao`, `D-589` (1)) ⇒ một dòng `TuChoi`, ghi khi còn giữ khoá phân tán, lỗi ghi dòng **không** nuốt (`D-588` (1)(3)); sau commit `DangTao` chỉ còn `0005`/`0006`/I/O (`D-589` (3)); cùng mã khi **tạo/sửa hồ sơ** (`0009`/`0013`/`0014`/`0015`) **không** ghi dòng run (`D-588` (2)).

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| **NFR-01** | Hiệu năng xuất | **50.000** dòng < **30 s** (p95, máy dev) | integration test với `Testcontainers.PostgreSql` |
| **NFR-02** | Bộ nhớ đỉnh | < **200 MB** cho 50.000 dòng | đo trong integration test (ghi **stream**) |
| **NFR-03** | Đối chiếu tổng | sổ (thang chép nguyên) ↔ read-model lệch **0** trên mẫu **1.000** dòng, kể cả dòng có VAT/thành tiền lẻ | `TC-10` — DoD `implementation-plan.md:215` |
| **NFR-04** | Xuất lại **tất định** (số in invariant, thay dấu theo hồ sơ — **cấm** `ToString()` culture) | `FileHash` giống hệt **100 %** | `TC-11` lặp 10 lần + test culture khác nhau cho cùng output |
| **NFR-05** | Idempotent | **1.000** lần cùng `IdempotencyKey` ⇒ **đúng 1** artifact | `TC-12` lặp 1.000 vòng |
| **NFR-06** | Không hard-code tài khoản | **0** literal `TK`/`511`/`3331` trong code nghiệp vụ | `TC-06` (quét mã nguồn) |
| **NFR-07** | Mở rộng ngang | **3** instance ⇒ **0** artifact trùng, tổng **bằng** 1 instance | `TC-13` |
| **NFR-08** | Cách ly tenant | tenant A **0** dòng của tenant B | `TC-14` (2 tenant) |
| **NFR-09** | Quan sát được | **100 %** yêu cầu qua `YeuCau → KiemTra` có `CorrelationId` + **đúng một** dòng `AccExportRuns` mới (`TuChoi` hoặc `DangTao`); `403`/`0001`/`Lock:0001`/A2 **0** dòng; mọi thất bại có metric + log ≥ `Warning` (`D-588` (2)) | `TC-15` (đếm dòng ở UoW mới sau khi ném; negative control bỏ `requiresNew` ⇒ 0 dòng ⇒ đỏ) + `XC-005` |
| **NFR-10** | Tiếng Việt trong file | mở bằng Excel/LibreOffice **không** hỏng dấu | `TC-16` (kiểm byte BOM + round-trip) |
| **NFR-11** | Bất biến artifact | **0** đường sửa/xoá artifact `DaCongBo` (hạn lưu mặc định **không xoá**) | `TC-17` + `TC-32` + test chặn `DELETE`/`UPDATE` |
| **NFR-12** | Tải file | p95 < **2 s** cho file **50 MB** | benchmark |

**Metric — ⚠️ đây là phần cần thay đổi registry của `XC-005` (đọc kỹ trước khi code)**

Đo 20/12/2026: `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs` có `All` **58** tên (`:223-298`), gồm 4 metric
`reporting_*` của `REP-001` đã thêm ở `WP-26` (`:262-265`); **0** tên `accounting_`. `test/eCommerce.Tests/Observability/MetricsTests.cs`
đối chiếu **tập tên thật** với `All` (hai chiều), **không** đếm cứng số lượng. Quy tắc hậu tố tên metric `{_total, _seconds, _size, _pending, _skus}`
nằm ở cùng tệp test (số dòng đo lại lúc làm WP-34).

⇒ `ACC-001` **đề xuất 4 metric mới**, đặt tên **theo đúng** quy tắc hậu tố để **không** phải sửa test quy tắc:

| Metric đề xuất | Loại | Nhãn (hữu hạn) | Ý nghĩa / ngưỡng | Vì sao hợp lệ với test hiện có |
|---|---|---|---|---|
| `accounting_export_rows_total` | Counter | `kind` | số dòng đã xuất (thông lượng) | kết thúc `_total` ✅ |
| `accounting_export_failed_total` | Counter | `kind`, `reason` | số lần xuất thất bại | kết thúc `_total` ✅ |
| `accounting_export_duration_seconds` | Histogram | `kind` | thời gian sinh file; cảnh báo > 30 s | kết thúc `_seconds` ✅ |
| `accounting_export_pending` | Gauge | — | số run đang `DangTao`/chờ công bố | kết thúc `_pending` ✅ |

✅ **Tin tốt: KHÔNG cần thêm nhãn mới** — `kind`/`reason` **đã** nằm trong allowlist `eCommerceMetricTags.Allowed` (`eCommerceMetrics.cs:476-480`).
🔒 **Cấm** dùng nhãn cardinality cao (`sku`, `orderId`, `lockKey`, `customerId`…) — danh sách cấm `Forbidden` ở `eCommerceMetrics.cs:483-488`; cần truy vết theo SKU/đơn ⇒ **dùng log** với `CorrelationId` (`XC-005` BR-009).

**Việc bắt buộc khi thêm metric (quy tắc vàng: sửa tài liệu trước, rồi mới code):**

| # | Việc | File | Bằng chứng hiện trạng |
|---|---|---|---|
| 1 | Bổ sung 4 tên vào `eCommerceMetricNames` + `All` | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:223-298` | `All` hiện có **58** phần tử (đo 20/12/2026) |
| 2 | Tạo instrument trong constructor | cùng file, `eCommerceMetrics(Meter)` `:673-852` | mỗi metric hiện được tạo tường minh ở đây |
| 3 | **Không** phải sửa số trong test | `test/eCommerce.Tests/Observability/MetricsTests.cs` | test **không** đếm cứng; tên mới **phải** nằm trong `All` **và** có instrument — thiếu một trong hai ⇒ `TC06_phat_ra_DUNG_bang_metric_da_dang_ky` đỏ (đúng chủ ý) |
| 4 | Cập nhật bảng đăng ký metric `XC-005` §5.1 | `docs/features/cross-cutting/XC-005-observability-log-metric.md` §5.1 | đối chiếu số dòng với `All` lúc làm WP-34 |

> 📌 **Tương tác với `REP-001`:** 4 metric `reporting_*` **đã** có trong code (`WP-26`, `eCommerceMetrics.cs:262-265`) ⇒ `ACC-001` chỉ thêm 4: **58 → 62**.
> Test **không** đếm cứng ⇒ không có "con số cuối" phải sửa; mỗi PR chỉ thêm tên vào `All` + tạo instrument.

**Log (theo `XC-005`):**

| Sự kiện | Mức | Trường bắt buộc |
|---|---|---|
| Bắt đầu / kết thúc xuất | `Information` | `RunId`, `Scope`, `PeriodFrom`, `PeriodTo`, `RowCount`, `DurationMs`, `CorrelationId` |
| Sinh file xong | `Information` | `RunId`, `FileHash`, `SizeBytes`, `RowCount` |
| Không giành được khoá | `Warning` | `LockKey`, `TimeoutMs` — khuôn `ChannelTokenManager.cs:78-80` |
| Run `TuChoi` (kỳ chưa chốt / thiếu ánh xạ / `IsStale` / thiếu nguồn / hồ sơ sai) | `Warning` | `RunId` (của dòng `TuChoi`, §3 — log **sau** `CompleteAsync` của UoW `requiresNew`, **trước** khi ném, `D-588` (1)(iv)), `ErrorCode`, `PeriodFrom`, `PeriodTo` |
| Lệch tổng (bất biến BR-08) | `Error` | `RunId`, `ExpectedTotal`, `ActualTotal`, `Delta` |
| 🔒 **Cấm** | — | **Không** log nội dung file, **không** log MST/PII/token (`XC-005` BR-005) |
| 🔒 **Cấm** log trong vòng lặp nóng | — | **Không** log `Information` cho **từng dòng** — chỉ log **tổng kết** mỗi run (`XC-005` BR-004) |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | Hàm thuần dựng sổ cái | Unit | fact + ánh xạ cố định | số dòng + tổng đúng | **BR-01** |
| **TC-02** | Làm tròn **khi in, theo từng dòng** `AwayFromZero`; thuế **chép**, không tính lại | Unit | 3 dòng fact `VatAmount = 987,60` (POS 12.345 đ, VAT 8 %, `TinhTienHoaDon.cs:105`), `MoneyDecimals = 0` | mỗi dòng in `TienThue = 988`; `TotalTax` (run) = **2.964** = Σ dòng in, **khác** `Round(Σ) = Round(2.962,80) = 2.963`; sổ `Σ TienThue = 2.962,80 = Σ VatAmount` (BR-08 (iii) lệch 0); **đỏ** nếu tính lại thuế `ThanhTien × 8 %`, làm tròn tổng, làm tròn trong sổ, hoặc so `TotalTax` in với Σ sổ/read-model (`D-586` (3) ⑥ (ii)) | **BR-07** |
| **TC-03** | **Bất biến BR-08** | Unit | nhiều mức thuế trong 1 kỳ, có dòng giảm `Discount`/`LoyaltyDiscount` | `Σ thuế theo mức == tổng thuế`; `TotalGross == TotalNet + TotalTax` (dòng giảm `TienThue = 0`, `TongThanhToan = −số tiền`) | **BR-08** |
| **TC-04** | **Cấm** `==` trên tiền | Unit (quét) | tìm `==` giữa 2 biểu thức tiền | **0** match | **BR-06** |
| **TC-05** | Múi giờ VN | Unit (clock giả) | `2026-06-30 23:59` và `2026-07-01 00:01` giờ VN | rơi **đúng** ngày/kỳ | **BR-10** |
| **TC-06** | **0** literal tài khoản trong code | Unit (quét) | grep `511`, `3331`, `131` trong `*.cs` nghiệp vụ | **0** match | **BR-09**, **NFR-06** |
| **TC-07** | Xuất Mẫu 01 Phần II dùng **đúng** hàm có sẵn | Unit | dữ liệu giống `Mau01Part2CalculatorTests` | cột (6) = `(3) × (5)` theo `Mau01Column6Mode.ReducedRateTax` | **BR-01** |
| **TC-08** | Chỉ xuất kỳ **đã chốt** | **Integration** | kỳ `Mo` | `BusinessException` `eCommerce:Accounting:0002`; đọc lại ở UoW mới ⇒ **đúng 1** dòng `TuChoi`, `ErrorCode = 0002`, bộ ba `Period*` `NULL`, **0** run `DangTao` (§3, `D-588` (1), `D-589` (1)); **đỏ** nếu 0 dòng (ghi cùng UoW với lệnh ném) hoặc có run `DangTao` | **BR-02** |
| **TC-09** | **Chồng khung hiệu lực** ánh xạ bị DB chặn | **Integration** | 2 bản ghi cùng `SourceKind`, khung giao nhau | DB **chặn** (`EXCLUDE`) + `0010` | **BR-09** |
| **TC-10** | **Đối chiếu tổng lệch 0 đồng** | **Integration** | kỳ 1.000 dòng, có chứng từ có chiết khấu chứng từ + tiêu điểm; **kèm** 2 dòng POS 12.345 đ VAT 8 % (`VatAmount = 987,60`) và dòng `SoLuong = 1,5 × 33.333` (`LineAmount = 49.999,5`), hồ sơ `MoneyDecimals = 0`; **ca thêm (`D-585` ⑥)**: (a) sửa `RptAggDailySales.Revenue` của **một** ô `(BusinessDate, Nguon)` lệch **1 đồng** so với fact (fact giữ nguyên); (b) xoá dòng `RptAggDailySales` của **một** ô còn fact | `ReconcileRunAsync.Delta == 0` cho **cả ba** đẳng thức tách theo `SourceKind` (BR-08 (i)–(iii)) trên **sổ**, (i) so **theo từng ô** với `GetDailySalesAsync`; run `DaTao`, **0** `0006`; `TotalTax` run = Σ dòng in (`988 + 988` cho hai dòng VAT lẻ); ca (a) và (b): `0006`, run `DaHuy`, **0** artifact, `WithData` chỉ ra ô lệch; **đỏ** nếu so `TotalNet` thẳng với `RevenueNet`, nếu so **số in** với read-model (`1.976` ≠ `1.975,20` ⇒ `0006` oan — `D-586` (3)(4) ⑥ (i)), nếu (a) không ném (dựng `RevenueNet` từ fact dòng + fact chứng từ), hoặc nếu (b) không ném (bỏ qua ô thiếu) | **NFR-03**, **BR-08** |
| **TC-11** | **Tất định** | **Integration** | xuất cùng tham số 10 lần | `FileHash` **giống hệt** cả 10 | **BR-05**, **NFR-04** |
| **TC-12** | **Idempotent** + xuất lại sau run hỏng/thay thế (§3, §5.3) | **Integration** | (i) 1.000 lần cùng `IdempotencyKey`; (ii) run `DaHuy` (`0005`, như `TC-38`) rồi `CreateRunAsync` cùng tham số; (iii) run `ThatBai` (lỗi I/O) rồi gọi lại; (iv) run `TuChoi` (`0002`) rồi chốt kỳ, gọi lại; (v) `SupersedeRunAsync` trên run `DaCongBo`, gọi 2 lần (lần 2 lý do khác); (vi) gọi lại khi run đang `DangTao`; (vii) 2 luồng cùng `INSERT` sau `DaHuy`; (viii) schema (gộp (x)); (ix) sau (v), `CreateRunAsync` cùng tham số của run gốc | (i) **đúng 1** artifact, **1** run; (ii)(iii)(iv) run **mới** đi tới `DaTao`, run cũ giữ nguyên trạng thái + `ErrorCode`, **0** `23505`/`500`; (v) **đúng 1** run thay thế sống (`SupersedesRunId` = run gốc, khoá `acc:supersede:…`), lần 2 trả lại run đó, `SupersedeReason` **giữ** lý do lần 1; (vi) `409` + `RunId` (E5); (vii) **1** run mới, luồng thua nhận lại run đó (`23505` đúng tên index ⇒ đọc lại ở UoW `requiresNew` ⇒ A2) — **đỏ** `25P02` nếu đọc lại trong UoW hỏng; (ix) trả run **gốc** `DaCongBo` + `SupersededByRunId` = run thay thế (`D-587` (4)) — **đỏ** nếu `null` hoặc trả run thay thế; (viii) chèn 2 run `DaTao` cùng khoá ⇒ `23505`, 2 run `DaHuy` cùng khoá ⇒ được; (x) `pg_indexes.indexdef` của `UX_AccExportRuns_Tenant_IdempotencyKey_Live` có `NULLS NOT DISTINCT` + `WHERE` đúng 3 số `(int)` của `TuChoi`/`ThatBai`/`DaHuy` — **đỏ** nếu đổi số enum hoặc thiếu `NULLS NOT DISTINCT`. Chung: **đỏ** nếu UNIQUE toàn phần (ca ii–iv ⇒ `23505`) hoặc A2 trả run `DaHuy`/`ThatBai` (`D-587` ⑥; negative control: bỏ `WHERE` ⇒ (ii) đỏ, bỏ `requiresNew` ở nhánh đọc lại ⇒ (vii) đỏ) | **BR-12**, **BR-05**, **NFR-05** |
| **TC-13** | 3 instance song song | **Integration** | 3 UoW cùng kỳ | **0** artifact trùng | **BR-12**, **NFR-07** |
| **TC-14** | Cách ly tenant | **Integration** | A xuất, B đọc | B **0** dòng của A | **BR-13**, **NFR-08** |
| **TC-15** | Quan sát được | **Integration** | xuất thành công + thất bại (`TuChoi` `0003`, `DaHuy` `0006`, `ThatBai` I/O) + `Lock:0001` + gọi trùng (A2) + `0001` (`PeriodTo < PeriodFrom`) | **100 %** yêu cầu qua `YeuCau → KiemTra` có `CorrelationId` + **đúng một** dòng `AccExportRuns` mới, đọc ở UoW mới **sau** khi ném (dòng `TuChoi` có `ErrorCode`); `Lock:0001`/A2/`0001` **0** dòng mới (`D-588` (2)); metric tăng; **đỏ** nếu ghi `TuChoi` cùng UoW với lệnh ném (negative control: bỏ `requiresNew` ⇒ 0 dòng) | **NFR-09** |
| **TC-16** | File tiếng Việt | Unit | ghi tên có dấu `Đặng Thị Hòa` | byte đầu `EF BB BF`; đọc lại **đúng** chuỗi | **NFR-10** |
| **TC-17** | Artifact đã công bố **bất biến** | **Integration** | `UPDATE`/`DELETE` artifact `DaCongBo` | bị chặn + `0008` | **NFR-11**, **BR-04** |
| **TC-18** | **Cột ngoài allowlist** bị từ chối | Unit | hồ sơ có cột `Email` | `BusinessException` `eCommerce:Accounting:0009` | **BR-14** |
| **TC-19** | File **không** còn khi transaction rollback | **Integration** | lỗi sau khi ghi file, trước commit | **0** file rác trên đĩa | **BR-03** |
| **TC-20** | Chỉ ghi doanh thu cho đơn **đã xác nhận** | **Integration** | đơn có webhook `Delivered` **thiếu** `ConfirmedAtUtc` | **không** xuất hiện trong file + log `Warning` | **BR-11** |
| **TC-21** | **Cấm** xuất kỳ khoảng mở | Unit | thiếu `PeriodTo` | `BusinessException` `eCommerce:Accounting:0001` | **BR-03** |
| **TC-22** | Ma trận chuyển trạng thái **ném lỗi** | Unit | mọi cặp `(From, To)` | chỉ cặp hợp lệ đi qua; còn lại **ném** | **BR-04** |
| **TC-23** | GĐ3 **0** dòng giá vốn / **0** cột `CostMissing` | Unit | file `csv-generic` + enum `SourceKind` | 18 cột, **0** cột giá vốn; enum **không** có `CostPrice` (`D-195`) | **BR-15** |
| **TC-24** | Số **chưa có nguồn** ⇒ `0011` | **Integration** | (i) hồ sơ yêu cầu cột phí thực tế; (ii) phí sàn của kỳ chốt trước `WP-33` (cờ đọc `D-572`); (iii) `LoyaltyDiscount` của đơn `POST /redeem` không có snapshot tiền (K6); (iv) hồ sơ có cột `PhiVanChuyen` (§5.5) | cả 4: `BusinessException` `eCommerce:Accounting:0011`; **0** file, **0** ô `0`; mỗi ca **một** dòng `TuChoi` + `ErrorCode = 0011`, **0** run `DangTao` (kiểm ở `KiemTra`, §4.1, `D-588` (1), `D-589` (1)(2)); (iii) thêm: có snapshot tiền rồi gọi lại cùng tham số ⇒ run **mới** `DaTao`, **không** `409` — **đỏ** nếu đọc `GetSalesDocumentsAsync` sau commit `DangTao` (run kẹt, gọi lại trả E5); scope `DoanhThu` thường sinh **0** dòng `ShippingFee` | **BR-16**, **BR-17** |
| **TC-25** | Số hiệu tài khoản là **chuỗi tự do** | Unit | `TK-ABC`, `5111-1`, ` 511 `, chuỗi 33 ký tự | 3 chuỗi đầu **nhận** (trim), chuỗi 33 ký tự **từ chối** (`D-187`) | **BR-09** |
| **TC-26** | Thiếu ánh xạ `Approved` hiệu lực | **Integration** | chỉ có bản `Draft`/hết hiệu lực | `0003`; **0** artifact, **0** file (`D-187`); một dòng `TuChoi` + `ErrorCode = 0003`, **0** run `DangTao` (`D-588` (1), `D-589` (1)) | **BR-09** |
| **TC-27** | Duyệt ánh xạ **thiếu** `LegalBasisNote` | Unit | `ApproveMappingAsync` với `LegalBasisNote` rỗng | `BusinessException` `eCommerce:Accounting:0012`; trạng thái **không** đổi (`D-187`) | **BR-09** |
| **TC-28** | Hồ sơ/định dạng **chưa hỗ trợ** | Unit | `FormatKind = Xlsx`; hồ sơ `htkk-mau01` | `0013`; **0** artifact, **0** run `DaCongBo` (`D-188`/`D-189`) | **BR-17** |
| **TC-29** | `StorageKey` **không thoát** `RootPath` | Unit | `FileName` chứa `../`, `\`, đường dẫn tuyệt đối, ký tự điều khiển | **Từ chối**; resolve ra ngoài root ⇒ **từ chối**; **0** file ghi (`D-190`) | **BR-13** |
| **TC-30** | Tải file **lọc tenant** + audit | **Integration** | tenant A tải artifact của tenant B; A tải của A | B: `404`/`403` trước khi mở file; A: **đúng byte**; **đúng một** dòng `[ACC-DOWNLOAD]`, **0** PII (`D-190`/`D-192`) | **BR-03**, **BR-13** |
| **TC-31** | PII người mua **mặc định TẮT** | **Integration** | scope `DoanhThu` + hồ sơ `HoaDon` thiếu/có `Export.BuyerPii` | DoanhThu: **0** cột người mua; HoaDon thiếu quyền: `403`; có quyền: **2** cột + `ContainsBuyerPii = true` + audit (`D-191`) | **BR-14** |
| **TC-32** | Job dọn **không** xoá artifact đã công bố | **Integration** | file `.tmp` mồ côi 25 h; artifact `DaCongBo` cũ 3 năm; Setting `= 0` | `.tmp`/mồ côi **bị xoá**; artifact công bố **còn**; `0` ⇒ **0** xoá (`D-190`/`D-196`) | **BR-04** |
| **TC-33** | `IsStale` ⇒ chặn fail-closed | **Integration** | reader trả `IsStale = true`; rồi Setting trống/`-1` | `0004` + `lagSeconds`, **0** artifact; một dòng `TuChoi` + `ErrorCode = 0004`, **0** run `DangTao` (`D-588` (1), `D-589` (1)); hết `IsStale` rồi gọi lại cùng tham số ⇒ run **mới**, **không** `409` — **đỏ** nếu đọc `GetSalesLinesAsync` sau commit `DangTao` (`D-589` (2)); Setting sai ⇒ dùng **900 s**, **không** tắt kiểm (`D-194`) | **BR-17** |
| **TC-34** | Huỷ run giữa chừng (`DangTao`) — trạng thái **còn** sau khi ném | Unit + **Integration** | run `DangTao` + kỳ đổi trạng thái (mở lại; **mở lại rồi chốt lại** giữa `KiemTra` và `DaTao` — `ClosedAtUtc` mới); sổ lệch tổng (tiêm lệch 1 đồng); lỗi I/O khi ghi file; huỷ tay thiếu lý do | kỳ đổi: ném `0005`; lệch: ném `0006`; **đọc lại run ở UoW mới** ⇒ `DaHuy`, `CancelReason` cố định ≥ 10 ký tự, `ErrorCode` đúng mã, **0** artifact (`D-581` (3)); I/O ⇒ `ThatBai` + `ErrorCode` còn sau ném; **đỏ** nếu ghi trạng thái cùng UoW với lệnh ném (rollback ⇒ còn `DangTao`) — negative control: bỏ `requiresNew`; huỷ tay thiếu lý do ⇒ `0007`; `DaCongBo → DaHuy` ⇒ `0008` | **BR-18** |
| **TC-35** | Ranh giới đọc (khớp `REP-003` `TC-35`) | Unit (quét mã nguồn) | quét `modules/AccountingHub/**` | **0** `IRepository<Rpt`, **0** `RepPeriodClose`/`Reporting.Domain`, **0** `IReportAppService`/`IReportAdminAppService`, **0** `OrdOrders`/`InvStockLedger`; trạng thái kỳ chỉ qua `IReportFactReader` — đỏ khi thêm một tham chiếu cấm | **BR-01**, **BR-02** |
| **TC-36** | `DateFormat` là dữ liệu + in tất định (`D-584` ⑥) | Unit + quét | (i) `BusinessDate = 2026-12-05`, hồ sơ `dd/MM/yyyy` rồi `yyyy-MM-dd`; (ii) chạy với `CurrentCulture = de-DE` và `vi-VN`; (iii) validator: nhận `dd-MM-yyyy`, `yyyyMMdd`, `MM/dd/yyyy`; từ chối `dd/MM/yyyy HH:mm`, `d/M/yy`, `dd MMM yyyy`, `'ngay' dd/MM/yyyy`, `dd/MM-yyyy`, rỗng, 17 ký tự; (iv) `DateFormat` sai chèn thẳng DB; (v) quét `modules/AccountingHub/**/*.cs` trừ seed contributor | (i) `05/12/2026` / `2026-12-05` — negative control hard-code ⇒ ca 2 **đỏ**; (ii) cùng `05/12/2026`, `FileHash` bằng nhau — bỏ `InvariantCulture` ⇒ **đỏ**; (iii) từ chối ⇒ `0014`, hồ sơ không lưu; (iv) run ném `0014` ở `KiemTra`, **0** artifact; (v) **0** literal `dd/MM/yyyy`/`yyyy-MM-dd`; schema: `DateFormat varchar(16) NOT NULL`, seed `csv-generic` = `dd/MM/yyyy` | **BR-09**, **NFR-04** |
| **TC-37** | Khoảng xuất không nằm trọn một kỳ `DaChot` (`D-581` (2)) | **Integration** | (i) khoảng vắt hai kỳ `DaChot` liền kề; (ii) khoảng chạm kỳ `DaMoLai` | cả hai: `GetPeriodAsync` trả `null` ⇒ `0002`, **0** run `DangTao` | **BR-02** |
| **TC-38** | Kỳ đổi **sau** `DaTao` (`D-581` (3)) | **Integration** | run `DaTao`; (i) Reporting `ReopenPeriodAsync` rồi `PublishAsync`; (ii) mở lại **rồi chốt lại** (`ClosedAtUtc` + `SnapshotHash` mới) rồi `PublishAsync`; (iii) schema | (i)(ii): `PublishAsync` ném `0005`; đọc lại ở UoW mới ⇒ run `DaHuy` (hệ thống, `ErrorCode = 0005`), **0** `DaCongBo`; (i) đỏ nếu chỉ so `SnapshotHash` (vì `MoLai` giữ băm); (ii) đỏ nếu chỉ kiểm `null` (không lưu bộ ba); (iii) `AccExportRuns` có `PeriodId uuid`, `PeriodClosedAtUtc timestamptz`, `PeriodSnapshotHash varchar(64)` + CHECK §5.3 (chèn run `DaTao` thiếu bộ ba ⇒ `23514`) | **BR-18**, **BR-02**, **BR-03** |
| **TC-39** | Dòng giảm cấp chứng từ (`D-582` ⑥, VND) | Unit + Integration | (i) hoá đơn POS 2 dòng `LineAmount` 60000 + 40000, VAT 10 % (6000 + 4000), `DiscountTotal = 10000`, `PointsUsedAmount = 5000`; (ii) bỏ sinh dòng `Discount` (negative control); (iii) chứng từ `DonHang` `LoyaltyDiscountAmount = NULL`; (iv) chiết khấu `0` + điểm `0`; (v) `SoLuong = 1,5`, `DonGia = 33333`; (viii) quét `modules/AccountingHub/**` | (i) **4** dòng: 2 `Revenue` (chiết khấu `0`), 1 `Discount` (`10000`, thuế `0`, `TongThanhToan = −10000`), 1 `LoyaltyDiscount` (`5000`); `TotalNet = 85000`, `TotalTax = 10000`, `TotalGross = 95000 = RetailBill.TotalPayment`; đối chiếu (i) `90000 = RevenueNet` (`Revenue` của ô `(BusinessDate, BanLe)` từ `GetDailySalesAsync`, `D-585`) — **đỏ** nếu phân bổ `6000`/`4000`, gộp `Discount = 15000`, hoặc ném `0006`; (ii) `0006`, artifact huỷ; (iii) `0011`, **0** file; (iv) **0** dòng giảm; (v) trên **sổ** `ThanhTien − ChietKhau = LineAmount = 49.999,5` chính xác (không làm tròn); in với `MoneyDecimals = 0` ⇒ `50.000`, đối chiếu (i) vẫn lệch 0; (viii) **0** `MoneyAllocator`; `TC-23` vẫn 18 cột | **BR-08**, **BR-17** |
| **TC-40** | Cột `KenhBan` (`D-583` ⑥) | Unit + Integration | (i) đơn `ChannelCode = "shopee"` + chiết khấu chứng từ; (ii) hoá đơn POS; (iii) đơn `ChannelCode NULL`; (iv) dòng `ChannelFee`; (v) hai chứng từ khác kênh cùng `SourceKind` | (i) dòng `Revenue` và `Discount` đều `shopee` — đỏ nếu `DonHang`; (ii) `BanLe`, read-model `ChannelCode IS NULL` — đỏ nếu sentinel; (iii) ô rỗng + 1 cảnh báo `KenhBanRong`, file vẫn sinh; `GetRunAsync` gọi lại sau đó vẫn trả cảnh báo (`WarningsJson`); (iv) mã kênh của ô `RptChannelDailyPerformance`; (v) **cùng** `TaiKhoanNo`/`TaiKhoanCo` — negative control cho ánh xạ đọc `KenhBan` ⇒ đỏ; schema: `RptFactSalesDocuments.ChannelCode varchar(32)` nullable, `RptFactSalesLines` **0** cột `ChannelCode`; `TC-23` 18 cột | **BR-09**, **BR-01** |
| **TC-41** | `IReportFactReader` **không** có bề mặt HTTP (`D-581` (1)) | Integration (API surface) | liệt kê route ABP/Swagger của Host | **0** route chứa `report-fact-reader`/`ReportFactReader` — đỏ nếu interface bị ABP tự mở | **BR-01** |
| **TC-42** | Tạo/sửa hồ sơ xuất (A4, `D-188` (3), `D-584`) | **Integration** | (i) thiếu `Profile.Manage`; (ii) cột `Email`; (iii) `DateFormat = d/M/yy`; (iv) `FormatKind = Xlsx`; (v) `Code` trùng; (vi) cột `TenNguoiMua` không có `Export.BuyerPii`; (vii) sửa `Delimiter` của hồ sơ đã có run `DaCongBo` rồi tạo run mới | (i)/(vi) `403`; (ii) `0009`; (iii) `0014`; (iv) `0013`; (v) `0015` — cả (ii)–(v) hồ sơ **không** lưu; (vii) run mới dùng dấu mới, artifact cũ **cùng** `Sha256` như trước (không sinh lại) | **BR-09**, **BR-14** |

### 14.2 Fixture skeleton (xUnit)

```csharp
public class AccountingExportTests
{
    /// TC-02 — thue CHEP tu fact, lam tron KHI IN theo TUNG DONG (XC-001 BR-005, D-188 (2)).
    /// Du lieu chon de Σ dong in KHAC Round(Σ): 3 x 987,60 (POS 12.345 d, VAT 8 %).
    [Fact]
    public async Task TC02_lam_tron_khi_in_theo_tung_dong()
    {
        var facts = BaDongVat(987.60m, 987.60m, 987.60m);          // VatAmount fact, 2 chu so
        var so = AccountingLedgerBuilder.Build(facts, AnhXaChuan()); // so: CHEP NGUYEN, khong lam tron

        using var ms = new MemoryStream();
        var inRa = await new CsvExportWriter().WriteAsync(so, ProfileCsvGeneric(moneyDecimals: 0), ms, default);

        var sigmaSo = so.Lines.Sum(l => l.TienThue);                 // 2962,80
        var lamTronTong = decimal.Round(sigmaSo, 0, MidpointRounding.AwayFromZero); // 2963

        Assert.True(BangNhau(sigmaSo, facts.Sum(f => f.VatAmount)), "so phai = Σ VatAmount (BR-08 (iii))");
        Assert.True(BangNhau(inRa.TotalTax, 2964m), $"Σ dong in = {inRa.TotalTax}");       // 988 x 3
        Assert.False(BangNhau(inRa.TotalTax, lamTronTong), "tong in PHAI khac Round(tong)"); // BR-07
    }

    /// TC-03 — bat bien hoa don: Sum thue theo tung muc == tong thue (XC-001 BR-010/BR-011).
    [Fact]
    public void TC03_bat_bien_tong_thue_va_tong_thanh_toan()
    {
        var ledger = AccountingLedgerBuilder.Build(NhieuMucThue(), AnhXaChuan());

        var theoMuc = ledger.Lines.GroupBy(l => l.MaThue).Sum(g => g.Sum(l => l.TienThue));

        Assert.True(BangNhau(theoMuc, ledger.TotalTax), $"{theoMuc} != {ledger.TotalTax}");
        Assert.True(BangNhau(ledger.TotalNet + ledger.TotalTax, ledger.TotalGross), "net + thue != gross");
    }

    /// TC-08 — ky CHUA chot thi KHONG duoc xuat (REP-001 D8 + ADR-05). Guard PHAI nem loi.
    [Fact]
    public async Task TC08_ky_chua_chot_thi_nem_0002()
    {
        var sut = TaoAppServiceVoiKy(trangThaiKy: RepPeriodStatus.Mo);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            sut.CreateRunAsync(new CreateExportRunDto
            {
                Scope = AccountingExportScope.DoanhThu,
                ProfileId = ProfileCsvGenericId,
                PeriodFrom = new DateTime(2026, 7, 1),
                PeriodTo = new DateTime(2026, 7, 31)
            }));

        Assert.Equal("eCommerce:Accounting:0002", ex.Code);
    }

    /// TC-16 — file tieng Viet PHAI co BOM, neu khong Excel mo ra mat dau (NFR-10).
    [Fact]
    public async Task TC16_file_csv_co_BOM_utf8()
    {
        using var ms = new MemoryStream();
        await new CsvExportWriter().WriteAsync(LedgerCoDau(), ProfileCsvGeneric(), ms, default);

        var bytes = ms.ToArray();
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());

        var text = System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("Đặng Thị Hòa", text);
    }

    /// TC-06 — cam hard-code so hieu tai khoan (ADR-07 · NFR-06).
    [Fact]
    public void TC06_khong_hard_code_tai_khoan_ke_toan()
    {
        var viPham = QuetMaNguon(@"\b(511|515|521|632|641|642|131|3331[0-9]?)\b")
            .Where(f => !f.Contains("Test", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(viPham.Count == 0, "Hard-code tai khoan:\n" + string.Join("\n", viPham));
    }

    // ⚠️ So sanh tien KHONG dung == / Assert.Equal tren hai bieu thuc tien (XC-001 BR-003, ADR-09) —
    // dung hieu so tuyet doi tren gia tri CUNG THANG (so voi so, in voi in).
    private static bool BangNhau(decimal tien, decimal khac) => Math.Abs(tien - khac) == 0m;
}
```

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] 42 test case pass, phủ **hết 18 BR** và **NFR-03…NFR-11** (cột "Phủ" §14.1); **NFR-01**, **NFR-02**, **NFR-12** đạt ngưỡng ở phép đo hiệu năng §13 (integration đo thời gian/bộ nhớ + benchmark tải), ghi số đo vào handover `WP-34` — **không** thuộc 42 TC
- [ ] **Giá vốn/phí sàn chỉ tiêu thụ:** `ACC-001` **0** tham chiếu `PrcCostPrices`/`Pricing.Domain`/`Reporting.Domain`/`IRepository<Rpt*>`; thiếu nguồn ghi `NULL` + cờ, **0** chỗ ghi `0` thay "chưa biết" (`TC-23`, `TC-24`; `D-177`/`D-179`/`D-186`)
- [ ] ⭐ **File xuất được kiểm tra bằng 1 KẾ TOÁN THẬT** — DoD nguyên văn của `implementation-plan.md:215`
- [ ] ⭐ **Có test đối chiếu tổng** (lệch 0 đồng) — DoD của `implementation-plan.md:215`
- [ ] **0** literal số hiệu tài khoản trong code nghiệp vụ (BR-09, `TC-06`)
- [ ] **Không** query bảng giao dịch: test/`grep` chứng minh `ACC-001` **không** tham chiếu `OrdOrders`/`OrdOrderLines`/`InvStockLedger` (BR-01)
- [ ] **4 `DbSet`** đã khai trên `eCommerceDbContext` **và** runtime resolve được `IRepository<AccExportRun, Guid>` (ADR-11)
- [ ] **`EXCLUDE USING gist`** đã **chạy thật** trên PostgreSQL container (`TC-09`) — 🚨 khắc phục nợ đã ghi ở `XC-006` §14.5 (`XC-006-phan-loai-thue-gtgt.md:665`) và `rep-001:1144` (F7)
- [ ] **File CSV mở được** bằng Excel **giữ đúng dấu tiếng Việt** (NFR-10)
- [ ] **10 permission** đã khai ở `eCommerceConsts` **và** đăng ký ở `eCommercePermissionDefinitionProvider` (thiếu ⇒ `403` kể cả admin)
- [ ] **0** literal dấu phân cách/thập phân/tên cột/định dạng trong `modules/AccountingHub/**` (quét mã nguồn, khuôn `TC-06`; `D-188`); seed **đúng 1** hồ sơ `csv-generic`
- [ ] Artifact đã công bố **không** bị job xoá; hạn lưu mặc định `Accounting.ArtifactRetentionMonths = 0` (`TC-32`; `D-196`); `StorageKey` không thoát `RootPath` (`TC-29`; `D-190`)
- [ ] **`[Authorize]` cấp class** trên `AccountingExportAppService`
- [ ] **4 metric mới** đã thêm vào `All` + có instrument; **không** sửa số đếm trong test (test **không** đếm cứng — xem §13)
- [ ] ⚠️ **Việc còn nợ ghi rõ:** `csv-bravo`/`csv-misa` **chưa kiểm chứng** và **không seed**; `htkk-mau01` **bị chặn** chờ file mẫu (`D-188`/`D-189`)
- [ ] Tài liệu này cập nhật khớp code

### 14.4 Definition of Ready

- [x] ✅ Đã kiểm hiện trạng: **0** module `AccountingHub`, **0** app service export, **0** gói Excel/CSV (`Directory.Packages.props`)
- [x] ✅ Đã kiểm hiện trạng read-model (`20/12/2026`): **có** `RptFactSalesLines`/`RptFactInventorySnapshots`/`RptAggDailySales`/`RptWatermarks` + **`RepPeriodClose`** (`WP-26`); **thiếu** `IReportFactReader`, `RptChannelDailyPerformance`, cột giá vốn, `ChannelCode` + chiết khấu cấp chứng từ trên fact dòng
- [x] ✅ Hợp đồng dữ liệu `IReportFactReader` cho `ACC-001` đã chốt thiết kế: **Q14** `D-581` (`GetPeriodAsync`), **Q15** `D-582` (`GetSalesDocumentsAsync` + `RptFactSalesDocuments`), **Q16** `D-583` (`ChannelCode` trên bảng chứng từ), **Q13** `D-584` (`DateFormat`)
- [ ] ⬜ DoR `WP-34` (`arch`, **trước** `migrations add`): đường Reporting biết đơn `DonHang` có lần tiêu điểm (`D-582` (4)); thiếu ⇒ `LoyaltyDiscountAmount = NULL` ⇒ `0011`
- [x] ✅ **Q17** đóng (`D-585`): `RevenueNet` của BR-08 (i) đọc qua method 7 `GetDailySalesAsync` (`RptAggDailySales`, 0 migration), so theo ô `(BusinessDate, Nguon)`
- [x] ✅ **Q18–Q20** đóng (`D-587`/`D-588`/`D-589`): UNIQUE một phần dạng loại trừ + `SupersededByRunId`; dòng `TuChoi` ở UoW `requiresNew` khi còn giữ khoá; mọi kiểm dữ liệu ở `KiemTra`, đọc một lần, dùng lại
- [ ] ⬜ Bảng câu hỏi kế toán §15.1a (`K1`–`K9`) trả lời ở hàng `T-n` — chặn **release**, **không** chặn code (cột `continueWhileWaiting`); `K5` (hạn lưu) **không** chặn xuất file
- [x] ✅ Đã xác định **nguồn số liệu duy nhất** = read-model qua `IReportFactReader` (`rep-001:596,613`)
- [x] ✅ Đã xác định **điều kiện tiên quyết** = `RepPeriodClose.DaChot` (`rep-001:220-241`)
- [x] ✅ Đã xác định **khuôn tái dùng** = `Mau01Part2Calculator` (hàm thuần) + `Mau01Column6Mode`
- [ ] ⬜ **`REP-001` phải xong trước** (GĐ3) — `ACC-001` **không** tự query DB giao dịch; hợp đồng `IReportFactReader` **phải** được khai bổ sung ở `Reporting.Application.Contracts` (`D-183`)
- [x] ✅ **Q2 đóng (`D-188`)**: GĐ3 = CSV cấu hình được, seed **1** hồ sơ `csv-generic`, **0** gói; cột chi tiết chờ **1 file mẫu** thật (`R3-3`) — chưa kiểm chứng với Bravo/MISA
- [x] ✅ **Q1 đóng (`D-187`)**: số hiệu tài khoản là **dữ liệu**, chuỗi tự do; ⬜ **còn chờ giá trị thật** (bảng Nợ/Có từng `SourceKind`, `R3-3`) trước khi code
- [x] ✅ **Q4 đóng (`D-190`)**: lưu trên đĩa qua `IAccArtifactStore`, `RootPath` là Setting; OPS đưa vào backup
- [ ] ⬜ **File mẫu HTKK** chỉ cần để mở khoá `htkk-mau01` (GĐ3.1) — **không** chặn GĐ3 (`D-189`)
- [ ] ⬜ Chốt `SHP-002` **Q6** (`shp-002:1054`) — ảnh hưởng nội dung file; `NOT-002` **Q9** đã đóng (`D-193`)

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng |
|---|---|---|---|---|
| **Q1** | Kế toán dùng **hệ thống tài khoản** nào, và ánh xạ `SourceKind → Nợ/Có` ra sao? | **Kế toán trưởng** | ✅ **Closed (D-187)** | Seed **0** dòng; số hiệu **chuỗi tự do** `varchar(32)`; chỉ `Approved` hiệu lực; thiếu ⇒ `0003` + 0 file; `LegalBasisNote` bắt buộc (`0012`). **Giá trị thật** chờ `R3-3` — §15.1a **K1** (chế độ), **K2** (bảng Nợ/Có) |
| **Q2** | Cột/kiểu số **chính xác** mà **Bravo**/MISA nhận? Có cần `.xlsx`? | Kế toán trưởng + Kế toán | ✅ **Closed (D-188)** | GĐ3 = **CSV cấu hình được**, seed **1** `csv-generic` (`;` · `,` · UTF-8 BOM · CRLF), **0** gói; XLSX = GĐ3.1. Cột chi tiết chờ file thật — **chưa** kiểm chứng — §15.1a **K3**, **K7** |
| **Q3** | Giao diện file nộp **HTKK/eTax**: lấy file mẫu ở đâu? | Kế toán trưởng | ✅ **Closed (D-189)** | `htkk-mau01` **BỊ CHẶN** — chọn ⇒ `0013`, 0 artifact; mở khoá cần **4** điều kiện (file mẫu thật + `D-xx` mới + P9 + golden-file) |
| **Q4** | Lưu file ở đâu? Ai dọn file cũ? | Kiến trúc trưởng + Vận hành | ✅ **Closed (D-190)** | `Disk(0)` qua **một cổng** `IAccArtifactStore`, `RootPath` là Setting; job dọn **chỉ** xoá tạm/mồ côi; OPS backup `RootPath`. Hạ tầng **production** (object storage có phí) = `R3-8` — §15.1a **K4** |
| **Q5** | File xuất có **thông tin người mua** không? | Kế toán trưởng + Kiến trúc trưởng | ✅ **Closed (D-191)** — căn cứ pháp lý còn chờ `R3-5` | Mặc định **0 PII**; **chỉ** `Scope.HoaDon` được đúng 2 cột `TenNguoiMua`/`MstNguoiMua` + permission `Export.BuyerPii` + `ContainsBuyerPii` + audit |
| **Q6** | Có cần **khoá file bằng mật khẩu** khi gửi ra ngoài không? | Kiến trúc trưởng + Security | ✅ **Closed (D-192)** | **Không** mã hoá/ZIP; quyền tải + lọc `TenantId` + audit `[ACC-DOWNLOAD]` + `SHA-256` + HTTPS |
| **Q7** | `ACC-001` **tự lấy** read-model hay để `REP-003` **xuất file hộ**? | Kiến trúc trưởng + Kế toán | ✅ **Đã chốt — `D-183`**: `ACC-001` **tự đọc** qua hợp đồng chỉ đọc `IReportFactReader` (in-process) và **tự sở hữu** file + `SHA-256` + `AccExportRuns`/`AccExportArtifacts` append-only; Reporting **không** sinh artifact kế toán, **không** giữ hash | Không còn chặn ranh giới module; còn phụ thuộc WP GĐ3 bổ sung hợp đồng |
| **Q8** | Số liệu **điểm thưởng** (`LOY-001`) là **chi phí** hay **giảm trừ doanh thu**? | Kế toán trưởng | ✅ **Đã chốt — `D-166`**: **giảm trừ doanh thu** khi điểm được dùng cho một đơn bán, là **một dòng giảm riêng** (`SourceKind.LoyaltyDiscount`); **cấm** cộng trùng vào `Discount`; **không** seed ánh xạ, thiếu ⇒ `0003` | §5.5 đã sửa theo; không còn mở |
| **Q9** | **Chi phí gửi thông báo** vào **giá vốn đơn** hay **chi phí kỳ**? | Kế toán trưởng | ✅ **Closed (D-193)** | **Chi phí kỳ** (không vào giá vốn); kỳ = `OccurredAtUtc` UTC+7; giữ 8 cột sổ chi phí, **không** `OrderId`, **cấm** join với bảng đơn; 0 đổi `CogsAmount`/`GrossMargin` |
| **Q10** | Ngưỡng `IsStale` để **chặn** xuất là bao nhiêu giây? | Kiến trúc trưởng + Vận hành | ✅ **Closed (D-194)** | **Một** nguồn: Setting theo tenant `Reporting:StaleSeconds` (mặc định **900 s** = 3× nhịp job 5 phút; `NFR-REP-001-003`, `rep-001:803`); chặn khi `IsStale = true` ⇒ `0004`; Setting trống/sai/≤ 0 ⇒ 900, không tắt kiểm |
| **Q11** | Có xuất **dòng giá vốn** (bút toán 632/156) không, hay chỉ xuất doanh thu/thuế? | **Kế toán trưởng** | ✅ **Closed (D-195)** | GĐ3 **KHÔNG** xuất dòng giá vốn: **0** `SourceKind.CostPrice`, §6.4 giữ **18** cột, **0** cột giá vốn/`CostMissing`; giá vốn ở báo cáo (`D-177`/`D-181`/`D-186`); mở lại = `D-xx` mới |
| **Q12** | **Hạn lưu trữ artifact** kế toán theo luật là bao nhiêu tháng? | **Kế toán trưởng** + chủ dự án (R3-3) | ⬜ **`Open`** — `D-196` chốt **mặc định KHÔNG xoá** (Setting `Accounting.ArtifactRetentionMonths = 0`); **`24` tháng chỉ là đề xuất** (`D-182`), **không** phải kết luận pháp lý | 🔴 Bật đường xoá cần **kết luận bằng văn bản** (`R3-3`) + `D-xx` mới + BA sửa cùng PR; job mặc định dry-run, fail-closed về `0`. **KHÔNG chặn xuất file** và không chặn code (mặc định giữ vô hạn) — §15.1a **K5**, đồng bộ `REP-003` Q7 (`D-182`) |
| **Q13** | Định dạng ngày trong file (`NgayHachToan`) có là **dữ liệu** hồ sơ không? (a) thêm cột `AccExportProfiles.DateFormat varchar(16)` mặc định `dd/MM/yyyy` (additive, khuôn `D-188` (1)) · (b) giữ cố định `dd/MM/yyyy` trong writer | DEC (+ kế toán qua **K3**) | ✅ **Closed (D-584)** — (a): `DateFormat varchar(16) NOT NULL`, seed `dd/MM/yyyy`, ngữ pháp đóng, sai ⇒ `0014`, in `InvariantCulture` | §5.1/§5.2/§6.3/§6.4 cột 2 + quy tắc #9/§11; `TC-36` (TC-16 giữ nguyên) |
| **Q14** | Trạng thái kỳ (`DaChot`, `ClosedAtUtc`, `SnapshotHash`) `ACC-001` đọc ở đâu? (a) method additive `GetPeriodAsync` trên `IReportFactReader` (in-process, 0 permission) · (b) gọi `IReportAdminAppService.GetKyChotsAsync` (đòi `eCommerce.Reports`, `ReportAdminAppService.cs:24`) · (c) đọc `IRepository<RepPeriodClose>` | DEC | ✅ **Closed (D-581)** — (a): method thứ 5 `GetPeriodAsync(from, to)` trả kỳ `DaChot` duy nhất phủ trọn khoảng hoặc `null`; bộ ba so lại trước `DaTao` và trong `PublishAsync` | BR-02, E6, §4.1, §6.1, §8.2 #5; `TC-08`/`TC-34`/`TC-35`/`TC-37`/`TC-38` |
| **Q15** | Chiết khấu + tiền điểm **cấp chứng từ** (không nằm trên dòng fact; POS cấm chiết khấu hai tầng — `TinhTienHoaDon.cs:154-160`) đưa vào file thế nào? (a) **một dòng riêng mỗi chứng từ** (`SourceKind.Discount`/`LoyaltyDiscount`), **không** phân bổ xuống dòng · (b) phân bổ theo tỉ lệ thành tiền · (c) chỉ xuất tổng ngày | DEC (+ kế toán duyệt lô M4) | ✅ **Closed (D-582)** — (a): một dòng `Discount` + một dòng `LoyaltyDiscount` mỗi chứng từ (khi > 0), không phân bổ; nguồn `RptFactSalesDocuments` qua `GetSalesDocumentsAsync`; đối chiếu tách theo `SourceKind` trên **sổ**, net **sổ** = `RevenueNet − Σ LoyaltyDiscount` (`D-586` (2)) | §5.2, §5.5, §6.1, §6.4, BR-08/§8.1, §12; `TC-03`/`TC-10`/`TC-39`; câu thuế VAT ⇒ **K8** |
| **Q16** | Cột `KenhBan`: (a) `GetSalesLinesAsync` trả `ChannelCode` (Reporting thêm cột additive vào fact — WP của Reporting) · (b) `KenhBan` = `Nguon` (`BanLe`/`DonHang`) ở GĐ3 · (c) bỏ khỏi bộ cột mặc định | DEC | ✅ **Closed (D-583)** — phương án (d), **khác** khuyến nghị (b) của BA: cột `ChannelCode varchar(32) NULL` trên `RptFactSalesDocuments` (cùng migration `D-582`, 0 cột trên fact dòng); `BanLe` ⇒ chuỗi `BanLe`; `ChannelFee` ⇒ `RptChannelDailyPerformance.ChannelCode`; thiếu ⇒ rỗng + cảnh báo | §5.5 bảng `KenhBan`, §6.1, §6.4 cột 5; `TC-40`; ánh xạ Nợ/Có theo kênh ⇒ **K9** |
| **Q17** | `RevenueNet` của BR-08 (i) (`D-582` (3)(i): Σ `Revenue` của `RptAggDailySales`, `D-574`) — 6 method `IReportFactReader` **không** trả `RptAggDailySales`, BR-01 cấm `IReportAppService`. (a) method additive thứ 7 (vd `GetDailySalesAsync(from, to)` → `(BusinessDate, Nguon, Revenue, DocumentDiscountTotal, DocumentCount)`, in-process, 0 route, 0 permission — khuôn `D-581`/`D-582`) · (b) `RevenueNet` = Σ `LineAmount` (`GetSalesLinesAsync`) − Σ `DocumentDiscount` (`GetSalesDocumentsAsync`), dựa bất biến Reporting BR-REP-001-016 — (i) khi đó chỉ bắt lỗi sổ `ACC-001` (thiếu/thừa dòng, chép sai), không bắt lệch fact ↔ bảng ngày | DEC (DOCREV vòng 1 #3) | ✅ **Closed (D-585)** — (a): method thứ 7 `GetDailySalesAsync(from, to)` → `DailySalesFact(BusinessDate, Nguon, Revenue, DocumentDiscountTotal, DocumentCount)`; so theo ô `(BusinessDate, Nguon)`, ô thiếu một phía = 0 ⇒ `0006`; hai cột sau chỉ chẩn đoán | BR-08 (i), §6.1, §8.1 #1, `TC-10` (ca a/b), `TC-39` (i); `rep-001` §7.3 + một câu (`v0.6`) |
| **Q18** | Vòng đời `IdempotencyKey` của `AccExportRuns` (DOCREV vòng 2 P1 #1): (a) UNIQUE **một phần** `WHERE Status NOT IN (TuChoi, ThatBai, DaHuy)` + run thay thế dùng khoá riêng `acc:supersede:{tenantId}:{supersedesRunId}`; gọi `CreateRunAsync` cùng tham số sau supersede trả run **gốc** `DaCongBo` (giữ khoá gốc) · (b) thêm bộ đếm lần thử / `SupersedesRunId` vào khoá UNIQUE toàn phần | DEC | ✅ **Closed (D-587)** — (a): UNIQUE một phần dạng loại trừ `NOT IN` (enum mới mặc định giữ khoá), khoá run thường tất định, run thay thế `acc:supersede:…`; gọi lại sau supersede trả run gốc **kèm** `ExportRunDto.SupersededByRunId` (tính khi đọc, 0 cột); `23505` đúng tên ⇒ đọc lại ở UoW `requiresNew`, tên khác ném tiếp | §1 BR-05/A2/A3, §3, §5.2, §5.3, §6.1, §7.4, §8.1 #4, §8.2 #1, §11, §12; `TC-12` (ii)–(x) |
| **Q19** | Lần xuất bị `TuChoi` ở `KiemTra` (DOCREV vòng 2 P2 #2): (a) `INSERT` dòng `TuChoi` + `ErrorCode` ở UoW `requiresNew` rồi mới ném · (b) **không** lưu dòng — bỏ `TuChoi` khỏi `ErrorCode`/NFR-09/log `RunId` | DEC | ✅ **Closed (D-588)** — (a): dòng `TuChoi` ở UoW `requiresNew` trong lúc còn giữ khoá, rồi mới ném (khuôn `GhiLoTuChoiAsync`, `AddressNormalizationAppService.cs:369-378`); lỗi ghi không nuốt; chặn trước `YeuCau → KiemTra` 0 dòng; dòng `TuChoi` ngoài index (`D-587`) | §3, §5.2 `ErrorCode`, NFR-09, §8.1 #9, §12, §13 log; `TC-08`/`TC-15`/`TC-24`/`TC-26`/`TC-33` |
| **Q20** | Kiểm `0003`/`0004`/`0011` (dữ liệu) (DOCREV vòng 2 P2 #3): (a) chạy ở `KiemTra` **trước** commit `DangTao` (đọc `GetSalesLinesAsync`/`GetSalesDocumentsAsync` + tra ánh xạ trước) · (b) giữ thứ tự cũ, thêm cạnh `DangTao → DaHuy` (hệ thống) cho ba mã ở UoW `requiresNew` | DEC | ✅ **Closed (D-589)** — (a): thứ tự `KiemTra` `0013` → `0014` → `0011` cột → `0002` → `0004`/`0011` dòng → `0003`, đọc một lần, dùng lại, cấm đọc lại sau `DangTao`; sau commit `DangTao` chỉ `0005`/`0006`/I/O; 0 cạnh mới. Run kẹt `DangTao` do sự cố hạ tầng: **ngoài** `D-589`, khôi phục = huỷ tay (§3), **không** job tự huỷ (tồn đọng, §12) | §1 Basic Flow 2/4, §3, §4.1, §6.1, §8.2 #4, §12; `TC-08`/`TC-24`/`TC-26`/`TC-33` |
### 15.1a Bảng câu hỏi kế toán — trả lời **một lần** ở hàng `T-n` (`D-561`; kế toán = chủ dự án, `D-114` M4 · `R3-3`/`R3-8`)

> BA **không** chốt; khuyến nghị đứng đầu ô, câu trả lời sẽ thành dòng `D-xx`. "Chặn" = chặn **release** trừ khi ghi khác; **không** câu nào
> chặn viết code vì mỗi câu có `continueWhileWaiting` (WP-34 vẫn chờ chữ ký `T-n` — `D-561` ②). Văn bản pháp lý/thông số phần mềm kế toán: **chưa xác minh** (không tra trong lần viết này).

| # (Q gốc) | Câu hỏi (chọn một) | Khuyến nghị | Hệ quả nếu chọn khác | Chặn | `continueWhileWaiting` |
|---|---|---|---|---|---|
| **K1** (Q1) | **Chế độ kế toán đang áp:** (A) chế độ doanh nghiệp đầy đủ (Thông tư 200/2014 của Bộ Tài chính hoặc văn bản thay thế đang hiệu lực — ghi số hiệu) · (B) doanh nghiệp nhỏ và vừa (Thông tư 133/2016 của Bộ Tài chính) · (C) hộ kinh doanh / khác (ghi số hiệu) | **Không khuyến nghị** — câu pháp lý; kế toán chọn theo đăng ký thật. Về kỹ thuật A/B/C **cùng một code** (số hiệu là chuỗi tự do, `D-187` (2)) | 0 đổi code/schema; chỉ đổi dữ liệu K2 + nội dung `LegalBasisNote` | release (duyệt ánh xạ cần `LegalBasisNote`, `0012`) | ánh xạ **fixture** mã giả trong test, **0** literal số hiệu thật (`NFR-06`, `TC-06`) |
| **K2** (Q1) | **Bảng Nợ/Có** — điền mẫu `SourceKind │ TK Nợ │ TK Có │ TaxRateCode (nếu tách theo mức thuế) │ căn cứ`. Phạm vi: (A) đủ 8 `SourceKind` (§5.5) trước UAT · (B) chỉ `SourceKind` của scope dùng lúc go-live (tối thiểu `DoanhThu`: `Revenue`, `Discount`, `OutputTax`, `LoyaltyDiscount` — **không** `ShippingFee`: GĐ3 chưa có nguồn, §5.5); scope khác ném `0003` · (C) cần ánh xạ chi tiết hơn `SourceKind` (theo kênh/kho) | **(B)** — mở dần theo scope, scope thiếu ánh xạ đã fail-closed `0003`, 0 code khác (A) | (A): như (B) nhưng phải đủ trước UAT. (C): theo **kênh** trái §1 (*"thuế theo hàng hoá, không theo kênh"*, `XC-006`) ⇒ cần `D-xx` + đổi khoá ánh xạ/migration; theo **mức thuế** cần thêm `TaxRateCode` vào khoá `EXCLUDE` (§5.3 — hiện chỉ `(TenantId, SourceKind)` + khoảng hiệu lực) + quy tắc chọn mức cho dòng không có `VatPercent` (`DonHang`, §6.4 cột 13) ⇒ `D-xx` mới | release (scope tương ứng) | seed **0** ánh xạ; thiếu ⇒ `0003`, **0** file (`TC-26`) |
| **K3** (Q2, Q13) | **File mẫu phần mềm kế toán:** (A) gửi **1 file mẫu nhập thật** (template import) + tên/phiên bản phần mềm ⇒ kế toán/BA lập hồ sơ `csv-«tên»` là **dữ liệu** (`D-188` (3)) · (B) dùng `csv-generic` (18 cột §6.4, `;`, thập phân `,`, UTF-8 BOM, CRLF, `dd/MM/yyyy`) và kế toán tự ghép cột khi nhập · (C) phần mềm **chỉ** nhận `.xlsx` | **(A)**; kèm điền: danh sách cột + thứ tự + tiêu đề · mã hoá (UTF-8 BOM / UTF-8 / khác) · dấu phân cột (`;`/`,`/tab) · dấu thập phân + có/không dấu nghìn · định dạng ngày · số chữ số tiền (VND) · một file một scope hay gộp | (B): DoD *"1 kế toán thật kiểm"* vẫn bắt buộc (K7). Định dạng ngày nhận được ⇒ nhập vào `DateFormat` của hồ sơ (dữ liệu, 0 code), **phải** thuộc ngữ pháp đóng `D-584` (2); ngoài ngữ pháp ⇒ cần `D-xx` mới. (C): mở bước 2 `D-188` (5) — đủ 4 điều kiện, +1 gói, người duyệt giấy phép (P9) | release (DoD `implementation-plan.md:215`) | writer CSV tham số hoá theo `AccExportProfiles`; seed đúng `csv-generic`; `Xlsx`/`htkk-mau01` ⇒ `0013` |
| **K4** (Q4, `R3-8`) | **Lưu artifact ở production:** (A) đĩa máy chủ app `Disk(0)` + OPS đưa `RootPath` vào backup · (B) object storage có phí (chọn NCC + hợp đồng = chủ dự án) · (C) trong DB (`bytea`) | **(A)** cho go-live một máy chủ — 0 chi phí, đúng `D-190` | (B): thêm nhánh triển khai **cùng cổng** `IAccArtifactStore` + job copy, **0** đổi bảng/DTO/API (`D-190` (4)); chi phí + NCC là vùng cấm, người chọn. (C): đã loại (`D-190` (5) — phình backup, rollback xoá mất file) | release | `Disk(0)`, `RootPath` là Setting (`D-190`) |
| **K5** (Q12; `REP-003` Q7) | **Hạn lưu trữ luật định:** (A) giữ **vô hạn** cả artifact (`Accounting.ArtifactRetentionMonths = 0`) lẫn chi tiết ngày read-model (`Reporting:DetailRetentionMonths = 0`) · (B) **một** số (năm/tháng + điều khoản văn bản) áp cho **cả hai** Setting · (C) hai số khác nhau, artifact ≥ chi tiết ngày | **(A)** tới khi có văn bản — trung lập, 0 việc; `24` tháng **chỉ là đề xuất** (`D-182`/`D-196`), BA **không** đặt số | (B)/(C): cần `D-xx` mới thay `D-196`/`D-182` + BA sửa §11/§13 + `rep-003` §11 cùng PR; job vẫn dry-run mặc định. Artifact đã công bố là chứng từ bàn giao — **không** xoá sớm hơn hạn luật định | **KHÔNG** chặn xuất file, **không** chặn code; cần một câu trả lời (kể cả A) trước release (`D-182`) | Setting = `0`, job chỉ xoá tạm/mồ côi (`TC-32`) |
| **K6** (`D-492` (1)(c), `D-500`) | **Giá trị tiền của điểm** cho dòng `LoyaltyDiscount` của đơn `POST /redeem`: (A) tỉ lệ điểm→tiền là cột **có hiệu lực theo thời gian** trên `LoyProgramRules` + snapshot tiền additive trên lần tiêu · (B) ABP Setting theo tenant + snapshot tiền · (C) dùng hằng POS `1 điểm = 1.000 đ` (`TinhTienHoaDon.cs:32`) cho mọi kênh. Kèm: trần `MaxRedeemPercentOfOrder` có **bắt buộc** áp lúc go-live? (có/không) | **(A)** — cùng khuôn tham số rule có hiệu lực, snapshot lúc tiêu ⇒ không tính lại theo rule hiện hành (`D-166` (1)) | (A)/(B): migration additive ở `Loyalty` + sửa `LOY-001` SRS (M4). (C): đổi tỉ lệ = deploy; POS và đơn chung một tỉ lệ; lịch sử không tái lập nếu đổi hằng | release (`D-500` nợ chặn release) | POS dùng snapshot `RetailBill.PointsUsedAmount` (`RetailBill.cs:232`); đơn thiếu snapshot ⇒ `0011`, **cấm** tự quy đổi (§5.5) |
| **K7** (DoD) | **Kiểm bằng 1 kế toán thật:** (A) chủ dự án nhập thử **1 file mỗi scope** dùng lúc go-live vào phần mềm kế toán trên dữ liệu UAT, ghi biên bản (tên tệp + `FileHash` + kết quả nhập) · (B) chỉ mở bằng Excel và đối chiếu tổng · (C) thuê kế toán ngoài | **(A)** — chỉ (A) chứng minh được hồ sơ cột nhập được (§6.4 "chưa kiểm chứng") | (B): không phát hiện lệch cột/định dạng tới lúc nhập thật; (C): như (A) + chi phí (người quyết) | release (`implementation-plan.md:215`, §14.3) | `TC-10` đối chiếu tổng lệch 0 đồng chạy bằng máy |
| **K8** (`D-582` (3)) | **Chiết khấu cấp chứng từ có làm giảm giá tính thuế GTGT không?** (A) **không** — giữ VAT tính trên thành tiền dòng như nguồn (POS tính VAT **trước** chiết khấu hoá đơn, `TinhTienHoaDon.cs:147`) · (B) **có** — VAT phải tính lại sau chiết khấu chứng từ (đổi ở **nguồn** POS/Sales, không ở `ACC-001`) · (C) tuỳ loại chiết khấu (thương mại ghi trên hoá đơn / sau bán hàng) — kế toán nêu quy tắc | **Không khuyến nghị** — câu thuế, **chưa xác minh**; `ACC-001` **chép** VAT fact (BR-07), dòng giảm `TienThue = 0` | (B)/(C): sửa cách tính VAT ở `Pos`/`Sales` + `REP-001` + `D-xx` mới; `ACC-001` không đổi công thức (vẫn chép) | release (`reviewBefore = release`) | chép `VatAmount` fact; dòng giảm `TienThue = 0` |
| **K9** (`D-583` (3)) | **Ánh xạ Nợ/Có có cần chi tiết theo kênh/sàn** (vd tài khoản phải thu chi tiết theo sàn)? (A) **không** — kênh chỉ để đối soát, ánh xạ theo `SourceKind` (+ mức thuế) · (B) có — cần khoá ánh xạ `(SourceKind, ChannelCode)` | **(A)** — đúng §1 (*"thuế theo hàng hoá, không theo kênh"*, `XC-006`) và `D-583` (3); lọc theo sàn đã làm được bằng cột `KenhBan` | (B): `D-xx` mới + đổi khoá `AccAccountMappings` (migration additive) + `TC-40` (v) đổi kỳ vọng | release | kênh **không** vào ánh xạ (`TC-40` (v)) |

### 15.2 🚨 Sai lệch & nợ kỹ thuật phát hiện được khi viết tài liệu này

| # | Vấn đề | Bằng chứng | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** ✅ | Bản cũ khẳng định **hai** hàm sinh khoá lock **CÓ** chứa tiền tố `ecommerce:` — **kiểm lại 24/11/2026: SAI**, code **không** chứa tiền tố, đúng `XC-003` §5.4 hệ quả #2 | • `modules/Tax/eCommerce.Tax.Domain/TaxErrorCodes.cs:45-46` → `tax:classification:{tenantId}:{targetId}`<br>• `TaxErrorCodes.cs:49-50` → `tax:rate-schedule:{tenantId}`<br>• `src/eCommerce.Domain.Shared/eCommerceConsts.cs:990` → `inventory:{warehouseId}:{sku}`<br>• `KeyPrefix = "ecommerce:"` do ABP cấp tại `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:264`, ghép **không** dấu phân cách (`:256`) — đo lại 20/12/2026<br>• Quy tắc: `docs/features/cross-cutting/XC-003-khoa-phan-tan-quy-uoc.md:255-256`<br>• Test chặn tiền tố **đã có**: `test/eCommerce.Tests/DistributedLocking/LockKeyPrefixTests.cs:32,42,66` | ✅ **Đã đóng** (bản cũ đọc nhầm chuỗi, thêm một tiền tố không tồn tại) | Không phải sửa code. `ACC-001` vẫn **phải** sinh khoá dạng `accounting:…` (ADR-12) |
| **F2** | **Chưa có module `AccountingHub` và chưa có bất kỳ mã xuất file nào** — toàn bộ `ACC-001` là **viết mới** | `eCommerce.slnx:2-84` (15 module, **không** có `AccountingHub`); `grep Export/IRemoteStreamContent` trên `*.cs` = **0** | 🟠 Trung bình (đúng kế hoạch GĐ3) | ✅ Đã ghi rõ **phạm vi triển khai** ở §0 và §11 |
| **F3** | **0 gói Excel/CSV** trong `Directory.Packages.props` ⇒ **không thể** ghi `.xlsx` ở GĐ3 nếu không thêm gói | đo 24/11/2026: **64** `PackageVersion`, **0** `ClosedXML`/`EPPlus`/`CsvHelper`/`MiniExcel`/`OpenXml` | 🟠 Trung bình | ✅ Đã xử lý **trong thiết kế**: `D-188` chốt CSV GĐ3 + XLSX GĐ3.1 (4 điều kiện); §11 ghi rõ **1 dòng** `PackageVersion` khi mở XLSX |
| **F4** | **`OrderLine` CHƯA có snapshot thuế** (`TaxRate`, `TaxClassificationId`) — `XC-006` D3/BR-002 yêu cầu có | `modules/Sales/eCommerce.Sales.Domain/Order.cs:808-840` — `OrderLine` chỉ có `UnitPrice` (:834), `DiscountAmount` (:836), `TaxAmount` (:838); fact có `VatPercent` nullable (`FactSalesLine.cs:56`) — đo 20/12/2026 | 🔴 **Cao** — **chặn một phần** `Scope.Mau01PhanII` và mọi xuất liệu **theo mức thuế suất** | ⬜ **Chưa sửa** — thuộc `SAL-002` (GĐ1); kế thừa `rep-001:1139` (F2). `ACC-001` **phải chờ** |
| **F5** | **`REP-001` mới có một phần** ⇒ nguồn số liệu của `ACC-001` **chưa đủ**: có 4 bảng `Rpt*` + worker + (từ `WP-26`) `RepPeriodClose`, nhưng **thiếu** `IReportFactReader`, `RptChannelDailyPerformance`, `RptFactInvoiceLines`, cột `CostUnitAmount`/`CostMissing`, bảng chứng từ `RptFactSalesDocuments` (chiết khấu, tiền điểm, `ChannelCode` — `D-582`/`D-583`) | `modules/Reporting/eCommerce.Reporting.Domain/BangSuKien/FactSalesLine.cs:17` (không có cột giá vốn) · `BangTongHop/AggDailySales.cs:19,103` · `IReportAppService.cs:13-29` · `VanHanh/RepPeriodClose.cs:17` (có từ `WP-26`) · codegraph 20/12/2026: **0** `IReportFactReader`/`AccountingHub` | 🔴 **Cao** (chặn phụ thuộc) | ✅ Đã ghi ở §0/§14.4; phần thiếu thuộc **WP GĐ3 của Reporting** (`D-183`, `D-177`, `D-179`), `ACC-001` **không** tự bù |
| **F6** | **Registry metric hiện tại KHÔNG có metric nào cho xuất liệu** ⇒ khi xuất thất bại thì **không có gì cảnh báo** | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:223-298` — `All` **58** tên (đo 20/12/2026), **0** tên có tiền tố `accounting_` | 🟠 Trung bình–Cao | ✅ Đã đề xuất **4 metric mới** + **các việc phải làm** ở §13 |
| **F7** ✅ | Bản cũ: `TC-06` **chốt cứng số 12** ⇒ hai PR sửa cùng dòng test sẽ **CI đỏ** | `test/eCommerce.Tests/Observability/MetricsTests.cs` | 🟡 Thấp | ✅ **Đã đóng (24/11/2026):** test **đã bỏ** `Assert.Equal(12, …)`; rủi ro còn lại chỉ là quên thêm tên vào `All` hoặc quên tạo instrument (test đỏ — đúng chủ ý). §13: `All` 58 → **62** sau `ACC-001` (đo 20/12/2026) |
| **F8** | ~~Ràng buộc `EXCLUDE USING gist` chưa từng chạy thật~~ — **nay ĐÃ kiểm chứng** | `D-171`: migration `Add_Tax_Module.cs:118-130` + `PostgreSqlSchemaTests` **96/96 pass** trên `postgres:17-alpine`, lỗi `23P01` | ✅ **Đã đóng** | `ACC-001` dùng cùng khuôn; vẫn **bắt buộc** 4 ca đối chứng + mã hoá `Status` vào khoá (`D-171` (2)(3)) |
| **F9** | **Chưa có hạ tầng lưu file** ngoài đĩa container | `docker-compose.yml:6-40` — chỉ `postgres` + `redis`; **0** object storage | 🟡 Thấp–Trung bình | ✅ **Q4 đóng (`D-190`)**: GĐ3 lưu đĩa qua `IAccArtifactStore`, `RootPath` là Setting; `ObjectStorage=2` **giữ chỗ**, đổi sau không sửa mô hình |
| **F10** | **Chưa có cách xác minh định dạng Bravo/MISA** — không nhà cung cấp nào công bố spec | `docs/business-modules-proposal.md:94` — *"MISA/Bravo/Fast **không công bố spec .NET**; Bravo chính thức hỗ trợ **Excel/CSV**"* | 🟠 Trung bình | ✅ **Q2 đóng (`D-188`)**: **không** seed hồ sơ mang tên Bravo/MISA; §6.4 ghi rõ bảng cột là **mặc định của TA**; cột chi tiết chờ `R3-3` |

### 15.3 Giả định

| # | Giả định | Nếu SAI |
|---|---|---|
| 1 | **`REP-001` hoàn thành trước `ACC-001`** (cùng GĐ3) | `ACC-001` không có nguồn số liệu. **Cấm** vá bằng cách query bảng giao dịch (BR-01) — phải **chờ** hoặc **đổi giai đoạn** |
| 2 | **Kỳ đã chốt ⇒ số liệu không đổi nữa** | Nếu `REP-001` vẫn ghi được vào kỳ đã chốt thì **BR-05** (tất định) **sai** ⇒ file xuất lại **khác** lần trước ⇒ mất căn cứ giải trình |
| 3 | Mọi tiền là **VND** (`XC-001` Q4: đa tiền tệ **chưa hoạt động**, `XC-001-money-currency-lam-tron.md:479`) | Mọi phép tổng phải nhóm thêm theo `Currency`; `SUM` không nhóm ⇒ **cộng VND với USD** ⇒ số liệu vô nghĩa |
| 4 | **Múi giờ nghiệp vụ duy nhất** là `Asia/Ho_Chi_Minh` (kế thừa `rep-001:1152`) | `FactDate` lệch 1 ngày cho đơn gần nửa đêm ⇒ **sai kỳ thuế** |
| 5 | **File là kênh bàn giao duy nhất** ở GĐ3 (không có API cho Bravo/MISA) | Nếu kế toán **yêu cầu API ngay** ⇒ phải có spec chính thức (**chưa có**) ⇒ chặn GĐ3 |
| 6 | **Đĩa của app đủ chỗ** cho artifact đã công bố | Hết đĩa ⇒ run `ThatBai` + **không** xuất được; **không** tự xoá chứng từ để "chạy tiếp"; OPS xử lý hạ tầng (`D-190`) |
| 7 | Việc **kiểm tra bất biến tổng** (BR-08) bắt được **mọi** sai lệch số | Nếu sai lệch **bù trừ** nhau (một dòng +X, một dòng −X) thì tổng **vẫn khớp** ⇒ cần **thêm** kiểm tra ở mức dòng (kế thừa `rep-001:1156`, giả định #7) |
| 8 | Thời gian lưu artifact **theo quy định luật kế toán** | `D-196`: mặc định **không xoá** (`Accounting.ArtifactRetentionMonths = 0`); `24` tháng chỉ là **đề xuất** (`D-182`). Nếu xoá sớm ⇒ **không** giải trình được; bật xoá cần kết luận `Q12` + `D-xx` mới |
| 9 | Read-model có **giá vốn** cho mọi dòng bán | GĐ3 **không** xuất dòng giá vốn nên không phụ thuộc (`D-195`); mở lại mới áp: thiếu (`CostMissing = true`) ⇒ ô **rỗng** + cờ, **cấm `0`** (`D-177`) |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| `v0.1` | 13/10/2026 | *(điền)* | Bản nháp đầu — lập **hiện trạng từ code thật** (**0** module `AccountingHub`, **0** app service export, **0** gói Excel/CSV trong `Directory.Packages.props`); chốt **14 ADR**; xác định **nguồn số liệu duy nhất** = read-model `IReportFactReader` của `REP-001` và **điều kiện tiên quyết** = kỳ `DaChot`; ghi **BLOCKER** định dạng HTKK/eTax (kế toán đã chọn phương án A nhưng **chưa có file mẫu** — `XC-006-phieu-hoi-ke-toan.md:94`); phát hiện **F1** (2 hàm sinh khoá lock chứa tiền tố `ecommerce:` ⇒ **tiền tố đôi**, trái `XC-003` §5.4) và **F7** (tương tác sửa `TC-06` giữa `REP-001` và `ACC-001` ⇒ con số đúng là **20**) |
| `v0.2` | 24/11/2026 | BA (phiên N59, WP-14) | Đối chiếu **`D-183`/`D-186`/`D-177`/`D-181`/`D-179`/`D-166`/`D-171`/`D-31`/`D-47`/`D-03`**: chốt ranh giới `ACC-001` ↔ Reporting (hợp đồng chỉ đọc `IReportFactReader` in-process, **0** endpoint/permission mới) và **chỉ tiêu thụ** giá vốn (chủ = Pricing); cập nhật **hiện trạng thật**; sửa `SoLuong` → `numeric(18,3)`; thêm **BR-15/16**, lỗi `0011`, **TC-23/24**; đóng **Q7/Q8/F8**, thêm **Q11/Q12** |
| `v0.3` | 24/11/2026 | BA (phiên N59, WP-14 lượt 2) | Áp **`D-187`…`D-196`**: Q1/Q2/Q3/Q4/Q5/Q6/Q9/Q10/Q11 đóng (Q12 giữ `Open`, `D-196` chỉ chốt mặc định không xoá); ánh xạ tài khoản là **chuỗi tự do** `varchar(32)`, chỉ `Approved` hiệu lực, `LegalBasisNote` bắt buộc (`0012`); GĐ3 = **CSV cấu hình được**, seed **1** hồ sơ `csv-generic`, **0** gói, XLSX/HTKK fail-closed (`0013`); lưu đĩa qua `IAccArtifactStore`; PII mặc định **0**, chỉ `HoaDon` + permission `BuyerPii`; tải = đúng byte + audit `[ACC-DOWNLOAD]`; GĐ3 **0** dòng giá vốn; thêm **BR-17**, `TC-25`…`TC-33` |
| `v0.4` | 24/11/2026 | BA (phiên N59, WP-14 lượt 3) | Sửa **6 P2** theo `docs/reviews/ACC-001-docreview.md`: baseline metric **16** (bỏ "chốt cứng 12"/"sửa TC-06", số học 20 → **24**); **F1 đóng** — khoá lock **không** có tiền tố `ecommerce:`; `TongThanhToan` = **(thành tiền − chiết khấu) + thuế** (BR-08/§8.1 #3); thêm `CancelReason`/`SupersedeReason` + CHECK độ dài; cột `TienTe` ra khỏi bộ 18 cột (`D-195`); thêm cạnh `DangTao → DaHuy` + **BR-18**/`TC-34` |
| `v0.5` | 20/12/2026 | BA (phiên N273, `T-34`, `D-561`) | Thêm **§15.1a** bảng câu hỏi kế toán `K1`–`K7` (`R3-3`/`R3-8`); đối chiếu `D-492`/`D-500`/`D-538`/`D-567`/`D-570`/`D-572`/`D-574`/`D-575`/`D-577` + as-built `WP-26` (`RepPeriodClose` đã có; bỏ `ReportingRunPublishedEto`; trạng thái kỳ đọc qua hợp đồng; §6.4 nguồn cột = `RptFactSalesLine`); mở **Q13–Q16**; đóng 5 P3 docreview (#2 số dòng Host, #3 `Order.cs`, #4 một nhóm permission, #5 UNIQUE artifact §5.3, #6 định nghĩa `TotalNet`); metric 16 → 58; thêm `TC-35`, mở rộng `TC-24`. **Không** đổi trạng thái duyệt (đỏ cứng) |
| `v0.6` | 20/12/2026 | BA (phiên N273, `T-34`) | Áp **`D-581`** (Q14 `Closed`: `GetPeriodAsync`, BR-02 phủ trọn một kỳ, E6/§8.2 #5 bộ ba so lại trước `DaTao` + trong `PublishAsync`), **`D-582`** (Q15 `Closed`: `RptFactSalesDocuments` + `GetSalesDocumentsAsync`, dòng giảm `Discount`/`LoyaltyDiscount` không phân bổ, §6.4 cột 10 chép `LineAmount + LineDiscount`, đối chiếu tách theo `SourceKind`, `TotalNet = RevenueNet − Σ LoyaltyDiscount`, `0011` khi tiền điểm `NULL`), **`D-583`** (Q16 `Closed`: `ChannelCode` trên bảng chứng từ, bảng nguồn `KenhBan`), **`D-584`** (Q13 `Closed`: `DateFormat` + ngữ pháp đóng + mã `0014` + in `InvariantCulture`); thêm `K8`, `K9`; `TC-36`…`TC-41`, mở rộng `TC-03`/`TC-10`/`TC-34`. Kèm: `rep-001` (bảng `RptFactSalesDocuments`, §7.3 hai câu), `rep-002` §6.3 một câu ghi chú, `rep-003` `TC-35` một dòng. **Không** đổi trạng thái duyệt |
| `v0.7` | 21/12/2026 | BA (phiên N274, `T-34`) | Sửa theo `docs/reviews/ACC-001-docreview.md` vòng 1 (1 P1 + 6 P2 + 7 P3): **hai thang** — sổ chép nguyên để đối chiếu BR-08, làm tròn chỉ khi in (BR-07/BR-08/ADR-09/§5.2/§8.1 #1/`TC-02`/`TC-10`/`TC-39`); `TienThue`/`ThueSuat` **chép** fact; ghi `DaHuy`/`ThatBai` ở UoW `requiresNew` rồi mới ném + tác nhân hệ thống (§3); cột `PeriodId`/`PeriodClosedAtUtc`/`PeriodSnapshotHash` + CHECK, `WarningsJson`; API + permission `Profile.Manage` + mã `0015` + `TC-42`; `ShippingFee` chưa có nguồn; `0014` ở guard `KiemTra`; §4.1 thêm hai bước; `GetMappingsAsync`; số dòng DbContext. Mở **Q17** (đường đọc `RevenueNet`). Kèm `rep-001` §5.2.7 `TC-24` → `TC-26`. **Không** đổi trạng thái duyệt |
| `v0.8` | 21/12/2026 | BA (phiên N274, `T-34`) | Áp **`D-585`** (Q17 `Closed`): §6.1 method thứ 7 `GetDailySalesAsync` + `record DailySalesFact`; hiện trạng §0 "7 method"; BR-08 (i)/§8.1 #1 nguồn `RevenueNet` = `GetDailySalesAsync`, so theo ô `(BusinessDate, Nguon)`, ô thiếu = 0; `TC-10` thêm ca (a)/(b) trong cùng ID (vẫn **42** TC); `TC-39` (i) ghi nguồn; DoR Q17 `[x]`. Kèm `rep-001` §7.3 một câu (`v0.6`). **Không** đổi trạng thái duyệt |
| `v0.9` | 21/12/2026 | BA (phiên N274, `T-34`) | Áp **`D-586`** (đối chiếu trên **sổ**, `Total*` = Σ số in không đối chiếu, chênh làm tròn in không `0006`/cảnh báo): BR-08, ADR-08/ADR-09, §5.2, §6.1, §6.3, §6.4, §8.1 #1, `TC-02`/`TC-10`, Q15, đối chiếu. Sửa theo `docs/reviews/ACC-001-docreview.md` vòng 2: **P1 #1** UNIQUE một phần cho run sống + khoá supersede riêng (Q18); **P2 #2** dòng `TuChoi` ở UoW `requiresNew` (Q19); **P2 #3** mọi kiểm dữ liệu ở `KiemTra` trước `DangTao`, §4.1 vẽ lại (Q20); 7 P3 (ADR-09 bỏ `ToMinorUnits`, `GetDailySalesAsync` trong §4.1, DoD NFR, NFR-11/12 ở §1, §8.2 #5, K2, ETO `ThatBai`). Mở rộng `TC-08`/`TC-12`/`TC-15`/`TC-24`/`TC-26`/`TC-33` trong cùng ID (vẫn **42** TC). **Không** đổi trạng thái duyệt |
| `v0.10` | 21/12/2026 | BA (phiên N274, `T-34`) | Áp **`D-587`** (Q18 `Closed`: filter `NOT IN` loại trừ, enum mới giữ khoá; `ExportRunDto.SupersededByRunId` tính khi đọc; `23505` đúng tên ⇒ đọc lại ở UoW `requiresNew`, tên khác ném tiếp; supersede lần 2 không ghi đè lý do), **`D-588`** (Q19 `Closed`: dòng `TuChoi` khi còn giữ khoá, lỗi ghi không nuốt, chặn trước `KiemTra` 0 dòng), **`D-589`** (Q20 `Closed`: §1 bước 4 sửa "dùng lại số liệu đã đọc ở `KiemTra`", thứ tự kiểm, bất biến sau `DangTao`, run kẹt `DangTao` = huỷ tay). `TC-12` thêm (ix)/(x), `TC-15` thêm ca `0001`, `TC-33` thêm vế gọi lại — cùng ID, vẫn **42** TC; §12 thêm 2 dòng. **Không** đổi trạng thái duyệt |

---

## Đối chiếu mô hình Nhanh (24/11/2026 · bổ sung 20/12/2026 · 21/12/2026)

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (file:dòng) / kế hoạch |
|---|---|---|---|
| `D-183` | §6.1: hợp đồng riêng `IAccountingFactSource` "do REP-001 cấp"; §5.5 gọi `GetSalesAsync` | §0/§6.1: `IReportFactReader` khai ở `modules/Reporting/eCommerce.Reporting.Application.Contracts`, cài trên `Rpt*`, in-process, **0** endpoint/permission mới; §5.5 dùng `GetSalesLinesAsync` và **cấm** `IRepository<Rpt*>`/`Reporting.Domain` | `IReportAppService.cs:13-29` (chỉ **5** method tổng hợp); `IReportFactReader` **chưa có** — kế hoạch WP GĐ3 của Reporting |
| `D-186` | §0: chỉ nói "không thuộc phạm vi", không nói ai sở hữu giá vốn | §0/ADR-15/§5.5: chủ = **Pricing/`PRC-001`**, **chỉ** Pricing ghi `PrcCostPrices`; `ACC-001` chỉ tiêu thụ, **cấm** ghi ngược | `CostPrice.cs:36,68,114,121`; `IPriceAppServices.cs:42,49,51` (**2** method đọc; method mở rộng additive **chưa có** — kế hoạch) |
| `D-177` | §5.5/§6.4: không có khái niệm giá vốn thiếu; không nói nguồn giá vốn | §0/§5.5/§6.4/§8.1: `CostUnitAmount`/`CostMissing`; thiếu ⇒ **`NULL`** + cờ, **cấm `0`** | `FactSalesLine.cs:17-61` **chưa có** cột giá vốn — kế hoạch bổ sung fact |
| `D-179` | §5.5: phí sàn đọc `Order.ChannelFeeAmount`; không phân biệt thực tế/dự kiến | §5.5/§6.3/§12: `ChannelFeeEstimatedAmount` + `ChannelFeeActualAmount` **luôn `NULL`** + `SettlementPending`; hồ sơ yêu cầu phí thực tế ⇒ `0011` | `grep` toàn repo: **0** `RptChannelDailyPerformance`/`ChannelFeeActualAmount` — kế hoạch |
| `D-181` | Không nhắc lãi gộp | §0: lãi gộp **chỉ** đọc `GrossMargin1Amount`/`GrossMargin2Amount`, **không** tính lại; **không** phải số liệu kế toán ⇒ không xuất | Kế hoạch `REP-002` (chưa có cột) |
| `D-166` | §5.5: điểm thưởng còn `Open`, "kế toán phải xác nhận" | §5.5/§15.1 Q8: **giảm trừ doanh thu**, **dòng giảm riêng** `LoyaltyDiscount`, **cấm** cộng trùng, không seed ánh xạ | Kế hoạch (read-model chưa có dòng điểm) |
| `D-171` | §5.3/F8: `EXCLUDE USING gist` "chưa từng chạy thật" | §5.3/F8: **đã chạy thật** trên PG17 (96/96); vẫn cần mã hoá `Status` vào khoá + 4 ca đối chứng | `Migrations/20261013012648_Add_Tax_Module.cs:118-130`; `PostgreSqlSchemaTests` 96/96 |
| `D-31` | §6.4: cột `SoLuong` kiểu `int` | §6.4: `numeric(18,3)` | `RptFactSalesLine.Quantity` kiểu `decimal` (`FactSalesLine.cs:47`) |
| `D-47`/`D-48` | §5.5: định nghĩa doanh thu không nêu | §5.5: `Σ thành tiền dòng − chiết khấu chứng từ`, VAT **tách**, loại chứng từ huỷ | `ReportingConsts.cs:13`; `AggDailySales.cs:15-17,39-40` |
| `D-03` | Không nhắc giới hạn sổ cái kép | §0: GĐ3 **không** bút toán kép — chỉ công nợ + xuất file | Kế hoạch (GĐ4) |
| `D-187` | §5.2/§11/Q1: tài khoản "ví dụ `131`/`511`"; chưa nói chỉ `Approved` | §5.2/§11/BR-09/Q1: **chuỗi tự do** `varchar(32)` (trim + ≤ 32), chỉ `Approved`, thiếu ⇒ `0003` + **0 file**, `LegalBasisNote` bắt buộc (`0012`) | `AccAccountMappings` **chưa có** (codegraph 24/11) — kế hoạch |
| `D-188` | §5.1/§6.4: `csv-generic` dấu `,` + thập phân `.`; bravo/misa ghi "GĐ3" | §5.1/§6.4/§11: seed **1** `csv-generic` (`;` · `,` · UTF-8 BOM · CRLF), **0** gói, `Xlsx` fail-closed `0013` | `Directory.Packages.props`: 64 `PackageVersion`, **0** gói Excel/CSV — đo 24/11 |
| `D-189` | ADR-04: chặn HTKK nhưng **chưa có mã lỗi** | ADR-04/§5.1/§6.3: chọn `htkk-mau01` ⇒ `0013`, **0** artifact; UI không hứa | Kế hoạch |
| `D-190` | §5.2/Q4/§11: "xem Q4", chưa có cổng/root/job | §5.2/§6.1/§11: `Disk(0)` qua `IAccArtifactStore`, `RootPath` Setting, `.tmp` + `File.Move`, `StorageKey` tương đối | `IAccArtifactStore` **chưa có** (codegraph 24/11) — kế hoạch |
| `D-191` | §5.4/BR-14: trích `XC-005` BR-005 + `XC-004` BR-014 | §5.4/BR-14/§9: mặc định **0 PII**, chỉ `HoaDon` + permission `BuyerPii` + `ContainsBuyerPii`; căn cứ P7 + `R3-5` | Kế hoạch |
| `D-192` | Q6 `Open`; chưa có audit tải | §6.2/§7.3/BR-05: **không** mã hoá/ZIP, tải **đúng byte**, audit `[ACC-DOWNLOAD]` | Kế hoạch |
| `D-193` | §5.5: nguồn `NotificationCostLedger`, Q9 `Open` | §5.5/Q9: **chi phí kỳ**, giữ 8 cột, cấm join bảng đơn, **0** dòng thuế mua vào | `not-002` §8.3 giữ nguyên — kế hoạch |
| `D-194` | §1 E3/Q10: ngưỡng `Open`, trích `rep-001:939` | §1/§6.3/§12/Q10: Setting `Reporting:StaleSeconds` (900 s), fail-closed `0004`; trích `rep-001:803` | `IsStale` **chưa có** — kế hoạch |
| `D-195` | §5.5: "đề xuất `CostPrice` … chờ Q11" | §5.5/§6.4/TC-23: GĐ3 **0** dòng giá vốn, 18 cột, 0 cột `CostMissing`; mở lại = `D-xx` mới | `FactSalesLine.cs:17-61` chưa có cột giá vốn — kế hoạch |
| `D-196` | §11/§15.3 #8: "dọn tay (xem Q4)", hạn lưu = Q12 | §11/§12/Q12: Setting `Accounting.ArtifactRetentionMonths = 0` = **TẮT**; job chỉ tạm/mồ côi; `24` tháng là đề xuất | Kế hoạch |
| `D-18` (20/12) | §6.4 cột 4–11 lấy `Order.*`/`OrderLine.*` (đường dẫn `Order.cs` sai) | §6.4: nguồn = `RptFactSalesLine.*`; `SoDonHang` = số đơn **hoặc** số hoá đơn POS (`Nguon`) | `FactSalesLine.cs:25-61`; `Order.cs:808-840` |
| `D-575` (20/12) | §7.2 tiêu thụ `ReportingRunPublishedEto` | §7.2: bỏ — `REP-003` v0.8 không phát ETO (vòng đời publish bỏ) | `rep-003` §7.2 |
| `D-567`/`D-572`/`D-577` (20/12) | ADR-05 chỉ nói "kỳ chốt đứng yên"; §4.1 đọc `RepPeriodClose` trực tiếp; quyền mở kỳ `eCommerce.Reporting.PeriodReopen` | ADR-05: sự kiện muộn dời sang kỳ mở theo `ClosedAtUtc`; §4.1/BR-01: trạng thái kỳ qua `IReportFactReader.GetPeriodAsync` (`D-581`); quyền đúng `eCommerce.Reports.PeriodReopen` | `RepPeriodClose.cs:17-140`; `eCommerceConsts.cs:358`; `TongHopBaoCaoService.cs:464-478` |
| `D-570`/`D-574` (20/12) | `TotalNet` chưa định nghĩa; chiết khấu chứng từ coi như có trên dòng | §5.2/BR-08: `TotalNet = Σ(ThanhTienChuaThue − ChietKhau)`; đối chiếu tách `Σ(Revenue + Discount) = RevenueNet`, net **sổ** = `RevenueNet − Σ LoyaltyDiscount` (`D-586`); số cấp chứng từ = dòng giảm riêng, không phân bổ (`D-582`) | `AggDailySales.cs:35-40` (`DocumentDiscountTotal` chỉ ở bảng ngày) |
| `D-538` (20/12) | §7.2 khoá chống trùng `ShipmentDeliveredEto` = "cờ xác nhận"; không nêu đường bắt kịp | §7.2: khoá `ShipmentId` + `ConfirmedAtUtc`; đường bắt kịp = đối chiếu/rebuild `REP-001` | Kế hoạch |
| `D-492`/`D-500` (20/12) | §5.5 `LoyaltyDiscount` không nói giá trị tiền | §5.5/§15.1a K6: POS dùng `PointsUsedAmount`; đơn thiếu snapshot ⇒ `0011`; tỉ lệ = câu kế toán | `RetailBill.cs:232`; `TinhTienHoaDon.cs:32` |
| `D-581` (v0.6) | §6.1 `GetPeriodAsync` "đề xuất, chờ Q14"; E6 "phát hiện khi ghi" | §6.1/BR-02/E6/§8.2 #5: method thứ 5, kỳ phủ trọn hoặc `null` ⇒ `0002`; bộ ba so lại trước `DaTao` + trong `PublishAsync` ⇒ `0005` | Kế hoạch — `ReportAdminAppService.cs:24` (lý do loại (b)); `RepPeriodClose.cs:100-140` |
| `D-582` (v0.6) | §5.2 `TotalNet = RevenueNet`; chiết khấu chứng từ chờ Q15 | §5.2/§5.5/§6.1/§6.4/BR-08/§12: dòng giảm riêng, nguồn `RptFactSalesDocuments`; net **sổ** = `RevenueNet − Σ LoyaltyDiscount` (`D-586`) | `AnhXaNguonBanHang.cs:37-46,76-85` (`RevenueNet` gộp điểm); bảng/method — kế hoạch |
| `D-583` (v0.6) | §6.4 cột 5 rỗng chờ Q16 | §5.5 bảng nguồn `KenhBan`, §6.4 cột 5: `ChannelCode` chứng từ / `BanLe` / kênh ô phí | `FactSalesLine.cs:28,30` (0 cột kênh); `Order.cs:19`; cột mới — kế hoạch |
| `D-584` (v0.6) | §6.4 cột 2 `dd/MM/yyyy` cố định | §5.2 `DateFormat` + ngữ pháp + `0014`; §6.4 quy tắc #9 `InvariantCulture`; §11 seed | Kế hoạch (0 symbol `AccExportProfile`) |
| `D-188` (2) ↔ `D-582` (2)(3) (v0.7) | BR-07 làm tròn từng dòng `MoneyDecimals = 0` nhưng BR-08 so tổng đó với read-model 2 chữ số ⇒ `0006` oan | BR-08/ADR-09/§5.2/§8.1 #1: `D-586` làm rõ `D-582` (3)(iii) + hệ quả: so trên **sổ**; `Total*` = Σ số **in** (`D-188` (2)), không đối chiếu | `TinhTienHoaDon.cs:105`, `AnhXaNguonBanHang.cs:116-119` (2 chữ số); `TinhTienHoaDon.cs:84` (không làm tròn) |
| `D-582` (3)(iii) (v0.7) | §6.4 cột 13–14: thuế **tính** từ `TaxRateSchedules.Rate` | §6.4: **chép** `VatAmount`/`VatPercent` fact; dòng `DonHang` `ThueSuat` rỗng | `FactSalesLine.cs:56,58`; `AnhXaNguonBanHang.cs:101` |
| `D-581` (3) (v0.7) | E6/§8.2 #5 "chụp bộ ba vào run" nhưng §5.2 không có cột; "huỷ + ném" cùng UoW | §5.2/§5.3: 3 cột + CHECK; §3: `DaHuy`/`ThatBai` ở UoW `requiresNew` rồi ném, tác nhân hệ thống | `RepPeriodClose.cs:33,142-158`; `AddressNormalizationAppService.cs:329,372` |
| `D-188` (3) / `D-584` (1) (v0.7) | Không có đường tạo/sửa `AccExportProfiles` | §6.1/§6.2/§9: `CreateProfileAsync`/`UpdateProfileAsync`, `Profile.Manage` (10 permission), `0015`, `TC-42` | Kế hoạch |
| `D-574` / `D-583` (2) (v0.7) | §5.5 `ShippingFee` "như `Revenue`"; cảnh báo kênh không có nơi lưu | §5.5: `ShippingFee` chưa có nguồn ⇒ `0011`; §5.2 `WarningsJson` | `AnhXaNguonBanHang.cs:68-120` (0 `ShippingTotal`) |
| `D-585` (v0.8) | §6.1 khối "⬜ Q17"; BR-08 (i)/§8.1 #1 "đường đọc ⬜ Q17" | §6.1 method 7 `GetDailySalesAsync` + `DailySalesFact`; BR-08 (i)/§8.1 #1 so theo ô `(BusinessDate, Nguon)`, ô thiếu = 0; `TC-10` ca (a)/(b) | `AggDailySales.cs:19-44` (đủ 5 trường, 0 migration); method — kế hoạch `WP-34` |
| `D-586` (v0.9) | BR-08/ADR-09/§5.2/Q15/đối chiếu: "`TotalNet = RevenueNet − Σ LoyaltyDiscount`", "(đọc hai dòng `D-xx` cùng đúng)" | BR-08, ADR-08/09, §5.2, §6.1, §6.3, §6.4, §8.1 #1, `TC-02`/`TC-10`: net **sổ**, (iii) trên sổ, `Total*` không đối chiếu, chênh in không `0006`/cảnh báo | `TinhTienHoaDon.cs:105`, `AnhXaNguonBanHang.cs:112-120` (2 chữ số); 0 cột/code mới |
| `D-587` (v0.10) | Q18 `Open` "tạm áp (a)"; filter chưa nói dạng loại trừ; gọi lại sau supersede trả run gốc không báo; đọc lại sau `23505` không nói UoW | §1/§3/§5.2/§5.3/§6.1/§7.4/§8.1 #4/§8.2 #1/§11/§12: `NOT IN` (enum mới giữ khoá), `SupersededByRunId` tính khi đọc, đọc lại ở UoW `requiresNew`, `23505` tên khác ném tiếp; `TC-12` (ix)/(x) | Khuôn `UnitMappingImport.cs:18-19`, `AddressDbContextModelCreatingExtensions.cs:347-351`, `AddressNormalizationAppService.cs:316-329,380-395`; `AccExportRuns` — kế hoạch `WP-34` |
| `D-588` (v0.10) | Q19 `Open`; không nói ghi `TuChoi` khi còn giữ khoá hay lỗi ghi thì sao | §3/§5.2/NFR-09/§8.1 #9/§12/§13: ghi trong khoá, lỗi ghi không nuốt, chặn trước `KiemTra` 0 dòng; `TC-15` thêm ca `0001` | `AddressNormalizationAppService.cs:363-378` (`GhiLoTuChoiAsync`); kế hoạch |
| `D-589` (v0.10) | §1 bước 4 "đọc số liệu qua `IReportFactReader`" mâu thuẫn bước 2; Q20 `Open` | §1 bước 2/4, §3 (+ bất biến sau `DangTao`), §4.1, §6.1, §8.2 #4, §12: thứ tự kiểm, đọc một lần dùng lại, run kẹt `DangTao` = huỷ tay | Kế hoạch (`IReportFactReader` 0 symbol) |

Đã đối chiếu `D-03`, `D-18`, `D-31`, `D-47`, `D-48`, `D-166`, `D-171`, `D-177`, `D-179`, `D-181`, `D-183`, `D-186`, `D-187`…`D-196`, `D-492`, `D-500`, `D-538`, `D-566`…`D-589` (20–21/12/2026; `D-566`/`D-569`/`D-571`/`D-573`/`D-576`/`D-578`…`D-580` là nội bộ Reporting — `ACC-001` không xuất giá vốn/lãi gộp, `D-195`) — chỗ lệch còn lại thuộc phần **kế hoạch** (Q13–Q16 đã đóng bằng `D-581`…`D-584`; **Q17** — đường đọc `RevenueNet` — đóng bằng `D-585`, 21/12/2026; **Q18–Q20** (DOCREV vòng 2) đóng bằng `D-587`…`D-589`, v0.10).

> ↻ **Lượt 3 (24/11/2026):** ngoài các dòng `D-xx` trên, đã đối chiếu **code thật** cho 6 điểm P2 (metric 16 · khoá lock không tiền tố · công thức `TongThanhToan` · cột lý do huỷ/thay thế · cột `TienTe` · cạnh `DangTao→DaHuy`) — chi tiết `docs/reviews/ACC-001-docreview.md`.

# `REP-001` — Read-model và job tổng hợp

| Thuộc tính | Nội dung |
|---|---|
| **Mã** | `REP-001` |
| **Module** | **Reporting** (module mới — `modules/Reporting/…`) |
| **Giai đoạn** | **GĐ3 — Điều hành** (xem `docs/implementation-plan.md:114` và `:213`) |
| **Ưu tiên** | **Must have** — là **nền** của `REP-002`, `REP-003`, `ACC-001` |
| **Trạng thái** | 🟡 `Draft` — chờ review |
| **Người viết / người review** | *(điền)* / **Kiến trúc trưởng + Kế toán** |
| **Phiên bản / ngày** | `v0.12 — 29/12/2026`: chỉ ghi lại trạng thái ký, không đổi yêu cầu. **Người đã ký `v0.8` (`D-735`) và `v0.9`–`v0.11` (`D-732`) ngày 29/12/2026** ([biên bản](../../bien-ban-duyet-gd3-3-wp33-2026-12-29.md)); trước release còn phải trả nợ `D-578` (5). `v0.11 — 28/12/2026`: khớp `REP-003-arch` §4 (tên `LuotMatChu`, cột `AttemptNo`, `resume` khi có lượt khác). `v0.10 — 28/12/2026`: §3.1 thêm luật kết thúc lượt `Running` chết và luật chỉ `Rebuild` chạy tiếp được (`D-719`, TẠM CHỐT; code ở `WP-33`). `v0.9 — 28/12/2026`: chặn chốt kỳ chưa kết thúc (`D-712`, TẠM CHỐT), khoảng tự động gồm ngày của mốc (`D-711`). `v0.8 — 26/12/2026`: thêm mã `0021` (`D-705`) vào `v0.7`, bản đã ký ngày 26/12/2026 (gồm v0.5, v0.6 — [biên bản 26/12/2026](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)); §15.4 |
| **Tài liệu liên quan** | `XC-001` (Money/làm tròn) · `XC-002` (outbox/inbox, ETO, `AggregateVersion`) · `XC-003` (khoá phân tán) · `XC-005` (log/metric) · `XC-006` (thuế GTGT, Mẫu 01) · `REP-002` · `REP-003` · `ACC-001` · `INV-001` (ledger append-only) · `SHP-002/003/004` (nguồn dữ liệu COD — có cảnh báo bảo mật) · `docs/implementation-plan.md` · `docs/structure-and-techstack.md` |

---

## 0. Tóm tắt & quyết định thiết kế

**Tóm tắt:** `REP-001` dựng **read-model riêng** cho Reporting và **job tổng hợp** nuôi nó, để **mọi báo cáo đọc trên bảng tổng hợp** thay vì
query nặng trên **DB giao dịch**. Tài liệu này chốt: mô hình dữ liệu (bảng fact + watermark + nhật ký chạy), cơ chế cập nhật
(**batch thay thế theo `(ngày, nguồn)`** — job đọc thẳng bảng nguồn theo cửa sổ ngày, **không** tiêu thụ ETO; D-47), hợp đồng API, khoá phân tán,
idempotency, và cách phát hiện **lệch số** thay vì để nó im lặng.

**Vì sao phải có tài liệu này (yêu cầu đã chốt ở kế hoạch):**

| Nguồn | Yêu cầu nguyên văn |
|---|---|
| `docs/implementation-plan.md:436` | `REP-001` — Read-model & job tổng hợp (**không query nặng trên DB giao dịch**) |
| `docs/implementation-plan.md:213` | Reporting: read-model riêng (bảng tổng hợp cập nhật bằng event/job) … **Không** báo cáo nào query trực tiếp trên bảng giao dịch; có test số liệu khớp với dữ liệu gốc |
| `docs/structure-and-techstack.md:79` | `Reporting/  C1  read-model báo cáo (không query nặng trên DB giao dịch)  (P3)` |
| `docs/features/cross-cutting/XC-006-phan-loai-thue-gtgt.md:689` | Q7: **CÓ** báo cáo **đối chiếu phân loại ↔ doanh thu theo SKU** ⇒ **giao cho module `REP-*`** |

**Hiện trạng thật của code (đã kiểm bằng đồ thị + `read`, đối chiếu 24/11/2026 — không viết theo trí nhớ):**

| Hạng mục | Hiện trạng | Bằng chứng (`file:dòng`) |
|---|---|---|
| Module `Reporting` | ✅ **đã có** (`WP-08`) — 4 project `.Domain`/`.EntityFrameworkCore`/`.Application`/`.Application.Contracts` | `modules/Reporting/…` |
| Bảng read-model | ✅ **8 bảng `Rpt*`** đã tạo bằng migration | `src/eCommerce.EntityFrameworkCore/Migrations/20261104033300_Wp08_BaoCao_Reporting.cs` |
| `DbSet` cho entity read-model | ✅ đủ 8 `DbSet` trên DbContext hợp nhất (D13) | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:260-274` |
| Job tổng hợp + mốc | ✅ `TongHopBaoCaoService` chạy theo **mốc mỗi nguồn**, **thay thế** theo `(ngày, nguồn)` | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:108-245` |
| Hàm thuần định nghĩa tiền | ✅ `TongHopDoanhThu.TinhDoanhThuChungTu` = `Σ thành tiền dòng − chiết khấu chứng từ` (D-48) | `modules/Reporting/eCommerce.Reporting.Domain/BaoCao/TongHopDoanhThu.cs:72-100` |
| Mapping nguồn (POS + đơn) | ✅ `AnhXaNguonBanHang` — POS `RetailBillLine`, đơn `OrderLine` (loại VAT khỏi thành tiền dòng) | `modules/Reporting/eCommerce.Reporting.Application/AnhXaNguonBanHang.cs:29-120` |
| API báo cáo | ✅ `ReportAppService` — `/api/v1/reports/**`, quyền `eCommerce.Reports` | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:10,26` |
| Mã lỗi | ✅ `eCommerce:Reports:0001…0017` (thêm `0010–0017` cho vận hành — `WP-26`) | `modules/Reporting/eCommerce.Reporting.Domain/ReportingErrorCodes.cs:14-66` |
| Entity nguồn thô | ✅ `Order`/`OrderLine`, `RetailBill`/`RetailBillLine`, `InventoryItem` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:808`, `modules/Pos/eCommerce.Pos.Domain/RetailBill.cs:400` |
| Snapshot thuế trên dòng đơn | ⚠️ `OrderLine` có `TaxAmount`; **chưa có** `TaxRate`/`TaxClassificationId` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:832-840` |
| Giá vốn | ✅ entity `Pricing.CostPrice` **đã có** (PRC-001) + `DbSet`; **nhưng** bảng fact **chưa có cột giá vốn** | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:128`, `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs` |
| Metric cho projection | ✅ `All` hiện **30** metric (`WP-22` để lại **26** + `WP-26` thêm **4** `reporting_*`) | `shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs:115-171` |

⇒ 🔴 **Hệ quả:** phần **lõi** (bảng fact + tổng hợp + mốc + API đọc) **đã có** — mô tả **as-built** ở §5–§6.
Phần **vận hành GĐ3** (rebuild/backfill có audit, chốt kỳ, đối chiếu lộ lệch, metric projection) **đã có trong code ở `WP-26` (`W26-2`)** — mô tả **as-built** ở §3.1/§3.3/§5.2.4–§5.2.6/§6.2/§7.3/§8.2/§9/§11–§13; phần **chưa** hiện thực ghi rõ "kế hoạch" tại chỗ.

**Phạm vi:**
- ✅ **(đã có)** **Mô hình read-model** 8 bảng `Rpt*`: dòng sự kiện **grain = dòng chứng từ nguồn**, tổng hợp theo `(ngày, nguồn)`, mốc mỗi nguồn, ảnh tồn kho, 4 bảng chiều (D-47).
- ✅ **(đã có)** **Job tổng hợp theo mốc**: đọc nguồn theo cửa sổ ngày, **thay thế** toàn bộ dòng của ngày đó (`DELETE` + `INSERT` trong một lượt), tính lại bằng **hàm thuần** chung (D-47/D-48).
- ✅ **(đã có)** **Hợp đồng API đọc** (`IReportAppService` + `ReportAppService`) cho FE / `REP-002`/`REP-003`/`ACC-001`.
- ✅ **(đã có)** **Khoá phân tán `report:tong-hop`**, idempotency theo unique index, mốc chỉ tiến, cách ly tenant, phân quyền, test.
- ✅ **(đã có — `WP-26`/`W26-2`)** **Rebuild/backfill có checkpoint + audit** (`RepRunLogs`, worker nền) và **chốt kỳ** (`RepPeriodCloses`, khoảng ngày tường minh).
- ✅ **(đã có — `WP-26`/`W26-2`)** **Đối chiếu lộ lệch** (`RepConsistencyChecks`) — biến lỗi im lặng thành **dữ liệu quan sát được**; **chưa** sửa số tự động.

**Không nằm trong phạm vi:**
- ❌ **Nội dung báo cáo** (doanh thu, lãi gộp, tồn kho luân chuyển, hiệu suất kênh) — thuộc `REP-002` / `REP-003`.
- ❌ **Định dạng file xuất kế toán** (Excel/CSV, ánh xạ tài khoản, Mẫu 01) — thuộc `ACC-001`. `REP-001` **chỉ cấp số liệu** qua API.
- ❌ **Đối soát với NCC ngoài** (settlement sàn, COD của hãng vận chuyển) — thuộc `REC-002` / `REC-003`.
- ❌ **Định nghĩa luật phân loại thuế** — thuộc `XC-006`. `REP-001` chỉ **phản chiếu** kết quả phân giải thuế của Sales.
- ❌ **Hạ tầng BI/dashboard ngoài** (Grafana, Metabase, Power BI) — `REP-001` chỉ chốt **hợp đồng dữ liệu**.
- ❌ **Ghi ngược vào module nguồn** — **cấm tuyệt đối** (xem BR-REP-001-010).
- ❌ **Báo cáo flash-sale / báo cáo doanh thu theo giờ** — ngoài **12 báo cáo** `D-05`; flash sale **chưa có** trong v1 (`D-156`, nợ `CR-P2`) nên GĐ3 **không** có dữ liệu để báo cáo theo giờ, và **không** thêm bảng fact giờ (`D-174`). Chỉ mở lại khi **đủ cả ba**: `CR-P2` xong **và** báo cáo được đưa vào phạm vi đã cam kết **và** truy vấn giờ trên `RptFactSalesLines` vượt `NFR-REP-001-010`.

### 0.1 Quyết định thiết kế (ADR ngắn)

> 🔁 **Đối chiếu 24/11/2026:** các quyết định `v0.1` (tăng dần theo sự kiện + `AggregateVersion` + upsert `ON CONFLICT` + Dapper) **đã bị `D-47`/`D-48` thay thế** bằng **job tổng hợp theo mốc, thay thế theo `(ngày, nguồn)`**. Bảng dưới là trạng thái **as-built**; mã `D1…D14` giữ nguyên để không gãy tham chiếu ở §14.

| # | Quyết định (as-built / kế hoạch) | Trạng thái | Cơ sở / code thật |
|---|---|---|---|
| **D1** | Read-model là **bảng thật `Rpt*`** trong module `Reporting`, không `VIEW`/`MATERIALIZED VIEW` | ✅ đã có | `modules/Reporting/eCommerce.Reporting.Domain/BangTongHop/AggDailySales.cs:19`; `implementation-plan.md:213` |
| **D2** | **Grain = MỘT dòng chứng từ nguồn**; unique `(TenantId, Nguon, SourceLineId)` | ✅ đã có (D-47 ①) | `modules/Reporting/eCommerce.Reporting.EntityFrameworkCore/ReportingDbContextModelCreatingExtensions.cs:110`; `FactSalesLine.cs:138-144` |
| **D3** | **Thay thế theo `(ngày, nguồn)`**: `DELETE` toàn bộ dòng của ngày rồi `INSERT` trong một lượt; **không** cộng dồn/upsert từng dòng (thay cho "hai đường sự kiện + đối chiếu" của v0.1) | ✅ đã có (D-47 ②) | `TongHopBaoCaoService.cs:154-166` |
| **D4** | **Idempotent theo unique index + thay thế theo ngày**: chạy lại cùng ngày ⇒ cùng số dòng, **không** nhân đôi (thay cho version guard của v0.1) | ✅ đã có (D-47 ①) | unique model:110; `TongHopBaoCaoService.cs:154-166` |
| **D5** | Chỉ lưu **số cộng được**; tỉ lệ/lãi gộp/trung bình **tính lúc đọc** | ✅ đã có | `RptAggDailySales` (`Revenue`/`Quantity` cộng dồn); test `TC-12` |
| **D6** | **Một công thức doanh thu**: `Σ thành tiền dòng − chiết khấu chứng từ`; **loại** chứng từ huỷ; VAT tách riêng; **không** dùng `TotalPayment` | ✅ đã có (D-48) | `TongHopDoanhThu.cs:72-100`; `TongHopBaoCaoService.cs:255-259` |
| **D7** | Phản hồi nói **"chưa tổng hợp" ≠ 0** (`DaTongHop`/`DaCoDuLieu`); `AsOfUtc`/`LagSeconds`/`IsStale` **bổ sung sau** | 🔶 một phần / ⬜ kế hoạch | `ReportAppService.cs:16-19` (as-built); D7 đầy đủ chưa có |
| **D8** | Chốt kỳ + `SnapshotHash` (bất biến hoá số đã xuất); mở lại giữ dòng, chốt lại **tái dùng** dòng | ✅ đã có (`WP-26`) | `RepPeriodClose.cs:100-140`; `RepIdempotency.cs:19-20` |
| **D9** | Rebuild/backfill có checkpoint + audit | ✅ đã có (`WP-26`) | `RepRunLog.cs:156-193`; `ReportRebuildWorker.cs:123-189` |
| **D10** | Rebuild có quyền riêng + audit + `FromDate`/`ToDate` tường minh | ✅ đã có (`WP-26`, `D-270`) | `ReportAdminAppService.cs:79-124`; `eCommerceConsts.cs:340-361` |
| **D11** | Đọc/ghi bằng **EF `IRepository`** (`Delete` + `InsertMany`); **không** dùng Dapper; **cấm** nối chuỗi SQL | ✅ đã có (đóng Q3) | `TongHopBaoCaoService.cs:154-166` |
| **D12** | Mọi ghi qua **UoW**; từng cửa sổ ngày commit rồi mới sang ngày sau | ✅ đã có | `TongHopBaoCaoService.cs:150-166` |
| **D13** | **`DbSet` trên DbContext hợp nhất** cho mọi entity read-model | ✅ đã có | `src/eCommerce.EntityFrameworkCore/eCommerceDbContext.cs:260-274` |
| **D14** | **Không FK** tới bảng giao dịch; tham chiếu mềm bằng `DocumentId`/`Sku` | ✅ đã có | `FactSalesLine.cs:138-144` |

> 📌 **Ghi rõ phương án BỊ LOẠI:** *"dùng `VIEW`/`MATERIALIZED VIEW` cho nhanh"* — bị loại vì `REFRESH` khoá bảng, không có watermark,
> không ghi được nhật ký chạy, và **không** cô lập được tenant ở tầng dữ liệu. Đây **không** phải lựa chọn "rẻ hơn" mà là
> lựa chọn **thiếu kiểm soát** cho một feature phục vụ kế toán.

---

## 1. Use Case Specification

| Thuộc tính | Nội dung |
|---|---|
| **Use Case ID** | `REP-001` |
| **Use Case Name** | Nuôi read-model tổng hợp và cấp số liệu **có kiểm chứng** cho báo cáo & xuất liệu kế toán |
| **Description** | *"Là kế toán trưởng/người điều hành, tôi muốn báo cáo trả lời **trong vài trăm ms** trên read-model, **không** làm chậm DB bán hàng, và **biết rõ số liệu đang cũ tới mức nào** — để tôi không ra quyết định hay lập tờ khai trên số liệu thiếu."* |
| **Actor(s)** | **Kế toán** (lập tờ khai, đối chiếu) · **Kế toán trưởng** (xem doanh thu/lãi gộp, chốt kỳ) · **Quản trị tenant** (tổng hợp lại/rebuild/đối chiếu — `WP-26`) · **Hệ thống** (job tổng hợp theo mốc + watermark + worker rebuild) |
| **Priority** | **Must have** (là điều kiện để `REP-002/003` và `ACC-001` bắt đầu) |
| **Trigger** | (a) **nhịp job tổng hợp theo mốc** (mỗi nguồn; job nền — xem §4); (b) người dùng mở báo cáo (đọc read-model); (c) người có quyền yêu cầu **tổng hợp lại/rebuild một khoảng ngày**, **chốt/mở kỳ**, **đối chiếu** — as-built `WP-26` (§6.2). **Không** có đường sự kiện tăng dần: `D-47` đã thay bằng batch thay thế theo `(ngày, nguồn)`. |
| **Pre-Condition(s)** | • **Tenant hiện tại** (`TenantId` từ `ICurrentTenant`) — mọi bảng read-model là `IMultiTenant` có query filter; **cấm** đọc xuyên tenant.<br>• **Nguồn dữ liệu** sẵn sàng: `Order`/`OrderLine` (kể cả đơn sàn), `RetailBill`/`RetailBillLine` (POS, `D-18`/`D-42`), `InventoryItem` (tồn 9 chiều, `D-27`).<br>• **Đã có `DbSet`** cho mọi entity read-model trên `eCommerceDbContext` (D13).<br>• **Redis 7** cho khoá `report:tong-hop`; **nếu Redis chết** job vẫn **không** nhân đôi nhờ unique index + thay thế theo ngày (D-47 ①, `XC-003` D2).<br>• Múi giờ nghiệp vụ = **Asia/Ho_Chi_Minh**; ngày kinh doanh = `CreationTime` quy đổi UTC+7 (D-47 ④, `NgayKinhDoanh.TuUtc`). |
| **Post-Condition(s)** | • Mỗi ngày đã tổng hợp có dòng trong `RptFactSalesLines`/`RptAggDailySales`, **đúng bằng** nguồn của ngày đó (thay thế theo ngày).<br>• `RptWatermarks` của mỗi nguồn **chỉ tiến**, cập nhật **sau** khi ngày đó ghi xong.<br>• Tổng theo **mọi** cách nhóm **bằng nhau** (D5) — test `TC-12`.<br>• Chạy lại cùng ngày ⇒ **0** thay đổi ròng / **không** nhân đôi (idempotent, BR-REP-001-005/013). |
| **Basic Flow** | 1. **Job tổng hợp** (nền, định kỳ) gọi `TongHopBaoCaoService.ChayAsync` ⇒ giành khoá `report:tong-hop` (D-3/BR-007).<br>2. Xác định khoảng ngày từ **mốc mỗi nguồn** (`RptWatermarks.LastAggregatedDate`) + tham số (mặc định tới hôm nay). `WP-32` (`D-686`; ngày của mốc: `D-711`): lượt tự động lấy từ `min(mốc, hôm nay − (LookbackNgay − 1))` tới hôm nay cho cả `BanLe` và `DonHang` (Setting `Reporting.LookbackNgay`, mặc định **3**); ngày `DaChot` chỉ vào nhờ đọc lại thì bỏ ô đó. Luật đủ: [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) §4.2.<br>3. Với **từng ngày**: đọc nguồn theo **nửa khoảng** `[bắt đầu, kết thúc)` (POS `Completed`, đơn `!IsCancelled`); bỏ qua chứng từ 0 dòng + log `Warning` (D-48 ⑥).<br>4. Tính bằng hàm thuần `TongHopDoanhThu.TinhNgay` ⇒ dòng sự kiện + dòng tổng hợp `(ngày, nguồn)`, làm tròn theo `XC-001`.<br>5. **Thay thế**: `DELETE` mọi dòng của ngày rồi `INSERT` (một lượt); cập nhật mốc nguồn **sau** khi ghi.<br>6. Ảnh tồn kho (nếu bật): chụp **trạng thái hiện tại** của `InventoryItem`, thay ảnh cùng ngày (D-47 ⑦).<br>7. Người dùng gọi `GET /api/v1/reports/revenue` ⇒ đọc **chỉ** trên read-model, trả cờ `DaTongHop`/`DaCoDuLieu`. |
| **Alternative Flow** | **A1: Ngày không có chứng từ** — không tạo dòng; mốc vẫn tiến khi chạy theo khoảng; báo cáo không suy từ `MAX(BusinessDate)` mà dựa trên `RptWatermarks`.<br>**A2: Tổng hợp lại một khoảng** — **as-built `WP-26`**: người có `Reports.Rebuild` khai `FromDate`/`ToDate` + lý do (≥ 10 ký tự), ghi `RepRunLogs` + audit; xếp hàng cho worker nền.<br>**A3: Kỳ đã chốt** — **as-built `WP-26`**: rebuild/ghi giao kỳ `DaChot` ⇒ **từ chối** `Reports:0011` (không ghi số); mở lại kỳ trước.<br>**A4: Redis chết** — **fail-open**: job vẫn chạy; DB (unique index + thay thế theo ngày) chặn nhân đôi (`XC-003` E2).<br>**A5: Chưa tổng hợp** — trả **"chưa tổng hợp"** (`DaTongHop = false`), **không** trả `0` (§12). |
| **Exception Flow** | **E1:** không giành được khoá `report:tong-hop` ⇒ `eCommerce:Lock:0001` (`KhongGianhDuocKhoa`; `TongHopBaoCaoService.cs:116`, `eCommerceConsts.cs:545`); API trả `409`, job nền bỏ nhịp + log.<br>**E2:** chạy lại cùng ngày ⇒ `DELETE` + `INSERT` thay thế, **không** nhân đôi (D-47 ①).<br>**E3:** chiết khấu chứng từ > tổng tiền dòng ⇒ `eCommerce:Reports:0004` (**không** làm tròn về 0 — D-48 ⑤).<br>**E4:** dòng mồ côi (không thuộc chứng từ nào) ⇒ `eCommerce:Reports:0005`.<br>**E5:** ảnh tồn kho có chiều âm ⇒ `eCommerce:Reports:0006` (không ghi ảnh xấu).<br>**E6:** khoảng > **366 ngày** ⇒ `eCommerce:Reports:0003` + chia nhỏ. |
| **Business Rules** | Phát biểu đầy đủ ở §8.1 (BR-REP-001-001 … 015) — mục này chỉ liệt kê mã: **BR-001** sở hữu read-model · **BR-002** cấm query DB giao dịch ngoài job · **BR-003** cách ly tenant · **BR-004** tiền `decimal` + không so `==`, số lượng `decimal(18,3)` · **BR-005** idempotent theo unique index + thay thế theo ngày · **BR-006** mốc (watermark) bắt buộc, chỉ tiến · **BR-007** khoá phân tán `report:tong-hop` · **BR-008** mọi ghi qua UoW · **BR-009** thay thế theo `(ngày, nguồn)`, không xoá lẻ · **BR-010** một chiều, không ghi ngược · **BR-011** rebuild có quyền + audit + tường minh · **BR-012** số liệu lệch phải **lộ ra** · **BR-013** chạy lại không nhân đôi · **BR-014** "chưa tổng hợp" ≠ 0 · **BR-015** cấm SQL nối chuỗi + cấm PII trong read-model. |
| **Non-Functional Requirement** | Phát biểu đầy đủ ở §13 (NFR-REP-001-001 … 010) — mục này chỉ liệt kê mã: **001** hiệu năng job · **002** độ trễ API báo cáo · **003** độ trễ watermark · **004** khớp số với nguồn · **005** idempotent 1.000 lần · **006** mở rộng ngang · **007** quan sát được (metric/log) · **008** cách ly tenant · **009** khả năng chạy tiếp/rebuild · **010** kích thước read-model. |

---

## 2. Sơ đồ Use Case

```mermaid
flowchart LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef usecase fill:#e2f4f6,stroke:#17a2b8,stroke-width:2px;
    classDef note fill:#fffbe6,stroke:#ffc107,stroke-width:1px,color:#5c4a00;

    KT(("👤<br/>Kế toán"))
    KTT(("👤<br/>Kế toán trưởng"))
    ADM(("👤<br/>Quản trị tenant"))
    HT(("⚙️<br/>Hệ thống"))

    subgraph REP["📦 Reporting — read-model và job tổng hợp"]
        direction TB
        UC2(["«chạy job tổng hợp theo cửa sổ ngày»"])
        UC3(["«cập nhật watermark»"])
        UC4(["«phát hiện lệch số»"])
        UC5(["«đọc số liệu tổng hợp cho REP-002/003»"])
        UC6(["«cấp số liệu cho ACC-001»"])
        UC7(["«rebuild hoặc backfill theo khoảng ngày»"])
        UC8(["«chốt kỳ kế toán»"])
        class UC2,UC3,UC4,UC5,UC6,UC7,UC8 usecase;
    end

    N1["<b>Mục tiêu:</b><br/>«báo cáo đọc trên read-model»<br/>«không query nặng trên DB giao dịch»"]
    class N1 note;

    HT --- UC2
    HT --- UC3
    HT --- UC4
    KTT --- UC5
    KT --- UC6
    ADM --- UC7
    KTT --- UC8
    UC2 -. "«include»" .-> UC4
    UC2 -. "«include»" .-> UC3
    UC7 -. "«include»" .-> UC3
    UC5 -.- N1
```

### Chú giải

| Ký hiệu | Ý nghĩa |
|---|---|
| ⭕ Xanh lá | Actor |
| 🟦 Bầu dục xanh dương | Use Case |
| 🟨 Khung vàng | Note |
| `───` | Liên kết Actor ↔ Use Case |
| `-.«include».->` | Quan hệ bao hàm |

---

## 3. Sơ đồ trạng thái (state machine)

`REP-001` có **bốn** vòng đời **as-built**: mốc nguồn (§3.2), chạy job (§3.1), chốt kỳ (§3.3), `RepConsistencyChecks` (§5.2.5). Mọi chuyển trạng thái sai **phải ném lỗi** — không có nhánh "bỏ qua im lặng".

### 3.1 Vòng đời `RepRunLog` (một lần chạy rebuild / đối chiếu) — ✅ **as-built `WP-26` (`W26-2`)**

```mermaid
stateDiagram-v2
    [*] --> Queued : «co yeu cau rebuild hoac doi chieu»
    Queued --> Running : «worker gianh duoc khoa report:rebuild (cho 30 s)»
    Running --> Succeeded : «moi cua so da commit»
    Running --> PartiallySucceeded : «co cua so loi nhung con chay tiep duoc»
    Running --> Failed : «loi khong the chay tiep»
    PartiallySucceeded --> Queued : «chay tiep tu checkpoint, chi luot Rebuild»
    Failed --> Queued : «chay tiep tu checkpoint, chi luot Rebuild»
    Succeeded --> [*]
```

| Từ | Sang | Guard (điều kiện cho phép) | Hành động kèm theo | Nếu guard sai thì? |
|---|---|---|---|---|
| `Queued` | `Running` | Worker giành được khoá **`report:rebuild:{tenant}:{projection}`** (chờ **30 s** — `ReportRebuildWorker.cs:102-103`) | `BatDau` ghi `StartedAtUtc`, `HostName` | **Giữ `Queued`** + log `Warning`, thử lại nhịp sau (`ReportRebuildWorker.cs:105-110`) — **không** ném, **không** `Skipped` |
| — | `Skipped` | **Dự trữ** (`RepRunStatus.Skipped = 5`) | — | ⬜ `WP-26` **không phát** trạng thái này (`docDeviation #5`) |
| `Running` | `Succeeded` | `WindowsDone == WindowsTotal` | ghi `FinishedAtUtc` | Chuyển sai ⇒ **`Reports:0015`** |
| `Running` | `PartiallySucceeded` | Có cửa sổ lỗi **và** `WindowsDone > 0` | ghi `LastErrorCode`, giữ `CheckpointDate` | — |
| `Running` | `Failed` | Lỗi hạ tầng / cửa sổ đầu lỗi (`WindowsDone == 0`) | ghi `LastErrorCode` + `FinishedAtUtc` + log `Error` | — |
| `Running` (**không còn ai chạy**: Host dừng giữa lượt, hoặc bước ghi trạng thái cuối tự lỗi) | `Succeeded` / `PartiallySucceeded` / `Failed` | ⬜ `WP-33` (`D-719`, TẠM CHỐT). Đầu mỗi nhịp, trước khi nhận việc mới, xét lượt `Running` của `Rebuild` và `Aggregate`; chỉ coi là chết khi **giành được đúng khoá phân tán mà lượt đó phải giữ suốt lúc chạy** và đọc lại vẫn `Running`. Cấm chỉ dựa vào thời gian chạy | đủ cửa sổ ⇒ `Succeeded`; `WindowsDone > 0` ⇒ `PartiallySucceeded`, giữ `CheckpointDate`; `WindowsDone == 0` ⇒ `Failed`; hai ca sau ghi `LastErrorCode = LuotMatChu`; log `Warning`; **không** tự chạy tiếp | Khoá đang có người giữ ⇒ dòng không đổi. Chủ cũ còn sống mà ghi tiếp ⇒ `Reports:0015`, UoW lùi, kể cả khi lượt đã được `resume` cho chủ mới (phân biệt bằng cột `AttemptNo`, §5.2.4) |
| `PartiallySucceeded`/`Failed` | `Queued` | Người có `Reports.Rebuild` gọi *chạy tiếp* (`POST …/rebuild/{runId}/resume`); **chỉ lượt `JobName = Rebuild`** (⬜ `WP-33`, hôm nay chưa kiểm — `ReportAdminAppService.cs:148-154`) | `YeuCauChayLai`; worker chạy từ **`CheckpointDate + 1`** (`ReportRebuildWorker.cs:123`) | Không phải `Rebuild` ⇒ **`Reports:0015`**, dòng không đổi. `CheckpointDate` **rỗng** ⇒ **`Reports:0017`** (`RepRunLog.cs:250-255`) — phải `Rebuild` tường minh. Đang có lượt `Rebuild` khác cùng projection `Queued`/`Running` ⇒ **`eCommerce:Lock:0001`** (`409`) kèm `runId` lượt đó, dòng không đổi (⬜ `WP-33`; hôm nay lọt `403 eCommerce:Db:0001`) |
| `Succeeded` | `[*]` | — | trạng thái **hấp thụ** (absorbing) | Mọi chuyển khỏi `Succeeded` ⇒ `Reports:0015` |

> 📌 `RepRunLog` **chỉ** ghi cho `Rebuild` + `Reconcile` (và `Aggregate` **khi có việc/lỗi** — `D-271`, §13 NFR-007). Rebuild `TonKho` **chỉ** nhận `FromDate == ToDate == hôm nay (UTC+7)` và `WindowsTotal = 1` (`D-272`, `KhoangChot.KiemRebuildTonKho:67`).
>
> 🚨 **Vì sao cần nhánh "không còn ai chạy" (`D-719`, chặn release):** hôm nay worker chỉ nhận lượt `Queued` (`ReportRebuildWorker.cs:53`), nên lượt kẹt ở `Running` không ai kết thúc; `POST /rebuild` cùng projection trả lại đúng lượt kẹt (`ReportAdminAppService.cs:116-124`) và không API nào gỡ. Lượt đã thành `Failed` không có checkpoint thì chạy lại bằng `POST /rebuild` với `reason` **khác**: cùng khoảng, cùng lý do sẽ trả lại lượt cũ (`:103-110`). Hành vi đủ và ca test: [`rep-003`](./rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) §12, TC-07 (b)(c), TC-48.

### 3.2 Vòng đời `RptWatermarks` (mốc mỗi nguồn — as-built)

```mermaid
stateDiagram-v2
    [*] --> ChuaCo : «nguon moi»
    ChuaCo --> DaCoMoc : «ghi xong mot ngay»
    DaCoMoc --> DaCoMoc : «ngay ke tiep - moc CHI TIEN»
    DaCoMoc --> DaCoMoc : «backfill ngay cu hon - GIU NGUYEN moc»
```

| Từ | Sang | Guard | Hành động | Nếu guard sai thì? |
|---|---|---|---|---|
| `ChuaCo` | `DaCoMoc` | Ghi xong một ngày thành công | `LastAggregatedDate = ngày`; `LastRowCount = n`; `LastRunAtUtc = now` | — |
| `DaCoMoc` | `DaCoMoc` | Ghi xong ngày **mới hơn** mốc | mốc **tiến** tới ngày đó | — |
| `DaCoMoc` | `DaCoMoc` | Backfill ngày **cũ hơn** mốc | mốc **GIỮ NGUYÊN** (D-47 ⑤) | Hạ mốc ⇒ lượt sau làm lại khoảng đã xong / mốc tụt về quá khứ |

> ⚠️ Mốc là **"đã tổng hợp tới ngày nào"**, **không** phải `MAX(BusinessDate)` của bảng fact — ngày không có chứng từ sẽ khiến `MAX()` đứng yên (D-47 ⑤). Mốc cập nhật **sau** khi ngày đó ghi xong. `WP-32` lát `2c2` (`D-686`, code `6c8d56a8`), chỉ cho `BanLe`/`DonHang`: mốc ghi một lần ở cuối lượt thành công, kể cả khi không ô nào đổi. `D-711` (TẠM CHỐT, code `1274be22`): lượt tự động luôn đọc lại **cả ngày của mốc**, vì mốc = D chỉ nói job đã chạy *trong* ngày D, chưa chắc đủ ngày D. Khoảng **hở** (ngày đầu > `mốc`, tức không phủ ngày của mốc; chưa có mốc thì ngày đầu > `hôm nay − 29`, hoặc ngày cuối < `hôm nay − 30` theo `D-709`) ⇒ giữ nguyên cả ba cột; khoảng liền nhưng ngày cuối < hôm nay ⇒ giữ `LastRunAtUtc`, chỉ ghi ngày mốc và số dòng; khoảng liền tới hôm nay ⇒ ghi cả ba. `TonKho` và rebuild giữ như as-built. Luật đủ: [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) §4.2, TC-88, TC-89, TC-94.

### 3.3 Vòng đời `RepPeriodClose` (kỳ kế toán) — ✅ **as-built `WP-26` (`W26-2`)**

```mermaid
stateDiagram-v2
    [*] --> Mo : «ke toan truong yeu cau chot»
    Mo --> DangChot : «co quyen Reports.PeriodClose + ly do >= 10»
    DangChot --> DaChot : «doi chieu nguon khop 0 dong»
    DangChot --> Mo : «doi chieu con lech - TU CHOI 0014»
    DaChot --> DaMoLai : «mo ky co quyen rieng + ly do >= 20»
    DaMoLai --> DangChot : «chot lai cung khoang - TAI DUNG dong»
    DaChot --> [*]
```

| Từ | Sang | Guard | Hành động | Nếu guard sai thì? |
|---|---|---|---|---|
| — | `Mo` | Có `Reports.PeriodClose` + `FromDate <= ToDate` + lý do đóng **≥ 10** ký tự | tạo dòng (`CloseReason`, `IdempotencyKey` = `Report:PeriodClose:{tenant}:{from}:{to}`) | `403`; lý do ngắn ⇒ **`0016`** (400); khoảng đảo ⇒ **`0002`** (400) |
| `Mo`/`DaMoLai` | `DangChot` | Lý do **≥ 10** ký tự (sau `Trim`) | `BatDauChot` | `0016` |
| — / `Mo` / `DaMoLai` | `Mo` / `DangChot` | `WP-32` lát 2d2b (`D-705`, TẠM CHỐT; `ReportAdminAppService.cs:231-237`): cờ `Reporting:DonHangTheoMocGiao` bật, hoặc không cấu hình | kiểm sau nhánh trả lại kỳ đã `DaChot` (`AlreadyClosed`), trước khi tạo kỳ và đối chiếu; mở lại kỳ, rebuild, đối chiếu **không** kiểm cờ | Cờ tắt ⇒ **`0021`** (409), 0 kỳ `DaChot`, không có đường vượt. Chi tiết + test: [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) §11, TC-99 |
| — / `Mo` / `DaMoLai` | `Mo` / `DangChot` | `WP-32` (`D-712`, TẠM CHỐT; người ký chữ này ở `D-732`; `ReportAdminAppService.cs:241`): kỳ đã kết thúc, tức `ToDate` **< hôm nay** theo ngày kinh doanh UTC+7 (không lấy ngày UTC) ⇒ muộn nhất là hôm qua | kiểm sau nhánh `AlreadyClosed` và sau cổng `0021`, trước khi tạo dòng kỳ; gọi lại kỳ đã `DaChot`, mở lại kỳ, rebuild, đối chiếu **không** kiểm điều kiện này | `ToDate` ≥ hôm nay ⇒ **`0002`** (400), `lyDo` nói kỳ chưa kết thúc, 0 dòng kỳ (TC-29) |
| `DangChot` | `DaChot` | Đối chiếu **toàn bộ** khoảng trả **lệch 0 dòng** (`ResolvedAtUtc IS NULL`) | `Chot` lưu `SnapshotHash` (SHA-256 64 hex), `ClosedBy`, `ClosedAtUtc` | Còn lệch ⇒ **`0014`** (409) + rollback (kỳ ở lại `Mo`) — **cấm** chốt khi còn lệch |
| `DaChot` | `DaMoLai` | Có `Reports.PeriodReopen` **và** lý do **≥ 20** ký tự | ghi `ReopenedBy`/`ReopenReason`/`ReopenedAtUtc`; **GIỮ** `ClosedBy`/`ClosedAtUtc`/`SnapshotHash` để audit | `403`; lý do ngắn ⇒ **`0016`** |
| `DaMoLai` | `DangChot` | Chốt lại **cùng khoảng** | **TÁI DÙNG** dòng (idempotency key `(tenant, from, to)` cố định ⇒ không tạo kỳ trùng) | — |
| Hai kỳ `DaChot` chồng nhau | — | `EXCLUDE USING gist` (§5.2.6) | chặn ở DB `23P01` | App trả **`0012`** (409) trước; DB là hàng rào cuối |
| bất kỳ ghi fact | — | `FactDate` **không** thuộc kỳ `DaChot` | ghi bình thường | Giao kỳ `DaChot` ⇒ **từ chối** `0011` (409), **0** dòng thay đổi |

> 📌 **Vì sao cần chốt kỳ:** `XC-006` BR-008 yêu cầu **xuất Mẫu 01 Phụ lục III** khớp dữ liệu **đã phát hành trong kỳ**.
> Nếu kỳ không chốt được thì lần xuất sau **có thể khác** lần trước (do sự kiện đến muộn hoặc rebuild) ⇒ kế toán **không biết tin bản nào**.
>
> 📌 **Vì sao kỳ phải kết thúc rồi mới chốt (`D-712`):** job không ghi vào ngày `DaChot`. Chốt tới ngày ở tương lai thì chậm nhất từ ngày kế tiếp mỗi lượt job ném `0011`, báo cáo ngừng cập nhật tới khi có người mở lại kỳ; chốt tới hôm nay thì phần bán còn lại của hôm nay bị bỏ mà không có lỗi.
> Trước khi chốt, làm bước chạy một lượt tổng hợp rồi đọc hai mốc ở [`REP-002-arch`](./REP-002-arch.md) §7.4 (`D-713`); code không chặn việc bỏ qua bước này.

---

## 4. Sequence Diagram & luồng dữ liệu

### 4.1 Sequence — job tổng hợp theo mốc, thay thế theo `(ngày, nguồn)`

```mermaid
sequenceDiagram
    participant JOB as Job tong hop (nen)
    participant SVC as TongHopBaoCaoService
    participant DB as PostgreSQL
    participant NGUON as Bang nguon (RetailBill/Order/InvItems)

    JOB->>SVC: «ChayAsync(tu?, den?)»
    SVC->>DB: «TryAcquire khoa report:tong-hop (2s)»
    alt «khong gianh duoc khoa»
        SVC-->>JOB: «BusinessException KhongGianhDuocKhoa (409)»
    else «co khoa»
        SVC->>DB: «doc moc moi nguon (RptWatermarks)»
        loop «tung ngay trong khoang»
            SVC->>NGUON: «doc nua khoang [batDau, ketThuc) (Completed / !IsCancelled)»
            SVC->>SVC: «TongHopDoanhThu.TinhNgay (ham thuan, D-48)»
            SVC->>DB: «DELETE dong cua ngay»
            SVC->>DB: «INSERT dong su kien + dong tong hop»
            SVC->>DB: «GhiNhan(ngay) – moc CHI TIEN»
        end
        SVC->>DB: «chup anh ton kho (neu bat) – thay anh cung ngay»
        SVC-->>JOB: «KetQuaTongHopDto»
    end
    Note over SVC: Moi luot: 1 dong log tong ket (khong log tung dong)
```

### 4.2 DFD — đường đi của **một con số** từ giao dịch tới báo cáo

```mermaid
graph LR
    classDef actor fill:#d4edda,stroke:#155724,stroke-width:2px;
    classDef process fill:#cce5ff,stroke:#004085,stroke-width:2px;
    classDef datastore fill:#e2e3e5,stroke:#383d41,stroke-width:2px;
    classDef warn fill:#fff3cd,stroke:#856404,stroke-width:2px;

    SRC[("DB giao dich<br/>PosRetailBills / PosRetailBillLines<br/>OrdOrders / OrdOrderLines<br/>InvItems")]
    RM[("Read-model Rpt*<br/>RptFactSalesLines<br/>RptAggDailySales<br/>RptFactInventorySnapshots<br/>RptWatermarks")]
    OUT[("Nguoi doc<br/>REP-002 · REP-003 · ACC-001")]
    KT["Ke toan"]

    class KT actor;
    class SRC,RM,OUT datastore;

    subgraph REPM["Module Reporting"]
        P1["1. Doc<br/>cua so ngay theo moc"]
        P2["2. Tong hop<br/>ham THUAN · lam tron XC-001"]
        P3["3. Thay the<br/>DELETE + INSERT theo (ngay, nguon)"]
        P4["4. Ghi moc<br/>chi tien · sau commit"]
        class P1,P2,P3,P4 process;
        P1 --> P2 --> P3 --> P4
    end

    SRC -. "doc theo cua so" .-> P1
    P2 -. "khong cham DB" .-> SRC
    P3 -. "ghi cung UoW" .-> RM
    P4 -. "cap nhat moc" .-> RM
    RM -- "DaTongHop / DaCoDuLieu" --> OUT
    OUT --> KT

    W["CANH BAO<br/>«chay lai phai THAY THE theo ngay»<br/>«neu cong don se nhan doi doanh thu»"]
    class W warn;
    P3 -.- W
```

---

## 5. Mô hình dữ liệu

### 5.1 ERD (as-built — họ `Rpt*`, `WP-08`)

```mermaid
erDiagram
    RptFactSalesLines {
        uuid Id PK
        uuid TenantId
        date BusinessDate
        int Nguon "0 BanLe 1 DonHang"
        uuid DocumentId
        uuid SourceLineId
        varchar DocumentNumber
        uuid WarehouseId
        uuid StaffId
        uuid CustomerId
        varchar Sku
        varchar ProductName
        decimal Quantity "numeric(18,3)"
        decimal UnitPrice
        decimal LineDiscount
        decimal LineAmount "chua VAT"
        decimal VatPercent
        decimal VatAmount
        timestamptz OccurredAtUtc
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
        timestamptz AggregatedAtUtc
    }
    RptFactInventorySnapshots {
        uuid Id PK
        uuid TenantId
        date SnapshotDate
        uuid WarehouseId
        varchar Sku
        decimal OnHand
        decimal Reserved
        decimal Transferring
        decimal Shipping
        decimal Holding
        decimal Damaged
        decimal Warranty
        decimal WarrantyHolding
        decimal PreOrder
        decimal WaitingInbound
        decimal InWarehouse
        decimal Available
        timestamptz CapturedAtUtc
    }
    RptWatermarks {
        uuid Id PK
        uuid TenantId
        int Nguon
        date LastAggregatedDate
        timestamptz LastRunAtUtc
        bigint LastRowCount
    }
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
    RptDimStores {
        uuid Id PK
        uuid TenantId
        uuid WarehouseId
        varchar Code
        varchar Name
    }
    RptDimStaffs {
        uuid Id PK
        uuid TenantId
        uuid StaffId
        varchar DisplayName
    }
    RptFactSalesDocuments {
        uuid Id PK
        uuid TenantId
        int Nguon "0 BanLe 1 DonHang"
        uuid DocumentId
        varchar DocumentNumber
        date BusinessDate
        timestamptz OccurredAtUtc
        decimal DocumentDiscount "ke hoach D-582"
        decimal LoyaltyDiscountAmount "NULL la chua co nguon"
        varchar ChannelCode "D-583 NULL cho BanLe"
    }
    RptAggDailySales ||--o{ RptFactSalesLines : "cung ngay va nguon"
    RptFactSalesDocuments ||--o{ RptFactSalesLines : "cung Nguon va DocumentId"
```

> 📌 **As-built (D-47):** `RptFactSalesLines` là **sổ dòng chứng từ** (grain = dòng nguồn, unique `(TenantId, Nguon, SourceLineId)`);
> `RptAggDailySales` là tổng hợp **ngày × nguồn** được **xoá + ghi lại cùng lượt** — **không** phải nguồn sự thật thứ hai (đừng cộng lại ở tầng đọc).
> Ảnh tồn kho là **ảnh chụp trạng thái hiện tại**, **không** phải lịch sử luân chuyển (D-47 ⑦). 4 bảng `RptDim*` là chiều.
> **Không có FK** tới bảng giao dịch (D14) — liên kết mềm bằng `DocumentId`/`Sku`; muốn xem chứng từ thì gọi API module nguồn.

### 5.2 Bảng & cột (Data Dictionary)

#### 5.2.1 Bảng `RptFactSalesLines` — *dòng doanh thu (grain = dòng chứng từ nguồn)*

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | `IGuidGenerator` | khoá chính |
| `TenantId` | `uuid` | ✔ (DB) | `ICurrentTenant` | `IMultiTenant` + filter; index dùng `NULLS NOT DISTINCT` (D-47 ①) |
| `BusinessDate` | `date` | ✖ | `CreationTime` chứng từ quy đổi **UTC+7** | D-47 ④; `NgayKinhDoanh.TuUtc` |
| `Nguon` | `int` | ✖ | `0 = BanLe` (POS) · `1 = DonHang` | `NguonBaoCao` (D-17: chỉ append) |
| `DocumentId` | `uuid` | ✖ | `RetailBill.Id` / `Order.Id` | tham chiếu mềm (D14) |
| `SourceLineId` | `uuid` | ✖ | `RetailBillLine.Id` / `OrderLine.Id` | **grain** — unique cùng `TenantId`, `Nguon` |
| `DocumentNumber` | `varchar(64)` | ✖ | số chứng từ | bắt buộc (D-48) |
| `WarehouseId` / `StaffId` / `CustomerId` | `uuid` | ✔ | chiều kho / nhân viên / khách | |
| `Sku` | `varchar(64)` | ✖ | `RetailBillLine.Sku` / `OrderLine.Sku` | **không** dùng `ProductVariantId` (D-07) |
| `ProductName` | `varchar(256)` | ✔ | POS có tên; đơn để `null`, tra từ `RptDimProducts` | không bịa tên bằng SKU |
| `Quantity` | `numeric(18,3)` | ✖ | số lượng dòng | **decimal** (D-31); `OrderLine.Quantity` còn `int` |
| `UnitPrice` | `numeric(18,2)` | ✖ | đơn giá snapshot | `HasPrecision(18,2)` (`ReportingDbContextModelCreatingExtensions.cs:103`) |
| `LineDiscount` | `numeric(18,2)` | ✖ | chiết khấu **dòng** | `:104` |
| `LineAmount` | `numeric(18,2)` | ✖ | **thành tiền dòng CHƯA VAT** | đơn: `UnitPrice×Qty − Discount` (**không** `LineTotal` vì nó cộng thuế — D-48 ③); `:105` |
| `VatPercent` | `numeric(18,2)` | ✔ | % VAT dòng | `:106` |
| `VatAmount` | `numeric(18,2)` | ✖ | tiền VAT dòng | **tách riêng** (D-48); `:107` |
| `OccurredAtUtc` | `timestamptz` | ✖ | `CreationTime` (UTC) | để đối chiếu chứng từ |

**Index & ràng buộc**

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** (NND) | `(TenantId, Nguon, SourceLineId)` | ⭐ **hàng rào chống nhân đôi** (D-47 ①) |
| INDEX | `(TenantId, BusinessDate, Nguon)` | thay thế + đọc theo ngày/nguồn |
| INDEX | `(TenantId, Sku)` | hiệu suất SKU (`REP-003`) |
| CHECK | `Quantity >= 0` | bất biến DB |
| — | **KHÔNG** FK tới chứng từ nguồn | **D14** |

#### 5.2.2 Bảng `RptFactInventorySnapshots` — *ảnh tồn kho theo ngày × kho × SKU*

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | | |
| `TenantId` | `uuid` | ✔ | | `IMultiTenant` |
| `SnapshotDate` | `date` | ✖ | ngày chụp | **ảnh mới nhất**, **không** phải lịch sử (D-47 ⑦) |
| `WarehouseId` | `uuid` | ✖ | `InventoryItem.WarehouseId` | |
| `Sku` | `varchar(64)` | ✖ | `InventoryItem.Sku` | |
| `OnHand` · `Reserved` · `Transferring` · `Shipping` · `Holding` · `Damaged` · `Warranty` · `WarrantyHolding` · `PreOrder` · `WaitingInbound` | `numeric(18,3)` | ✖ | **9–10 chiều tồn** lấy nguyên từ `InventoryItem` (D-27) | chiều âm ⇒ **NÉM** `Reports:0006` (không ghi ảnh xấu) |
| `InWarehouse` | `numeric(18,3)` | ✖ | `OnHand − Transferring` (tính sẵn) | D-27 |
| `Available` | `numeric(18,3)` | ✖ | `OnHand − Reserved − Transferring − Holding − Damaged` (tính sẵn) | D-27 |
| `CapturedAtUtc` | `timestamptz` | ✖ | | |

**Index & ràng buộc**

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** (NND) | `(TenantId, SnapshotDate, WarehouseId, Sku)` | thay ảnh cùng ngày (chạy lại không nhân đôi) |
| INDEX | `(TenantId, SnapshotDate)` | đọc ảnh mới nhất |
| CHECK | mọi chiều `>= 0` | chặn ảnh xấu ở DB |

#### 5.2.3 Bảng `RptWatermarks` — *mốc tổng hợp mỗi nguồn (BR-006)*

| Cột | Kiểu | Null? | Ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | ✖ | | |
| `TenantId` | `uuid` | ✔ | | `IMultiTenant` |
| `Nguon` | `int` | ✖ | `0=BanLe` · `1=DonHang` · `2=TonKho` | một mốc/nguồn |
| `LastAggregatedDate` | `date` | ✔ | ngày **lớn nhất đã tổng hợp** | `null` = chưa chạy; **chỉ tiến** (D-47 ⑤) |
| `LastRunAtUtc` | `timestamptz` | ✔ | lần chạy gần nhất | phân biệt *"chạy không có việc"* vs *"không chạy"* |
| `LastRowCount` | `bigint` | ✖ | số dòng lượt gần nhất | metric thông lượng |

| Loại | Cột | Mục đích |
|---|---|---|
| **UNIQUE** (NND) | `(TenantId, Nguon)` | một mốc/nguồn |
| — | mốc **chỉ tiến** | `GhiNhan` giữ nguyên nếu ngày cũ hơn |

#### 5.2.4 Bảng `RepRunLogs` — *nhật ký một lượt chạy + checkpoint* — ✅ **as-built `WP-26` (`W26-2`)**

**Phạm vi (`D-271` + `D-275`):** ghi **mọi** lượt `Rebuild` + `Reconcile`; lượt `Aggregate` (job định kỳ) **chỉ** ghi khi **có việc/lỗi** — lượt rỗng **không** tạo dòng, vẫn log + metric (NFR-007). ✅ As-built `W26-2` (`D-275`, `ReportingAggregationWorker.cs:61-172`, `NhatKyAggregate.cs`): **có việc** ⇒ 1 dòng/projection (`BanHang` khi `SoDongSuKien > 0 || SoDongTongHop > 0`, khoảng `TuNgay..DenNgay`, `WindowsTotal = SoNgay`; `TonKho` khi `SoAnhTonKho > 0`, `FromDate = ToDate = hôm nay (UTC+7)`, `WindowsTotal = 1`) ở `Succeeded`, ghi **trong cùng UoW**; **lỗi** ⇒ **đúng 1** dòng `Failed`/lượt ở UoW **riêng** (`LastErrorCode` = mã `BusinessException` hoặc tên kiểu); **rỗng/bỏ nhịp khoá** ⇒ **0** dòng (`Skipped` vẫn dự trữ). ⬜ kế hoạch `WP-32` lát `2c2` (`D-686`): dòng `BanHang` chỉ ghi khi có ô `(BusinessDate, Nguon)` thật sự được xoá–chèn (ô giống hệt bản đang lưu thì không ghi lại); `FromDate`/`ToDate` = ngày ghi đầu/ngày ghi cuối, `WindowsTotal` = ngày ghi cuối − ngày ghi đầu + 1, `RowsWritten` = số dòng fact đã ghi (được phép bằng `0`). Luật `TonKho` không đổi.

| Cột | Kiểu | Null? | Ý nghĩa |
|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính |
| `TenantId` | `uuid` | ✔ | `IMultiTenant` |
| `JobName` | `varchar(64)` | ✖ | `Rebuild` / `Reconcile` / `Aggregate` (CHECK `IN`) |
| `Projection` | `smallint` | ✖ | `0 = BanHang` · `1 = TonKho` (enum **lưu int**, `D-17`; **không** phải `ProjectionName` chuỗi) |
| `Status` | `smallint` | ✖ | `0 Queued · 1 Running · 2 Succeeded · 3 PartiallySucceeded · 4 Failed · 5 Skipped` (§3.1) |
| `FromDate` / `ToDate` | `date` | ✖ | khoảng ngày tường minh; CHECK `ToDate >= FromDate` |
| `WindowsTotal` / `WindowsDone` | `int` | ✖ | `>= 0` và `WindowsDone <= WindowsTotal` |
| `CheckpointDate` | `date` | ✔ | ngày **đã commit gần nhất**; `NULL` = chưa cửa sổ nào; CHECK nằm trong `[FromDate, ToDate]` |
| `RowsWritten` | `bigint` | ✖ | số dòng fact **đã ghi** (thay thế) — **không** phải `RowsUpserted`; `>= 0` |
| `Reason` | `varchar(512)` | ✖ | **NOT NULL**, `length(btrim) >= 10`; dòng **hệ thống** dùng hằng `RepRunLog.LyDoHeThong` (`"Đối chiếu theo yêu cầu"` / `"Tổng hợp định kỳ"`) |
| `RequestedBy` | `uuid` | ✔ | người yêu cầu; `NULL` = **dòng hệ thống** |
| `StartedAtUtc` / `FinishedAtUtc` | `timestamptz` | ✔ | mốc chạy |
| `HostName` / `CorrelationId` / `LastErrorCode` | `varchar` | ✔ | `128` / `64` / `64` |
| `AttemptNo` | `int` | ✖ | ⬜ `WP-33` (`D-719`): số lần chạy, `DEFAULT 0`, `BatDau` cộng 1; chủ cũ có số khác ⇒ `Reports:0015` |
| `IdempotencyKey` | `varchar(256)` | ✖ | **NOT NULL** — khoá theo §7.3 |

**Index & ràng buộc** (viết tay trong migration — EF **không** sinh được NND/partial)

| Loại | Cột | Mục đích |
|---|---|---|
| INDEX | `(TenantId, CreationTime)` | danh sách lượt chạy |
| **UNIQUE** (NND, **partial**) | `(TenantId, IdempotencyKey)` **`WHERE "RequestedBy" IS NOT NULL`** | gọi lại cùng khoảng + lý do ⇒ trả lần chạy cũ; **không** chặn dòng hệ thống (khoá theo `runId`) |
| **UNIQUE** (NND, partial) | `(TenantId, JobName, Projection)` **`WHERE "Status" IN (0, 1)`** | **một** lượt hoạt động cho mỗi `(job, projection)` — hàng rào DB, không phụ thuộc Redis |
| — | **KHÔNG** FK | D14 |

#### 5.2.5 Bảng `RepConsistencyChecks` — *lệch số phải LỘ RA (BR-012)* — ✅ **as-built `WP-26` (`W26-2`)**

Job **thay thế** theo ngày từ nguồn nên số liệu khớp tại thời điểm tổng hợp; bảng này **lộ lệch** khi nguồn đổi **sau** tổng hợp. Đối chiếu **KHÔNG** sửa số (`AutoCorrected` luôn `false`; sửa = mở kỳ + rebuild).

| Cột | Kiểu | Null? | Ý nghĩa |
|---|---|---|---|
| `Id` | `uuid` | ✖ | khoá chính |
| `TenantId` | `uuid` | ✔ | `IMultiTenant` |
| `FactDate` | `date` | ✖ | ngày bị lệch |
| `Projection` / `MismatchKind` | `smallint` | ✖ | `0 BanHang · 1 TonKho` / `0 SoDong · 1 DoanhThu · 2 SoChungTu · 3 AnhTonKho · 4 SuKienTre` |
| `FactKey` | `varchar(128)` | ✖ | NOT NULL + không rỗng; khuôn `{projection}:{yyyy-MM-dd}` |
| `ExpectedValue` / `ActualValue` | `numeric(18,4)` | ✔ | số nguồn / số read-model |
| `Delta` | `numeric(18,4)` | ✔ | `Actual − Expected` **chỉ khi cả hai vế có số**, ngược lại `NULL`; CHECK `("Delta" IS NULL) = ("ExpectedValue" IS NULL OR "ActualValue" IS NULL)` — **so bằng `Delta`**, **cấm** `==` trên `decimal` (`XC-001` BR-003) |
| `AutoCorrected` | `boolean` | ✖ | as-built luôn `false` |
| `DetectedByRunId` | `uuid` | ✔ | lượt chạy phát hiện |
| `DetectedAtUtc` | `timestamptz` | ✖ | |
| `ResolvedAtUtc` / `ResolvedBy` | `timestamptz` / `uuid` | ✔ | đánh dấu **đã xử lý**; **idempotent** (đã xử lý thì giữ nguyên); ⬜ đóng tự động do đối chiếu khớp ⇒ `ResolvedBy` trống (`D-696`) |

**Index & ràng buộc**

| Loại | Cột | Mục đích |
|---|---|---|
| INDEX | `(TenantId, FactDate)` | danh sách lệch theo ngày |
| INDEX | `(TenantId, ResolvedAtUtc)` | đếm dòng **chưa xử lý** (`ResolvedAtUtc IS NULL`) — NFR-004/TC-19 |
| **UNIQUE** (NND, **partial**) | `(TenantId, Projection, FactDate, MismatchKind, FactKey)` **`WHERE "ResolvedAtUtc" IS NULL`** | chống trùng dòng lệch **đang mở** mỗi nhịp; xử lý xong thì dòng mới được ghi lại |

> 📌 `MismatchKind.SuKienTre = 4` (sự kiện đến muộn) **dự trữ** — as-built `SoDoiChieu.KiemNgay` **chưa** phát; đường thay thế là chặn ghi vào kỳ `DaChot` bằng `0011`.

#### 5.2.6 Bảng `RepPeriodCloses` — *chốt kỳ (D8)* — ✅ **as-built `WP-26` (`W26-2`)**

| Cột | Kiểu | Null? | Ý nghĩa |
|---|---|---|---|
| `Id` / `TenantId` | `uuid` / `uuid` | ✖ / ✔ | `IMultiTenant` |
| `FromDate` / `ToDate` | `date` | ✖ | CHECK `ToDate >= FromDate` |
| `Status` | `smallint` | ✖ | `0 Mo · 1 DangChot · 2 DaChot · 3 DaMoLai` |
| `SnapshotHash` | `char(64)` | ✔ | SHA-256 hex; CHECK `Status = 2` ⇒ **đủ** `SnapshotHash` + `ClosedBy` + `ClosedAtUtc` |
| `CloseReason` | `varchar(512)` | ✖ | CHECK `length(btrim) >= 10` (`D-274`) |
| `ClosedBy` / `ClosedAtUtc` | `uuid` / `timestamptz` | ✔ | audit đóng |
| `ReopenedBy` / `ReopenReason` / `ReopenedAtUtc` | `uuid` / `varchar(512)` / `timestamptz` | ✔ | audit mở; CHECK `ReopenReason IS NULL OR length(btrim) >= 20` (`D-274`) |
| `IdempotencyKey` | `varchar(256)` | ✖ | **NOT NULL**; khoá `Report:PeriodClose:{tenant}:{from}:{to}` (§7.3) |

**Ràng buộc chống chồng kỳ (`D-171`) — as-built trong migration `20261126181842_Wp26_VanHanh_BaoCao`:**

- `CREATE EXTENSION IF NOT EXISTS btree_gist` + `EXCLUDE USING gist` (migration `:168-179`).
- Khoá **thứ hai** là `CASE WHEN "Status" = 2 THEN '000…0'::uuid ELSE "Id" END` ⇒ **chỉ** hai kỳ `DaChot` chồng nhau bị chặn; hai kỳ `Mo`/`DaMoLai` chồng nhau **hợp lệ** (`docDeviation #1`).
- `TenantId` nullable ⇒ `COALESCE("TenantId", '000…0'::uuid)`; `daterange("FromDate", "ToDate", '[]')` đóng hai đầu (UTC+7, `D-114` P4).
- **UNIQUE** (NND) `(TenantId, IdempotencyKey)` — chốt lại cùng khoảng **trả dòng cũ**.
- **Đã đạt 4 ca integration** (`PostgreSqlWp26VanHanhTests`: EX-1..EX-5 — constraint đích danh tồn tại; hai kỳ `DaChot` chồng ⇒ `23P01`; hai kỳ **liền kề** ⇒ nhận; `Mo` chồng `DaChot` ⇒ nhận). Không cần `fallback` `UNIQUE` + trigger.

#### 5.2.7 Bảng `RptFactSalesDocuments` — *fact cấp CHỨNG TỪ (grain = một chứng từ nguồn)* — ⬜ **kế hoạch `WP-34`** (`D-582` (4), `D-583` (1); additive sau biên bản ký 06/12/2026 — vào lô ký `gd3-3`)

| Cột | Kiểu | Null? | Nguồn / ý nghĩa | Ghi chú |
|---|---|---|---|---|
| `Id` / `TenantId` | `uuid` / `uuid` | ✖ / ✔ (DB) | `IGuidGenerator` / `ICurrentTenant` | `IMultiTenant`; index `NULLS NOT DISTINCT` |
| `Nguon` / `DocumentId` | `int` / `uuid` | ✖ | `NguonBaoCao` · `RetailBill.Id`/`Order.Id` | **grain**; tham chiếu mềm (D14) |
| `DocumentNumber` | `varchar(64)` | ✖ | số chứng từ | như `RptFactSalesLines` |
| `BusinessDate` / `OccurredAtUtc` | `date` / `timestamptz` | ✖ | **cùng** ngày đích với dòng fact của chứng từ | không tính ngày riêng |
| `DocumentDiscount` | `numeric(18,2)` | ✖ | chiết khấu **cấp chứng từ** (`ChungTuBanHangNguon.ChietKhauChungTu` ← `RetailBill.DiscountTotal`/`Order.DiscountTotal`, `AnhXaNguonBanHang.cs:46,85`) | CHECK `>= 0` |
| `LoyaltyDiscountAmount` | `numeric(18,2)` | ✔ | tiền điểm: `BanLe` = `RetailBill.PointsUsedAmount` (`RetailBill.cs:232`); `DonHang` = chưa có snapshot (`D-492` (1)(c)) ⇒ đơn có lần tiêu điểm ghi `NULL`, không có ghi `0` | CHECK `>= 0`; **`NULL` = "chưa có nguồn"**, **cấm** `0` thay "không biết" (`D-179`); đường biết đơn có tiêu điểm = `arch` DoR `WP-34`, chưa có ⇒ `NULL` mọi chứng từ `DonHang` |
| `ChannelCode` | `varchar(32)` | ✔ | `DonHang` = `Order.ChannelCode` (`Order.cs:19`), rỗng/khoảng trắng ⇒ `NULL`; `BanLe` = `NULL` | **cấm** sentinel (`D-180` (2)); **không** thêm cột kênh trên `RptFactSalesLines` (`D-583` (5)) |

**Index & bất biến:** **UNIQUE** (NND) `(TenantId, Nguon, DocumentId)`; chỉ chứng từ có ≥ 1 dòng fact; ghi bởi **cùng** job, **cùng** UoW, **cùng** tập chứng từ + `BusinessDate` với `RptFactSalesLines` (xoá–chèn theo ô `D-47`, một UoW/ngày `D-580`); theo `(BusinessDate, Nguon)`: `Σ DocumentDiscount = RptAggDailySales.DocumentDiscountTotal` và số dòng = `DocumentCount` (BR-REP-001-016, `TC-26`). Đọc từ module ngoài **chỉ** qua `IReportFactReader.GetSalesDocumentsAsync` (§7.3). Migration expand-only do EF sinh, một chủ migration.

> 📌 **Không có bảng fact theo giờ** (`D-174`): `RptFactSalesLines.OccurredAtUtc` đã có trên từng dòng fact ⇒ tổng hợp theo giờ là **truy vấn lúc đọc** `GROUP BY date_trunc('hour', "OccurredAtUtc")` (quy UTC+7 bằng `ReportingOptions.GioLechUtc`); **không** thêm bảng/job giờ ở GĐ3.

### 5.3 Ảnh tồn kho — nguồn và công thức (as-built)

`REP-001` **không** dựng fact luân chuyển (Opening/Inbound/Outbound/Closing) từ `StockLedgerEntry`. As-built chụp **ảnh trạng thái hiện tại** từ `InventoryItem` với 9–10 chiều (`OnHand`, `Reserved`, `Transferring`, `Shipping`, `Holding`, `Damaged`, `Warranty`, `WarrantyHolding`, `PreOrder`, `WaitingInbound`) — D-27, D-47 ⑦. Hai cột dẫn xuất:
`InWarehouse = OnHand − Transferring`; `Available = OnHand − Reserved − Transferring − Holding − Damaged`.

> ⚠️ **Hệ quả:** báo cáo **luân chuyển kho** theo lịch sử **không** thuộc `REP-001`; nếu `REP-003` cần thì đọc `StockLedger` (append-only) hoặc bổ sung fact riêng. **`Q1` đã đóng — `D-170`:** `INV-001` ghi **đúng hai** bút toán đối ứng (`TransferOut` kho nguồn + `TransferIn` kho đích, cùng `ReferenceLineId`, cùng UoW); `REP-003` phải tính `ClosingQty` **theo từng** `(WarehouseId, Sku)` = `OpeningQty + Σ QuantityDelta` của **chính kho đó**, đếm `TransferInQty`/`TransferOutQty` **riêng** (không cộng gộp một dòng net), **cấm** dùng `StockMovementType.Transfer` (=6, legacy) cho chứng từ mới, số lượng `numeric(18,3)` (D-31). **Việc chéo (cùng nhánh, ngoài `REP-001`):** `rep-003` §5.2 dòng 256 đang ghi `int` và `Transfer` ⇒ BA `REP-003` phải sửa theo `D-170` **trước** WP code `REP-003`; đây là **nợ** còn mở.

---

## 6. Hợp đồng API

### 6.1 Application Service

| Mục | Giá trị |
|---|---|
| Interface | `IReportAppService` — `modules/Reporting/eCommerce.Reporting.Application.Contracts` |
| Implementation | `ReportAppService` — `modules/Reporting/eCommerce.Reporting.Application` |
| `[Authorize]` | ⭐ **cấp CLASS** `[Authorize(eCommerceConsts.Permissions.Reports.Default)]` (`ReportAppService.cs:26`) — ABP **không** tự bảo vệ app service |
| Mapping | **map tay** (không AutoMapper) |

| Method (as-built) | Input (DTO) | Output (DTO) | Permission | Đọc |
|---|---|---|---|---|
| `GetDoanhThuAsync` | `DoanhThuInput` (`TuNgay?`, `DenNgay?`, `Nguon?`, `TheoThang`) | `BaoCaoDoanhThuDto` | `eCommerce.Reports` | `RptAggDailySales` ✅ |
| `GetTongQuanDonHangAsync` | `TongQuanDonInput` (`TuNgay?`, `DenNgay?`) | `TongQuanDonHangDto` | `eCommerce.Reports` | `OrdOrders` + `OrdOrderLines` (as-built đọc trực tiếp) |
| `GetTongQuanTonKhoAsync` | `TongQuanTonKhoInput` (`Ngay?`) | `TongQuanTonKhoDto` | `eCommerce.Reports` | ảnh tồn `RptFactInventorySnapshot` ✅ |
| `GetDashboardAsync` | — | `TongQuanDashboardDto` | `eCommerce.Reports` | `RptAggDailySales` + ảnh tồn ✅ |
| `ChayTongHopAsync` | `ChayTongHopInput` (`TuNgay?`, `DenNgay?`, `GhiAnhTonKho`) | `KetQuaTongHopDto` | `eCommerce.Reports.Aggregate` | ghi read-model ✅ |
| ✅ `IReportAdminAppService` (as-built `WP-26`) | `StartRebuild` · `ResumeRebuild` · `GetLanChay` · `GetLanChays` | `LanChayDto` / `LanChayPageDto` | `eCommerce.Reports.Rebuild` | `RepRunLogs` ✅ |
| ✅ `IReportAdminAppService` | `ClosePeriod` · `ReopenPeriod` · `GetKyChot` · `GetKyChots` | `KyChotDto` / `KyChotPageDto` | `eCommerce.Reports.PeriodClose` / `PeriodReopen` | `RepPeriodCloses` ✅ |
| ✅ `IReportAdminAppService` | `RunReconciliation` · `GetLechSo` | `KetQuaDoiChieuDto` (⬜ thêm số dòng đã đóng, `D-696` (5)) / `LechSoPageDto` | `eCommerce.Reports.Reconcile` | `RepConsistencyChecks` ✅ |

**Hợp đồng đọc** *(as-built — `IReportAppService`; `REP-002`/`REP-003`/`ACC-001` đọc qua API, **cấm** tự query bảng giao dịch)*

```csharp
namespace eCommerce.Reporting;

// As-built: modules/Reporting/eCommerce.Reporting.Application.Contracts
public interface IReportAppService
{
    Task<BaoCaoDoanhThuDto> GetDoanhThuAsync(DoanhThuInput input);
    Task<TongQuanDonHangDto> GetTongQuanDonHangAsync(TongQuanDonInput input);
    Task<TongQuanTonKhoDto> GetTongQuanTonKhoAsync(TongQuanTonKhoInput input);
    Task<TongQuanDashboardDto> GetDashboardAsync();
    Task<KetQuaTongHopDto> ChayTongHopAsync(ChayTongHopInput input);
}

public enum NguonBaoCao { BanLe = 0, DonHang = 1, TonKho = 2 }
```

> 📌 DTO thật: `BaoCaoDoanhThuDto` · `DiemDoanhThuDto` · `TongQuanDashboardDto` · `KetQuaTongHopDto` (`modules/Reporting/eCommerce.Reporting.Application.Contracts/ReportingDtos.cs`). `WatermarkSnapshot`/`ReportGroupBy`/`AsOfUtc`/`LagSeconds`/`IsStale` là **kế hoạch GĐ3** (D7) — as-built dùng `DaTongHop`/`DaCoDuLieu` + `ReportingConsts.DinhNghiaDoanhThu`.

### 6.2 REST endpoint (as-built — `/api/v1/reports/**`)

| Method | Route | Quyền | Mô tả | Trạng thái |
|---|---|---|---|---|
| `GET` | `/api/v1/reports/revenue` · `orders/summary` · `inventory/summary` · `dashboard` | `eCommerce.Reports` | báo cáo doanh thu / đơn / tồn kho / dashboard (đọc read-model) | ✅ as-built (`ReportsController.cs:37-56`) |
| `POST` | `/api/v1/reports/aggregate` | `eCommerce.Reports.Aggregate` | tổng hợp lại (ghi read-model) | ✅ as-built (`:64`) |
| `POST` | `/api/v1/reports/rebuild` | `eCommerce.Reports.Rebuild` | tạo lượt rebuild (xếp hàng) | ✅ `WP-26` (`:75`) |
| `POST` | `/api/v1/reports/rebuild/{runId}/resume` | `eCommerce.Reports.Rebuild` | chạy tiếp từ checkpoint | ✅ `WP-26` (`:82`) |
| `GET` | `/api/v1/reports/rebuild/{runId}` · `/rebuilds` | `eCommerce.Reports` | đọc lượt chạy (1 / danh sách) | ✅ `WP-26` (`:89,94`) |
| `POST` | `/api/v1/reports/period-close` | `eCommerce.Reports.PeriodClose` | chốt kỳ (từ chối khi còn lệch `0014`, cờ mốc giao tắt `0021`, kỳ chưa kết thúc `0002`) | ✅ `WP-26` (`:99`) |
| `POST` | `/api/v1/reports/period-close/{id}/reopen` | `eCommerce.Reports.PeriodReopen` | mở lại kỳ (lý do ≥ 20) | ✅ `WP-26` (`:105`) |
| `GET` | `/api/v1/reports/period-close/{id}` · `/period-closes` | `eCommerce.Reports` | đọc kỳ chốt (1 / danh sách) | ✅ `WP-26` (`:114,119`) |
| `POST` | `/api/v1/reports/reconciliation` | `eCommerce.Reports.Reconcile` | đối chiếu nguồn ↔ read-model (**ghi** dòng lệch) | ✅ `WP-26` (`:124`) |
| `GET` | `/api/v1/reports/consistency-checks` | `eCommerce.Reports` | danh sách dòng lệch | ✅ `WP-26` (`:130`) |

**Response mẫu (rút gọn — theo `DiemDoanhThuDto`)**

```json
{
  "tuNgay": "2026-10-01",
  "denNgay": "2026-10-13",
  "daTongHop": true,
  "dinhNghiaTien": "Doanh thu = Σ thành tiền dòng (CHƯA gồm VAT) − chiết khấu chứng từ. CHƯA trừ hàng trả lại; hoá đơn đã huỷ và đơn đã huỷ KHÔNG được tính.",
  "diem": [
    { "nhan": "2026-10-13", "tuNgay": "2026-10-13", "denNgay": "2026-10-13",
      "doanhThuBanLe": 128400000, "doanhThuDonHang": 47200000, "tongDoanhThu": 175600000, "tienVat": 14048000, "soChungTu": 57 }
  ]
}
```

> ⚠️ **`daTongHop = false` ≠ `0`:** chưa chạy tổng hợp là **chưa biết**, không phải "không bán được" (D7). Báo cáo này không có lãi gộp; lãi gộp đọc ở `GET /api/v1/reports/gross-margin` ([`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) §6.1).

**Mã lỗi nghiệp vụ** (as-built — `ReportingErrorCodes`)

| Mã | Hằng | Khi nào |
|---|---|---|
| `eCommerce:Reports:0001` | `NguonKhongHopLe` | Dùng nguồn không hợp lệ (vd `TonKho` cho sổ doanh thu) |
| `eCommerce:Reports:0002` | `KhoangKhongHopLe` | `từ > đến`; hoặc chốt kỳ có `ToDate` ≥ hôm nay (UTC+7), tức kỳ chưa kết thúc (§3.3, `D-712`; người ký chữ này ở `D-732`) ⇒ **`400`** |
| `eCommerce:Reports:0003` | `KhoangQuaDai` | Khoảng > **366 ngày** một lượt ⇒ chia nhỏ |
| `eCommerce:Reports:0004` | `DoanhThuAm` | Chiết khấu chứng từ > tổng tiền dòng ⇒ doanh thu âm (**không** làm tròn về 0 — D-48 ⑤) |
| `eCommerce:Reports:0005` | `DongMoCoi` | Dòng không thuộc chứng từ đang xét (lỗi ghép dữ liệu) |
| `eCommerce:Reports:0006` | `TonKhoAm` | Ảnh tồn kho có chiều **âm** (dữ liệu kho sai từ trước) |
| `eCommerce:Reports:0007` | `ChuaTongHop` | Chưa có lượt tổng hợp cho khoảng ngày hỏi (báo cáo **rỗng**, không phải `0`) |
| `eCommerce:Reports:0008` | `DongTrung` | Một dòng nguồn xuất hiện **hai lần** trong cùng lượt ⇒ doanh thu nhân đôi |
| `eCommerce:Reports:0009` | `ChungTuKhongCoDong` | Chứng từ có chiết khấu nhưng **không** có dòng nào |
| `eCommerce:Reports:0010` | `LanChayKhongTonTai` | `runId`/`periodId` không có (hoặc khác tenant) ⇒ **`404`** |
| `eCommerce:Reports:0011` | `KyDaChot` | Khoảng ngày giao kỳ `DaChot` (rebuild/ghi bị chặn) ⇒ **`409`** |
| `eCommerce:Reports:0012` | `KyChongLan` | Hai kỳ `DaChot` chồng nhau (`23P01` ở DB) ⇒ **`409`** |
| `eCommerce:Reports:0013` | `KhongHoTroRebuild` | Rebuild `TonKho` cho ngày **quá khứ** / projection không hỗ trợ (`D-272`) ⇒ **`400`** |
| `eCommerce:Reports:0014` | `ConLechChuaXuLy` | Chốt kỳ khi còn `RepConsistencyCheck` **mở** ⇒ **`409`** |
| `eCommerce:Reports:0015` | `ChuyenTrangThaiKhongHopLe` | Chuyển trạng thái sai (máy trạng thái §3.1/§3.3) ⇒ **`409`** |
| `eCommerce:Reports:0016` | `ThieuLyDo` | Lý do rỗng/ngắn hơn ngưỡng **10/20/10** (`D-274`) ⇒ **`400`** |
| `eCommerce:Reports:0017` | `CheckpointKhongCo` | Chạy tiếp khi `CheckpointDate` **rỗng** ⇒ **`409`** |
| `eCommerce:Reports:0021` | `ChotKyKhiCoMocGiaoTat` (`WP-32` lát 2d2b) | Chốt kỳ khi cờ `Reporting:DonHangTheoMocGiao` tắt (§3.3, `D-705`) ⇒ **`409`**. `0018`–`0020` đã giữ chỗ ở `rep-002` §6.4 |
| `eCommerce:*` (khoá) | `KhongGianhDuocKhoa` | Không giành được khoá phân tán (§8.2) khi người dùng gọi thao tác ghi ⇒ **`409`** |

> 📌 Bằng chứng: `modules/Reporting/eCommerce.Reporting.Domain/ReportingErrorCodes.cs:14-66`; map HTTP ở `src/eCommerce.HttpApi.Host/eCommerceHttpApiHostModule.cs:405-422` (`0013`/`0016` → `400`; `0011`–`0015`/`0017` → `409`; `0010` → `404`). Mọi mã **phải** được map sang HTTP status ở Host (`AbpExceptionHttpStatusCodeOptions`), nếu không ABP trả `403` (bài học `INV-003` `0042`).

### 6.3 ⚠️ Không có write endpoint nào trên bảng fact

**Cố ý.** Bảng fact **chỉ** được ghi bởi job/projection. **Không** expose API `POST /sales-fact`.
Lý do: một bảng số liệu sửa tay được thì **không còn** là read-model — và mọi báo cáo dựa trên nó mất giá trị kiểm chứng.
Muốn sửa số liệu ⇒ **mở kỳ + rebuild** (đường có audit).

---

## 7. Sự kiện, tích hợp ngoài & idempotency

### 7.1 Nguồn dữ liệu (as-built — batch đọc bảng, không tiêu thụ ETO)

**Không có bảng ETO tiêu thụ.** As-built (`D-47`) **không** cập nhật tăng dần theo sự kiện; job tổng hợp **đọc thẳng bảng nguồn** theo cửa sổ ngày (`TongHopBaoCaoService.TinhNgayAsync`, `TongHopBaoCaoService.cs:248-327`):

| Nguồn | Bảng | Lọc | `NguonBaoCao` |
|---|---|---|---|
| POS (`D-18`/`D-42`) | `RetailBill` / `RetailBillLine` | `Status == Completed` | `BanLe = 0` |
| Đơn giao vận (kể cả đơn sàn) | `Order` / `OrderLine` | `!IsCancelled` | `DonHang = 1` |
| Tồn kho (`D-27`) | `InventoryItem` | — (chụp ảnh) | `TonKho = 2` |

> 📌 v0.1 từng đề xuất đường **sự kiện tăng dần** (`OrderPlacedEto`, `OrderStatusChangedEto`, `PaymentSucceededEto`, `Stock*Eto`) + `AggregateVersion` + DLQ `OutOfOrder`. `D-47` đã **thay bằng** batch **thay thế theo `(ngày, nguồn)`** ⇒ bảng ETO của v0.1 **không còn hiệu lực** (xem "Đối chiếu mô hình Nhanh" cuối tài liệu).

> 🚨 **Thuế KHÔNG tính lại theo cấu hình hiện tại:** số thuế đã **chốt** vào dòng (`TaxAmount`/`VatAmount`). Thay đổi cấu hình thuế (`XC-006` D3/BR-002) **không** làm đổi chứng từ cũ ⇒ read-model phản chiếu đúng số đã chốt (thành tiền dòng đơn **trừ** `TaxAmount` — D-48 ③).

### 7.2 Sự kiện / webhook nhận vào từ **bên ngoài**

**Không áp dụng — lý do:** `REP-001` **không** nhận webhook của NCC nào. Job tổng hợp **đọc bảng nội bộ** (`RetailBill*`, `Order*`, `InventoryItem`).
Mọi biên vào từ ngoài (webhook sàn `SAL-005`, IPN `PaymentHub`, webhook vận đơn `SHP-002`) **đã** được chống trùng ở tầng module đó
(`XC-002` §7.2) **trước khi** ghi bảng nguồn. `REP-001` **thừa hưởng** tính idempotent đó, **không** dựng lại.

> ⚠️ **Nhưng phải ghi rõ hệ quả chất lượng dữ liệu:** `REP-001` phản chiếu dữ liệu từ `SHP-*`, mà `SHP-*` có **hai cảnh báo bảo mật/độ tin cậy đã biết**:
> 1. **`SHP-002` / `SHP-004` — webhook GHTK KHÔNG có HMAC.** GHTK chỉ có `hash` trên URL ⇒ không xác thực được nguồn gọi.
>    Biện pháp bù đã chốt ở `docs/implementation-plan.md:425`: **IP allowlist + đối soát chủ động**. Với Reporting, hệ quả là:
>    trạng thái vận đơn/COD từ GHTK **có thể bị giả** ⇒ **cấm** dùng dữ liệu GHTK làm **nguồn sự thật duy nhất** cho báo cáo COD;
>    báo cáo COD phải kèm `REC-003` (đối soát file Excel theo "phiên").
> 2. **`SHP-003` — đổi COD ở GHN cần OTP** (xem `docs/implementation-plan.md:426`). Nghĩa là thay đổi số tiền thu hộ **không** thể hoàn tất
>    tự động ⇒ read-model COD **phải** có trạng thái "chờ xác nhận OTP" và **không** được cộng vào doanh thu thu hộ cho tới khi xác nhận.
>
> 📌 Hai cảnh báo này **thuộc** `SHP-002/003/004`, **không** thuộc `REP-001`. **`Q6` đã đóng — `D-173`:** `REP-001` **không** thêm bảng/cột/job COD; số COD (khi báo cáo cần) lấy từ bảng đối soát `REC-003` (`D-121`/`D-123`), **chỉ** dùng dòng **đã khớp/đã xử lý**, dòng chưa đối soát mang cờ `CodUnreconciled` ở `REP-003` và **không** cộng vào doanh thu; số "chờ OTP" của GHN **không** phải nguồn sự thật. Dòng này **không** tạm duyệt `REC-003` (vẫn đỏ cứng hồ sơ §2.1).

### 7.3 Gọi API ra ngoài

**Không áp dụng — lý do:** `REP-001` **không** gọi NCC nào. Nó đọc DB nội bộ và ghi DB nội bộ.
Đường "ra ngoài" duy nhất là **file xuất kế toán**, và việc đó do `ACC-001` làm — đọc qua hợp đồng chỉ đọc `IReportFactReader` (in-process, 0 route, 0 permission — `D-183`), **không** qua `IReportAppService`.
`IReportFactReader.GetPeriodAsync` = đường đọc **trạng thái kỳ** duy nhất cho module ngoài (`D-581`); `IReportFactReader.GetSalesDocumentsAsync` = đường đọc **số cấp chứng từ** (chiết khấu, tiền điểm, `ChannelCode` — §5.2.7) cho module ngoài (`D-582`, `D-583`). `IReportFactReader.GetDailySalesAsync` = đường đọc **doanh thu ngày × nguồn** (`RptAggDailySales`: `Revenue`, `DocumentDiscountTotal`, `DocumentCount`) cho module ngoài — `Revenue` là `RevenueNet` của `REP-002` (`D-574`), `ACC-001` đối chiếu BR-08 (i) (`D-585`). ⬜ Kế hoạch `WP-34` — hôm nay 0 symbol `IReportFactReader`.

**Idempotency key**

| Đối tượng | Cách sinh khoá | ⚠️ Lưu ý |
|---|---|---|
| Job tổng hợp theo mốc | Khoá `report:tong-hop` + unique `(TenantId, Nguon, SourceLineId)` + **thay thế theo ngày** | Chạy lại cùng ngày ⇒ cùng số dòng, **không** nhân đôi (D-47 ①) |
| Rebuild (as-built `WP-26`) | `Report:Rebuild:{projection}:{tenant}:{from}:{to}:{sha256(reason.Trim())}` — `projection` = `ban-hang`/`ton-kho`, `tenant` = GUID hoặc `host`, hash **hex thường** (`RepIdempotency.cs:15-16`) | Gọi lại **cùng khoảng + cùng lý do** ⇒ trả lần chạy cũ (`AlreadyRequested`); unique **partial** `WHERE "RequestedBy" IS NOT NULL` |
| Chốt kỳ (as-built) | `Report:PeriodClose:{tenant}:{from}:{to}` (`RepIdempotency.cs:19-20`) | Chốt lại cùng kỳ ⇒ **tái dùng** dòng (kể cả sau mở lại), **không** tạo kỳ trùng |
| Đối chiếu — **dòng hệ thống** (as-built) | `Report:Reconcile:{tenant}:{projection}:{runId}` (`RepIdempotency.cs:23-24`) | Khoá theo **lượt** ⇒ chạy lại cùng khoảng **không** `23505`; unique partial bỏ qua dòng `RequestedBy IS NULL` |
| Tổng hợp định kỳ — **dòng hệ thống** (as-built `D-275`) | `Report:AggregateRun:{tenant}:{projection}:{runId}` (`RepIdempotency.cs:27-28`) | **Dùng thật**: worker ghi 1 dòng/projection khi **có việc** (một `runId`/lượt) + 1 dòng `Failed`/lượt khi lỗi — mỗi lượt `runId` mới nên không `23505` |

> 📌 **Vì sao dòng hệ thống dùng khoá theo `runId`:** nếu dùng khuôn khoá theo **khoảng ngày**, lượt đối chiếu thứ hai cùng khoảng sẽ `23505` (đã thấy trên PG17) — `docDeviation #10`. Đối chiếu không chỉ định projection ghi **2** dòng (mỗi `Projection` một dòng) — `ReportAdminAppService.cs:394-425`.

> 📌 **Vì sao job phải idempotent:** người dùng gọi tổng hợp lại (hoặc job nền chạy lại sau khi đứt) là **chuyện thường**.
> Hàng rào đúng là **unique index** `(TenantId, Nguon, SourceLineId)` **+ xoá-và-ghi-lại theo ngày** (`TongHopBaoCaoService.cs:154-166`), khoá phân tán chỉ là tối ưu (D-47 ①).

---

## 8. Bất biến & xử lý đồng thời

### 8.1 Bất biến & Business Rules

| Mã | Bất biến / quy tắc (phát biểu **kiểm chứng được**) | Cơ chế bảo vệ | Test |
|---|---|---|---|
| **BR-REP-001-001** | Read-model **thuộc sở hữu** module `Reporting`; **chỉ** job/tổng hợp được ghi. Không app service nào ghi trực tiếp | Không có write endpoint (§6.3) + `[Authorize]` cấp class | TC-13 |
| **BR-REP-001-002** | 🚨 **Cấm** báo cáo/API đọc query **bảng giao dịch** để lấy **số liệu đã tổng hợp**; **chỉ** job tổng hợp được đọc nguồn. **Ngoại lệ as-built có kiểm:** `GetTongQuanDonHangAsync` đọc thẳng `OrdOrders`/`OrdOrderLines` (chỉ đọc, tenant filter giữ nguyên) vì chưa có read-model cho phân bố trạng thái đơn; mọi truy vấn bảng giao dịch **khác** ⇒ TC-02 đỏ | Test quét mã nguồn `TC-02` (allow-list **đúng một** method) | **TC-02** |
| **BR-REP-001-003** | Mọi entity read-model là `IMultiTenant` + query filter | `IMultiTenant` + index `NULLS NOT DISTINCT` | TC-06, TC-20 |
| **BR-REP-001-004** | Tiền `numeric(18,2)`; **số lượng `numeric(18,3)`**; **cấm** `double`/`float`; **cấm** so tiền bằng `==` — so `Delta` | Kế thừa `XC-001` BR-003/BR-008; cột theo §5.2 | TC-14 |
| **BR-REP-001-005** | Ghi **idempotent** theo unique `(TenantId, Nguon, SourceLineId)` + **thay thế theo `(ngày, nguồn)`**: chạy lại N lần ⇒ cùng số dòng, số liệu **không đổi** | UNIQUE index + `DELETE`/`INSERT` theo ngày (D-47 ①) | **TC-03**, TC-11 |
| **BR-REP-001-006** | Mỗi nguồn **phải** có dòng `RptWatermarks`; mốc **chỉ tiến**, cập nhật **sau** khi ngày đó ghi xong | Code (D-47 ⑤) + test `TC-05` | **TC-05** |
| **BR-REP-001-007** | Mọi job tổng hợp chạy dưới **khoá phân tán** `report:tong-hop`; không giành được ⇒ ném `KhongGianhDuocKhoa` (không chạy chồng) | `IAbpDistributedLock` (`XC-003`) | TC-04 |
| **BR-REP-001-008** | Mọi thao tác ghi đi qua **Unit of Work**; từng ngày commit rồi mới sang ngày sau | `TongHopBaoCaoService.cs:150-166` (D-47 ②) | TC-09 |
| **BR-REP-001-009** | **Thay thế theo `(ngày, nguồn)`**: dòng cũ của ngày bị xoá rồi ghi lại; **cấm** xoá lẻ ngoài lượt thay thế | Code + test quét `TC-16` | TC-16 |
| **BR-REP-001-010** | 🚨 **Một chiều**: module nguồn (`Sales`, `Pos`, `Inventory`, `Catalog`) **cấm** tham chiếu entity/bảng của `Reporting` | Test reflection quét assembly nguồn | **TC-15** |
| **BR-REP-001-011** | Rebuild/backfill **bắt buộc**: quyền riêng (`Reports.Rebuild`), `FromDate`/`ToDate`, `Reason` ≥ 10, audit + nhật ký `RepRunLogs` | `D10` + §5.2.4 + `ReportAdminAppService.cs:79-124` | TC-10, TC-22 |
| **BR-REP-001-012** | Lệch giữa nguồn và read-model **phải lộ ra**: `RepConsistencyChecks` + metric + log ≥ `Warning`; **cấm** nuốt im lặng. Lệch thấy lúc chốt kỳ phải được đếm **trước** khi chốt (`D-695`). Dòng lệch đóng tự động khi đối chiếu lại so được và khớp; không so được thì giữ mở (`D-578`, `D-696`) | `SoDoiChieu` + `ReportAdminAppService.cs:401-545` (`XC-005` BR-013); ⬜ hai câu cuối: `WP-32` lát `2b2` (code hôm nay đếm trước khi lưu `:245-252`, và không đóng dòng nào `:510-513`) | **TC-05**, TC-19, **TC-27**, **TC-28** |
| **BR-REP-001-013** | Chạy lại **cùng ngày** ⇒ **không** nhân đôi (thay thế theo ngày — thay cho version guard của v0.1) | `DELETE`/`INSERT` (D-47 ①) | **TC-03b**, TC-18 |
| **BR-REP-001-014** | **"Chưa tổng hợp" ≠ 0**: phản hồi mang `DaTongHop`/`DaCoDuLieu`; `AsOfUtc`/`LagSeconds`/`IsStale` **bổ sung sau** | D7 + test `TC-17` | **TC-17** |
| **BR-REP-001-015** | **Cấm** dựng SQL bằng nối chuỗi; nhóm/sắp xếp **chỉ** nhận tập **đóng** (enum). **Cấm** PII/token trong bảng read-model | D11 + enum; test quét `TC-21` | **TC-21** |
| **BR-REP-001-016** | ⬜ *(kế hoạch `WP-34`, `D-582` (4))* `RptFactSalesDocuments` ghi **cùng** job/UoW/tập chứng từ/`BusinessDate` với `RptFactSalesLines`; theo `(BusinessDate, Nguon)`: `Σ DocumentDiscount = RptAggDailySales.DocumentDiscountTotal` **và** số dòng = `DocumentCount`; chạy lại **không** nhân đôi; `LoyaltyDiscountAmount` **không** được `0` thay "không biết" (`NULL`); `BanLe` ⇒ `ChannelCode = NULL` (0 sentinel) | UNIQUE (NND) `(TenantId, Nguon, DocumentId)` + CHECK `>= 0` + xoá–chèn theo ô (§5.2.7) | **TC-26** |

### 8.2 Xử lý đồng thời

| # | Tình huống | Cơ chế |
|---|---|---|
| 1 | 2 instance cùng chạy job tổng hợp cho cùng tenant | Khoá `report:tong-hop` (`TongHopBaoCaoService.cs:44,112`) |
| 2 | Job tổng hợp chạy lại **cùng ngày** | `DELETE` toàn bộ dòng ngày rồi `INSERT` — cùng số dòng, **không** nhân đôi (D-47 ①) |
| 3 | Người dùng gọi tổng hợp thủ công khi job nền đang chạy | Cùng khoá `report:tong-hop`; không giành được ⇒ `KhongGianhDuocKhoa` (`TongHopBaoCaoService.cs:112-118`) |
| 4 | Job ghi trong khi người dùng đọc báo cáo | Đọc thấy phiên bản **đã commit**; ghi theo ngày không khoá cả bảng |
| 5 | Hai nguồn cùng ngày | Tổng hợp chung một lượt; `RptAggDailySales` unique `(TenantId, BusinessDate, Nguon)` |
| 6 | **Redis chết** | Fail-open: job vẫn chạy; DB (unique index + thay thế theo ngày) là hàng rào cuối (D-47 ①, `XC-003` D2) |
| 7 | Người dùng **chốt kỳ** trong khi job đang chạy | Khoá `report:period-close:{tenant}` (chờ **2 s**); rebuild dùng khoá **khác** nên không chặn; ghi vào kỳ `DaChot` ⇒ `0011` (`WP-26`) |
| 8 | Job **đứt** giữa đường rồi chạy lại | Mốc `RptWatermarks.LastAggregatedDate` (chỉ tiến) + chạy tiếp từ mốc |

**Khoá phân tán dùng trong feature** *(tên chính xác — as-built dùng `report:`; **không** tự thêm tiền tố `ecommerce:` vì `AbpDistributedLockOptions.KeyPrefix` đã thêm — `TongHopBaoCaoService.cs:41-44`)*

| Tên khoá | Phạm vi | Vì sao cần | Trạng thái / TTL |
|---|---|---|---|
| `report:tong-hop` | toàn cục (một lượt) | một lượt tổng hợp tại một thời điểm (D-47 ⑥) | ✅ as-built; `TryAcquire` chờ **2 s** (`TongHopBaoCaoService.cs:112`) |
| `report:rebuild:{tenant}:{projection}` | tenant + projection | rebuild nặng, không chạy chồng; **không** chặn job toàn cục | ✅ as-built; worker chờ **30 s**, bận ⇒ giữ `Queued` (`ReportRebuildWorker.cs:102-110`; `ReportingLockKeys.Rebuild:15-16`) |
| `report:period-close:{tenant}` | tenant | 2 người không chốt/mở kỳ cùng lúc | ✅ as-built; chờ **2 s** (`ReportAdminAppService.cs:187-188, 264-265`) |
| `report:reconciliation:{tenant}` | tenant | 2 lượt đối chiếu không chạy chồng | ✅ as-built; chờ **2 s** (`ReportAdminAppService.cs:327-328`) |
| khoá giao dịch PostgreSQL *đối chiếu* — **exclusive** (`pg_advisory_xact_lock`, không phải khoá Redis) | tenant | `POST /reconciliation` và lần đối chiếu lại trong chốt kỳ không ghi/đóng dòng lệch cùng lúc; giữ tới lúc commit, trong khi khoá Redis `report:reconciliation` nhả trước commit (`D-696` (4)) | ⬜ kế hoạch `WP-32` lát `2b2`; chờ **2 s**, hết hạn ⇒ `eCommerce:Lock:0001`; chốt kỳ xin khoá này **sau** khoá kỳ chốt |

> 📌 **Hai mức chờ khác nhau là có chủ đích** (`docDeviation #3`/`#9`): `report:tong-hop` giữ **2 s** (nhịp 15 phút, bỏ lượt là chuyện thường); `report:rebuild` chờ **30 s** (lượt dài, không muốn bỏ ngay). Đây là **hai khoá khác nhau**, không phải cùng một khoá với hai timeout.

> ⚠️ **Nhắc lại `XC-003` D2:** mất Redis ⇒ **mất khoá**, nhưng bất biến *"chạy lại không nhân đôi"* vẫn **đúng** nhờ **unique index** + **thay thế theo ngày** (D-47 ①).

**Idempotency key:** xem §7.3 (bảng đầy đủ).

### 8.3 Bảng ánh xạ module → đoạn khoá

| Module / project | Đoạn khoá |
|---|---|
| `modules/Reporting/*` | `report` cho **khoá phân tán** (`report:tong-hop` · `report:rebuild:*` · `report:period-close:*` · `report:reconciliation:*`); `Report` cho **khoá idempotency** (`Report:Rebuild:*` · `Report:PeriodClose:*` · `Report:Reconcile:*` · `Report:AggregateRun:*`) — **không** tiền tố `ecommerce:` |

> 📌 Tên khoá as-built dùng tiền tố `report:`; khi cập nhật bảng ánh xạ `XC-003` §5 thì ghi nhận đúng tiền tố này (quy tắc vàng: sửa tài liệu trước).

---

## 9. Phân quyền

| Permission | Nhóm | Method / route | Trạng thái |
|---|---|---|---|
| `eCommerce.Reports` (`Reports.Default`) | Reports | `GET /api/v1/reports/**` (đọc read-model) | ✅ as-built (`ReportAppService.cs:26`, `eCommerceConsts.cs:340-343`) |
| `eCommerce.Reports.Aggregate` | Reports | `POST /api/v1/reports/aggregate` (**ghi** read-model) | ✅ as-built (`ReportAppService.cs:254`) |
| `eCommerce.Reports.Rebuild` | Reports | `POST …/rebuild` · `POST …/rebuild/{runId}/resume` | ✅ `WP-26` (`D-270`; `ReportAdminAppService.cs:79,127`) |
| `eCommerce.Reports.PeriodClose` | Reports | `POST …/period-close` | ✅ `WP-26` (`:177`) |
| `eCommerce.Reports.PeriodReopen` | Reports | `POST …/period-close/{id}/reopen` | ✅ `WP-26` (`:253`) |
| `eCommerce.Reports.Reconcile` | Reports | `POST …/reconciliation` | ✅ `WP-26` (**thêm mới** — `D-270`; `:319`) |

> 📌 **4 quyền hẹp là CON của `Reports.Default`** (`D-270`): `ReportsController` + `ReportAdminAppService` có `[Authorize(Reports.Default)]` cấp class ⇒ ASP.NET **AND** hai attribute. Chỉ cấp role **`admin` tenant** (qua `DbMigrator`, `IdentityDataSeedContributor.cs:105`); **không** cấp role khác. Khai **2 nơi** (hằng + `AddChild` — `eCommercePermissionDefinitionProvider.cs:196-204`); thiếu 1 nơi ⇒ `403` kể cả `admin` (`XC-004` D2).

> 📌 **Quyền báo cáo tách riêng** vì báo cáo là số liệu **toàn tenant** cho người có `eCommerce.Reports` — **chưa** áp phạm vi dữ liệu `D-46` (`ReportAppService.cs:20-22`).

**Cách khai báo (bắt buộc, theo khuôn có sẵn):**

| Việc | File | Lưu ý |
|---|---|---|
| Khai hằng số permission | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:340-361` (`Permissions.Reports`) | ✅ `Default` · `Aggregate` · `Rebuild` · `PeriodClose` · `PeriodReopen` · `Reconcile` |
| Đăng ký permission | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs` | 🚨 **BẮT BUỘC**: permission không được định nghĩa ⇒ ABP luôn từ chối ⇒ `403` kể cả admin |
| `[Authorize]` cấp class | `modules/Reporting/eCommerce.Reporting.Application/ReportAppService.cs:26` · `ReportAdminAppService.cs:24` | ⭐ **BẮT BUỘC** — lỗi đã xảy ra thật ở `ChannelAppService` |

> 📌 **Ghi chú kế thừa:** `XC-004` yêu cầu **test quét mã nguồn** chứng minh mọi `*AppService` có `[Authorize]` cấp class
> (`docs/implementation-plan.md:170`). `ReportAppService` **phải** nằm trong phạm vi test đó.

---

## 10. UI Mockup & mapping dữ liệu

**Có UI** (thuộc `eCommerce.Web`, do `WEB-*` thực thi). Ba màn hình.

| Vùng UI | Thành phần | Dữ liệu hiển thị | Nguồn (DTO) | Quy tắc |
|---|---|---|---|---|
| **Báo cáo doanh thu** | bảng + biểu đồ | `BusinessDate`, `Nguon`, `Revenue`, `LineAmountTotal`, `DocumentDiscountTotal`, `VatTotal`, `Quantity` | `BaoCaoDoanhThuDto` / `DiemDoanhThuDto` | đọc `RptAggDailySales`; in nguyên `ReportingConsts.DinhNghiaDoanhThu`; tổng = Σ dòng (chỉ số cộng được) |
| **Báo cáo tồn kho** | bảng | `SnapshotDate`, `WarehouseId`, `Sku`, `OnHand`, `Reserved`, `Available`, `InWarehouse` (… 9–10 chiều) | `TongQuanTonKhoDto` / `DongTonKhoDto` | đọc `RptFactInventorySnapshots` — **ảnh mới nhất**, **không** phải lịch sử (D-47 ⑦) |
| **Banner "chưa tổng hợp"** | dòng chữ | "Báo cáo chưa được tổng hợp" khi `DaTongHop = false` | `DaTongHop`/`DaCoDuLieu` | ⭐ `0` ≠ "chưa tổng hợp"; **cấm** hiện `0` khi chưa chạy (D7) |
| **Banner tuổi dữ liệu** — ⬜ kế hoạch | chip màu | `asOfUtc` · `lagSeconds` · `isStale` | *(chưa có — D7 bổ sung)* | ⬜ kế hoạch GĐ3 |
| **Màn hình vận hành + chốt kỳ** — ⬜ FE (BE ✅ `WP-26`) | bảng + nút | `RepRunLog` · `RepConsistencyCheck` · `RepPeriodClose` | `LanChayPageDto` · `LechSoPageDto` · `KyChotPageDto` (§6.2) | ⬜ UI thuộc `WEB-*`; API đã có |

> 📌 **Ghi rõ chênh lệch (bắt buộc theo `design-doc-guidelines.md` §5 quy tắc 9):**
> 1. **`0` ≠ "chưa tổng hợp".** As-built trả `DaTongHop`/`DaCoDuLieu`; `AsOfUtc`/`LagSeconds`/`IsStale` là **kế hoạch GĐ3** (D7).
> 2. **Tổng theo nhóm ≠ Σ dòng hiển thị** khi có bộ lọc. UI **phải** ghi *"đang lọc: N/M dòng"*.
> 3. **VAT là số đã chốt vào chứng từ** (`VatAmount`/`VatPercent`), không tính lại theo cấu hình hiện tại (`XC-006` BR-002).
> 4. **Bảng fact chưa có cột giá vốn** ⇒ lãi gộp **chưa** tính được; **cấm** hiện lãi gộp như số thật (D-114 P2, còn nợ).

**Trạng thái rỗng:** khi read-model **chưa có dòng nào** (lần đầu, chưa chạy job) ⇒ hiện hướng dẫn *"Dữ liệu tổng hợp chưa được khởi tạo — chạy tổng hợp (`POST /api/v1/reports/aggregate`)"*,
**không** hiện bảng trống, và **không** hiện lỗi (đây **không phải** lỗi — theo nguyên tắc *"không có dữ liệu ≠ lỗi"*).

---

## 11. Migration & seed

| Mục | Nội dung |
|---|---|
| Migration (as-built) | `20261104033300_Wp08_BaoCao_Reporting` — `src/eCommerce.EntityFrameworkCore/Migrations/20261104033300_Wp08_BaoCao_Reporting.cs` |
| Bảng đã tạo | **8 bảng `Rpt*`**: `RptFactSalesLines`, `RptAggDailySales`, `RptFactInventorySnapshots`, `RptWatermarks`, `RptDimDates`, `RptDimProducts`, `RptDimStores`, `RptDimStaffs` (§5.2) |
| `DbSet` | ✅ đã khai đủ 8 trên `eCommerceDbContext.cs:260-274`; `ConfigureReporting` gọi ở `:448` |
| Dapper | ❌ **không** dùng — as-built `Delete` + `InsertMany` qua EF `IRepository` (D11; **đóng Q3**) |
| Migration (as-built `WP-26`) | `20261126181842_Wp26_VanHanh_BaoCao` — `src/eCommerce.EntityFrameworkCore/Migrations/20261126181842_Wp26_VanHanh_BaoCao.cs`: **3 bảng `Rep*`** (`RepRunLogs`, `RepConsistencyChecks`, `RepPeriodCloses`), **expand-only** (chỉ `CREATE TABLE/INDEX/CHECK`, `CREATE EXTENSION btree_gist`, `EXCLUDE`), **0 FK** |
| Ràng buộc viết tay trong migration | 4 unique **NND**/partial (§5.2.4/§5.2.5/§5.2.6) + `EXCLUDE USING gist` chỉ chặn hai kỳ `DaChot` (`:133-179`) — EF **không** sinh được NND/partial/`EXCLUDE` |
| Kế hoạch `WP-34` (`D-582`/`D-583`) | ⬜ bảng thứ 9 **`RptFactSalesDocuments`** (§5.2.7, kèm cột `ChannelCode`) — migration **expand-only** do EF sinh, một chủ migration; `DbSet` + `ConfigureReporting`; rollback xoá bảng an toàn (read-model, dựng lại bằng rebuild) |
| Kế hoạch GĐ3 | ✅ **đã hiện thực `WP-26`** (`RepRunLogs`/`RepConsistencyChecks`/`RepPeriodCloses`); trước đó `EXCLUDE` + `btree_gist` đã chứng minh trên PG17 (khuôn Tax — `D-171`) và nay **đã đạt 4 ca** ở §5.2.6 |
| Seed | **Không** seed dữ liệu nghiệp vụ. Chỉ seed permission `eCommerce.Reports` + `.Aggregate` + `.Rebuild` + `.PeriodClose` + `.PeriodReopen` + `.Reconcile` (ABP idempotent; `DbMigrator` cấp cho role `admin`); **không** seed `RptWatermarks` — mốc `null` = chưa chạy |
| Ảnh hưởng dữ liệu cũ | Backfill bằng job tổng hợp **theo khoảng ngày** (không script SQL rời); mỗi lượt giới hạn **366 ngày** (`Reports:0003`) |
| Rollback | `Wp08_BaoCao_Reporting.Down()` xoá **8 bảng `Rpt*`** — ✅ an toàn (read-model; nguồn sự thật ở `OrdOrders`/`PosRetailBills`/`InvItems`). `Wp26_VanHanh_BaoCao.Down()` xoá **3 bảng `Rep*`** — ⚠️ **mất audit** (`RepRunLogs`)/dấu chốt kỳ; chỉ lùi khi chấp nhận mất lịch sử vận hành |
| Kiểm chứng | Migration **phải** chạy được **từ DB trống** *và* trên **DB đã có dữ liệu** (`XC-002` §11) |

> 📌 **Phạm vi triển khai theo giai đoạn:**
>
> | Giai đoạn | Việc | Trạng thái |
> |---|---|---|
> | **GĐ1** | `OrderLine.TaxAmount` (thuế đã chốt trên dòng) | ✅ có; `TaxRate`/`TaxClassificationId` **chưa có** (kế hoạch) |
> | **GĐ1** | `Pricing.CostPrice` (nguồn giá vốn) | ✅ entity + `DbSet` đã có; **fact chưa có cột giá vốn** |
> | **GĐ3** | **`REP-001`** — module + 8 bảng + job + API đọc | ✅ **đã có (WP-08)** |
> | **GĐ3** | rebuild/chốt kỳ/đối chiếu lộ lệch (`RepRunLogs`/`RepPeriodCloses`/`RepConsistencyChecks`) | ✅ **đã có (`WP-26`)** |
> | **GĐ3** | `REP-002`, `REP-003`, `ACC-001` — nội dung báo cáo/xuất liệu | ⬜ chưa có |

---

## 12. Xử lý lỗi & trường hợp biên

| Tình huống | Nguyên nhân | Hành vi hệ thống | Phản hồi tới client |
|---|---|---|---|
| **Chưa tổng hợp** (read-model trống) | triển khai mới | trả `DaTongHop = false`, **không** trả `0` | `200`/`409` tuỳ endpoint — **không phải lỗi** (`Reports:0007`) |
| **Khoảng ngày không có dữ liệu** | ngày lễ, chưa bán | trả các dòng đã có; không có ⇒ rỗng | `200` |
| `từ > đến` | tham số sai | từ chối | `400` + `Reports:0002` |
| Khoảng > 366 ngày | tham số sai | từ chối + chia nhỏ | `400` + `Reports:0003` |
| **Chạy lại cùng ngày** | job nền / người dùng | `DELETE` + `INSERT` **thay thế**, không nhân đôi | — |
| Chiết khấu > tổng tiền dòng | dữ liệu chứng từ sai | **NÉM** (không làm tròn về 0) | `409` + `Reports:0004` |
| Dòng mồ côi (không thuộc chứng từ) | lỗi ghép dữ liệu | **NÉM** | `409` + `Reports:0005` |
| Ảnh tồn kho có chiều âm | dữ liệu kho sai | **NÉM**, không ghi ảnh xấu | `409` + `Reports:0006` |
| Dòng nguồn xuất hiện 2 lần | dữ liệu trùng | **NÉM** (doanh thu nhân đôi) | `409` + `Reports:0008` |
| Chứng từ có chiết khấu nhưng 0 dòng | chứng từ hỏng | **NÉM** | `409` + `Reports:0009` |
| Chứng từ 0 dòng (không chiết khấu) | dữ liệu nhập hỏng | **bỏ qua + log `Warning`**, không chết cả lượt (D-48 ⑥) | — |
| **Redis chết** | sự cố hạ tầng | **fail-open**: job vẫn chạy; DB (unique + thay thế ngày) chặn trùng | bình thường |
| Không giành được khoá | instance khác đang chạy | **ném** `KhongGianhDuocKhoa` (API `409`; job nền bỏ nhịp) | `409` |
| Job đứt giữa đường | deploy / hết bộ nhớ | mốc **không** đổi cho ngày dở ⇒ chạy tiếp từ mốc; dòng `RepRunLog` còn `Running` ⇒ §3.1, hàng "không còn ai chạy" (⬜ `WP-33`, `D-719`) | — |
| Đơn bị xoá mềm ở module nguồn | dọn dữ liệu / huỷ | read-model **vẫn còn** số liệu **tới lượt tổng hợp kế tiếp của ngày đó** — lượt sau thay thế theo ngày nên dòng **biến mất** (D14) | `200` + ghi chú |
| **Thiếu `DbSet`** cho entity read-model | lỗi lập trình | DI nổ khi resolve `IRepository<Rpt*, Guid>` | `500` — test `TC-01` |
| Lỗi runtime DB (deadlock, timeout) | tải | rollback UoW của **ngày đó** (ngày trước đã commit) | `500` |
| Rebuild `TonKho` cho ngày quá khứ | ảnh tồn kho là **trạng thái hiện tại** | **NÉM** `KhongHoTroRebuild` (không tạo lịch sử giả — `D-272`) | `400` + `Reports:0013` |
| Rebuild/ghi giao kỳ `DaChot` | số liệu đã phát hành | **từ chối**, `0` dòng thay đổi | `409` + `Reports:0011` |
| Chốt kỳ khi còn dòng lệch **mở** | đối chiếu chưa sạch | **từ chối** chốt (rollback UoW) | `409` + `Reports:0014` |
| Chốt kỳ có `ToDate` là hôm nay hoặc ở tương lai (`D-712`, TẠM CHỐT; người ký chữ này ở `D-732`) | kỳ chưa kết thúc | **từ chối**, 0 dòng kỳ. Kỳ đã lỡ chốt như vậy từ trước: mở lại được, cách gỡ ở `REP-002-arch` §7.4 | `400` + `Reports:0002` (TC-29) |
| Hai kỳ `DaChot` chồng nhau | chốt trùng khoảng | app chặn trước; DB `23P01` là hàng rào cuối | `409` + `Reports:0012` |
| Mở lại kỳ lý do < 20 / đóng kỳ < 10 | lý do không đủ | **từ chối** | `400` + `Reports:0016` |
| Chạy tiếp lượt **không có** checkpoint | lượt chết trước cửa sổ đầu | **từ chối**, phải `Rebuild` tường minh | `409` + `Reports:0017` |
| `runId`/`periodId` không tồn tại | sai id / khác tenant | `404` | `Reports:0010` |

**Chiến lược transaction:**
- **Job tổng hợp:** mỗi ngày một lượt — `DELETE` rồi `INSERT` rồi cập nhật mốc, commit xong mới sang ngày sau (`TongHopBaoCaoService.cs:150-166`, D-47 ②).
  ⚠️ **Cố ý KHÔNG** dùng một transaction cho cả lượt dài: transaction lớn giữ lock + phình WAL và **mất hết** nếu đứt.
- **API chỉ đọc:** **không** mở transaction ghi.
- **Rebuild (as-built `WP-26`):** `ICurrentTenant.Change(run.TenantId)` **trước mọi UoW**; **mỗi ngày một UoW** ghi fact + `GhiCuaSo` **cùng commit**; trạng thái terminal (`Succeeded`/`PartiallySucceeded`/`Failed`) trong **UoW riêng** để không bị rollback cùng cửa sổ lỗi (`ReportRebuildWorker.cs:99-201`). Lượt bận khoá ⇒ giữ `Queued`, thử nhịp sau.
- **Chốt/mở kỳ (as-built):** `[UnitOfWork(isTransactional: true)]` — tạo kỳ → đối chiếu → kiểm còn lệch → `BatDauChot` + `Chot` trong **một** transaction (`ReportAdminAppService.cs:176-248`); còn lệch ⇒ `0014` + rollback.

---

## 13. Phi chức năng

| Mã | Yêu cầu | Ngưỡng đo được | Cách kiểm chứng |
|---|---|---|---|
| **NFR-REP-001-001** | Hiệu năng job tổng hợp | **100.000** dòng đơn ⇒ < **60 s** (p95, máy dev) | integration test với Testcontainers PostgreSQL + dữ liệu sinh sẵn |
| **NFR-REP-001-002** | Độ trễ API báo cáo | p95 < **300 ms** cho khoảng **90 ngày** trên read-model | benchmark; đo trong integration test |
| **NFR-REP-001-003** | Độ trễ watermark (tuổi dữ liệu) | < **300 s** ở trạng thái bình thường; **cảnh báo** khi > **900 s** | metric `reporting_watermark_lag_seconds` (`XC-005`) |
| **NFR-REP-001-004** | Số liệu khớp dữ liệu gốc | lệch **0 đồng** trên mẫu **1.000** dòng đơn; **0** dòng trong `RepConsistencyCheck` chưa xử lý ở trạng thái bình thường | test `TC-05` + `TC-19`; query kiểm tra |
| **NFR-REP-001-005** | Idempotent | chạy lại cùng **lượt tổng hợp** **1.000** lần ⇒ số liệu **không đổi** (cùng số dòng, giá trị giống hệt) | test `TC-03` lặp 1.000 vòng |
| **NFR-REP-001-006** | Mở rộng ngang | **3** instance chạy song song ⇒ **0** dòng trùng, tổng **bằng** chạy 1 instance | integration test 3 tiến trình (hoặc 3 UoW song song + ước lượng) |
| **NFR-REP-001-007** | Quan sát được | **Mọi** lượt `Rebuild`/`Reconcile` có `CorrelationId` + **1** dòng `RepRunLogs`; lượt `Aggregate` **có việc/lỗi** cũng ghi dòng; lượt rỗng **0** dòng nhưng **vẫn** có log + `reporting_watermark_lag_seconds` (`D-271`) | test đọc `RepRunLogs` (đếm dòng theo `JobName`); `XC-005` TC-04 |
| **NFR-REP-001-008** | Cách ly tenant | tenant A **không** thấy **1** dòng nào của tenant B (mọi endpoint) | integration test 2 tenant `TC-06` |
| **NFR-REP-001-009** | Khả năng chạy tiếp | rebuild **1 năm** bị đứt ở tháng thứ **7** ⇒ chạy tiếp **không** tính lại 6 tháng đầu (**0** cửa sổ chạy lại) | test `TC-10` (giả lập lỗi) |
| **NFR-REP-001-010** | Kích thước read-model | ≤ **3×** số dòng giao dịch nguồn cho cùng kỳ (không phình do ghi lại) | so `COUNT(*)` giữa fact và `OrdOrderLines` |

**Metric — hiện trạng 27/11/2026**

`shared/eCommerce.Kernel/Observability/eCommerceMetrics.cs` phát **30** metric (`All` ở `:129-171`): **26** có trước `WP-26`, **+4** do `WP-26` (`D-273`); trước đó **0** metric `reporting_*`. Test `MetricsTests` **không** chốt cứng số — `Assert.Equal(All.Count, All.Distinct().Count())` (`test/eCommerce.Tests/Observability/MetricsTests.cs:39-73`); hậu tố hợp lệ `{_total, _seconds, _size, _pending, _skus}`.
⇒ 4 metric **đã có** (as-built), mô hình **thay thế** — **KHÔNG** "upsert":

| Metric | Loại | Nhãn (hữu hạn) | Ý nghĩa | Điểm phát (as-built) |
|---|---|---|---|---|
| `reporting_watermark_lag_seconds` | Gauge | `projection` | tuổi dữ liệu (cảnh báo > 900 s) | `ReportRebuildWorker.cs:199-200`; `SetReportingWatermarkLagSeconds` (`eCommerceMetrics.cs:425`) |
| `reporting_projection_failed_total` | Counter | `projection`, `reason` | `reason=error`: cửa sổ rebuild **lỗi** · `reason=mismatch`: dòng lệch mới · ⬜ `reason=resolved`: dòng lệch **đã đóng** do đối chiếu khớp (kế hoạch `WP-32` lát `2b2`, `D-578` (1)), **không** phải lỗi. Cảnh báo **phải loại** `resolved`, không đặt theo tổng của counter | `ReportRebuildWorker.cs:153-156` (`error`); `ReportAdminAppService.cs:538-541` (`mismatch`) |
| `reporting_rows_written_total` | Counter | `projection` | số dòng **đã ghi** (thay thế) | `ReportRebuildWorker.cs:145` |
| `reporting_replace_conflict_total` | Counter | `projection` | số lần **chạm thay thế** (mỗi cửa sổ ghi lại) | `ReportRebuildWorker.cs:146` |

**Việc bắt buộc khi thêm metric — ✅ đã làm (`WP-26`):**

| # | Việc | File / vị trí | Trạng thái |
|---|---|---|---|
| 1 | Bổ sung tên vào `eCommerceMetricNames.All` | `eCommerceMetrics.cs:129-171` | ✅ **30** phần tử |
| 2 | Tạo instrument trong constructor | cùng file | ✅ mỗi metric tạo tường minh |
| 3 | Thêm nhãn `projection` vào `Allowed` | `eCommerceMetrics.cs:298-299` | ✅ nhãn ngoài `Allowed` ⇒ vi phạm `XC-005` BR-009 |
| 4 | Cập nhật bảng đăng ký metric `XC-005` §5.1 | `docs/features/cross-cutting/XC-005-observability-log-metric.md` | ✅ 30 dòng |

> 📌 **Cấm nhãn cardinality cao** (`XC-005` BR-009): **không** `sku`, **không** `orderId`, **không** `tenantId` (nhãn duy nhất `projection` — tập hữu hạn). Truy vết theo SKU ⇒ **dùng log**.

**Log (theo `XC-005`):**

| Sự kiện | Mức | Trường bắt buộc |
|---|---|---|
| Job chạy xong | `Information` | `Nguon`, `TuNgay`, `DenNgay`, `SoDongSuKien`, `SoDongTongHop`, `DurationMs` |
| Chứng từ 0 dòng (bỏ qua) | `Warning` | `Ngay`, `SoChungTu` |
| Phát hiện lệch số (as-built `WP-26`) | `Warning` | `Projection`, `FactDate`, `MismatchKind`, `Delta` |
| Ảnh tồn kho chiều âm (chặn) | `Error` | `Kho`, `Sku`, `OnHand` |
| 🔒 **Cấm** | — | **Không** log payload thô, **không** log PII/token (`XC-005` BR-005) |
| 🔒 **Cấm** log trong vòng lặp nóng | — | `XC-005` BR-004: **không** log `Information` cho **từng** ngày/dòng — chỉ log **tổng kết** mỗi lượt |

---

## 14. Test cases & Acceptance Criteria

### 14.1 Danh sách test case

| ID | Mục tiêu | Loại | Input chính | Expected | Phủ |
|---|---|---|---|---|---|
| **TC-01** | `IRepository<Rpt*, Guid>` **đăng ký được** (mọi entity có `DbSet`) | Unit (DI) | resolve `IRepository<T>` cho **8** entity | **0** exception | BR-001, D13 |
| **TC-02** | 🚨 **Không** báo cáo nào query bảng giao dịch **để lấy số đã tổng hợp** | Unit (quét mã nguồn) | `grep 'OrdOrders\|OrdOrderLines\|RetailBill\|InvItems\|InventoryItems\|InvStockLedger'` + `IRepository<(Order\|OrderLine\|RetailBill\|RetailBillLine\|InventoryItem)>` trong `Application`/`Application.Contracts` của `REP-*` | allow-list **đúng một** method `GetTongQuanDonHangAsync` (đọc `Order`/`OrderLine`, **không** ghi); mọi lời gọi **khác** ⇒ **đỏ** | **BR-002** |
| **TC-03** | Idempotent: chạy lại **batch** **1.000 lần** ⇒ số liệu không đổi | Unit/Integration | `TinhNgay` + thay thế theo `(ngày, nguồn)` × 1.000 (cùng ngày) | cùng số dòng; số liệu **không đổi** (D-47 ①) | **BR-005**, NFR-005 |
| **TC-03b** | Chạy lại **cùng ngày** không nhân đôi | Unit | `TinhNgay` + thay thế 2 lần cùng ngày | cùng số dòng & cùng số liệu (D-47 ①) | **BR-013**, D4 |
| **TC-04** | Job định kỳ khi **đang bận** ⇒ bỏ qua **có** log + metric | Unit | `SkipIfBusy`, khoá đã bị giữ | **không** ném lỗi; **có** log **và** `lock_skipped_total` | **BR-007** (`XC-003` BR-010) |
| **TC-05** | Sửa **nguồn** rồi chạy lại ⇒ read-model khớp nguồn; đối chiếu **lộ lệch** | Integration | sửa thẳng DB nguồn 1 dòng rồi chạy lại ngày; chạy `RunReconciliation` | fact khớp nguồn sau lượt thay thế; trước khi chạy lại ⇒ `RepConsistencyChecks` có dòng lệch + metric | **BR-012**, NFR-004 |
| **TC-05b** | Mốc **không** tiến khi ghi ngày lỗi | Integration | ném lỗi **sau** khi `INSERT` trong cùng ngày | `LastAggregatedDate` **giữ nguyên** (D-47 ⑤) | **BR-006**, D12 |
| **TC-06** | Cách ly tenant | Integration | tenant A đọc, dữ liệu của B có sẵn | **0** dòng của B; `403` khi thiếu permission | **BR-003**, **NFR-008** |
| **TC-07** | Nguồn khai báo hợp lệ: `NguonBaoCao` chỉ có `BanLe`/`DonHang` cho doanh thu, `TonKho` chỉ cho mốc/ảnh | Unit (reflection/enum) | nguồn của dòng sự kiện | không có dòng sự kiện mang `TonKho`; `TonKho` không hợp lệ ⇒ `Reports:0001` | E6, D2 |
| **TC-08** | Hiệu năng job | **Integration** (Testcontainers) | 100.000 dòng đơn | < **60 s** | **NFR-001** |
| **TC-09** | Mọi cửa sổ **commit độc lập** (checkpoint) | Integration | lỗi ở cửa sổ 3/10 | cửa sổ 1–2 **đã commit**; `WindowsDone = 2`; metric/log đúng | **BR-008**, D9/D12 |
| **TC-10** | Rebuild **chạy tiếp** không tính lại | Integration | rebuild 12 tháng, đứt ở tháng 7, gọi `Resume` | 6 tháng đầu **không** chạy lại (**0** upsert cho cửa sổ cũ) | **NFR-009** |
| **TC-11** | Idempotency của **Rebuild** | Integration | gọi `StartRebuild` **2 lần** cùng khoảng + cùng lý do | **1** `RepRunLog`; lần 2 trả `AlreadyRequested` | §7.3, **BR-005** |
| **TC-12** | Doanh thu = `Σ thành tiền dòng − chiết khấu chứng từ`; tổng theo dòng = tổng theo ngày (D5/D-48) | Unit | cùng dữ liệu gọi `TinhNgay` | **Σ `DoanhThu` bằng nhau** (so `Delta`, **không** `==`) | **BR-004**, D5 |
| **TC-13** | **Không** có write endpoint trên bảng fact | Unit (reflection) | quét route của **`ReportsController`** (khuôn `Wp08BaoCaoTests.Controller_bao_cao_PHAI_co_du_5_route…`) | **0** route `POST/PUT/DELETE` trên fact; các route `POST` chỉ tới `aggregate`/`rebuild`/`period-close`/`reconciliation` | **BR-001** |
| **TC-14** | Không `double`/`float` trong read-model | Unit (reflection) | duyệt assembly `eCommerce.Reporting.Domain` | **0** xuất hiện | **BR-004** (`XC-001` BR-008) |
| **TC-15** | ⭐ **Một chiều**: module nguồn **không** tham chiếu `Reporting` | Unit (reflection) | quét assembly `Sales`/`Inventory`/`PaymentHub`/`Catalog` | **0** kiểu `eCommerce.Reporting.*` | **BR-010** |
| **TC-16** | Chỉ **xoá trong lượt thay thế** theo `(ngày, nguồn)`; **cấm** xoá lẻ | Unit (quét mã nguồn) | mọi `DeleteAsync`/`DeleteManyAsync` trên `IRepository<Rpt*>` | chỉ có ở `TongHopBaoCaoService`, lọc `BusinessDate == ngày`; **0** lời gọi xoá lẻ / API xoá | **BR-009**, D-47 ② |
| **TC-17** | Phản hồi nói **"chưa tổng hợp" ≠ 0** | Unit | gọi endpoint khi mốc `null` | `DaTongHop = false`; **không** trả `0` (`AsOfUtc` ⬜ GĐ3) | **BR-014**, D7 |
| **TC-18** | Dòng nguồn **trùng** ⇒ `Reports:0008` | **Integration** (unique `(TenantId, Nguon, SourceLineId)` ở DB) | chèn 2 dòng cùng `SourceLineId` trong một ngày | DB ném `23505` (unique NND) / app ném `eCommerce:Reports:0008` | **BR-013** |
| **TC-19** | Chốt kỳ khi **còn lệch** ⇒ **từ chối** | Integration | có 1 dòng `RepConsistencyCheck` **mở** (`ResolvedAtUtc IS NULL`) trong khoảng | `eCommerce:Reports:0014` (409); kỳ **không** sang `DaChot` | §3.3, D8 |
| **TC-20** | Mọi entity read-model là `IMultiTenant` + `TenantId` nullable có unique index dùng `NULLS NOT DISTINCT` | Unit (reflection + migration) | duyệt 8 entity; đọc migration | **8/8** là `IMultiTenant`; `TenantId` **nullable** (`Guid?`) + unique index `NULLS NOT DISTINCT` | **BR-003** |
| **TC-21** | Không SQL nối chuỗi; tham số nhóm/sắp xếp **chỉ** tập đóng | Unit (quét mã nguồn) | tìm `$"SELECT` / `+ "SELECT"` trong module | **0** match; tham số nhóm là enum/tập đóng | **BR-015**, D11 |
| **TC-22** | **Cấm** rebuild khoảng mở + **bắt buộc** lý do + **cấm** `TonKho` quá khứ | Unit + Integration | `StartRebuild`: thiếu `ToDate`/khoảng đảo; `Reason` rỗng/9 ký tự; `TonKho` ngày cũ | khoảng ⇒ **`0002`/`0003`**; lý do ⇒ **`0016`** (400); `TonKho` quá khứ ⇒ **`0013`** (400); CHECK DB tương ứng | **BR-011**, D10/D-272/D-274 |
| **TC-23** | Ghi vào kỳ **đã chốt** ⇒ **từ chối** | Integration | chốt kỳ 01–30/09, rồi `StartRebuild`/tổng hợp ngày 15/09 | **0** dòng fact thay đổi; `eCommerce:Reports:0011` (409); `MismatchKind.SuKienTre` **dự trữ** (chưa phát) | A3, D8 |
| **TC-26** | ⬜ *(kế hoạch `WP-34`)* Fact cấp chứng từ `RptFactSalesDocuments` (`D-582` ⑥ (vi), `D-583` ⑥ (ii)(vi)) | Integration (PG17) | ngày có 2 hoá đơn POS (một có `DiscountTotal = 10000` + `PointsUsedAmount = 5000`) + 1 đơn `ChannelCode = "shopee"` + 1 đơn `ChannelCode = ""`; chạy tổng hợp **hai** lần | theo `(ngày, nguồn)`: `Σ DocumentDiscount = DocumentDiscountTotal`, số dòng = `DocumentCount`; lần 2 **không** nhân đôi; POS `LoyaltyDiscountAmount = 5000`, `ChannelCode IS NULL`; đơn `ChannelCode` rỗng ⇒ `NULL`; schema: `ChannelCode varchar(32)` nullable, `RptFactSalesLines` **0** cột `ChannelCode` — đỏ nếu sentinel hoặc ghi `0` thay `NULL` | **BR-016** |
| **TC-27** | ⬜ *(kế hoạch `WP-32` lát `2b2`)* Lệch chỉ thấy **trong** lần chốt kỳ vẫn chặn chốt (`D-695`) | Integration (PostgreSQL thật) | nguồn có một hoá đơn chưa tổng hợp, 0 dòng lệch trong DB, gọi chốt kỳ. Cùng một ca với TC-95 của [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) §14.1 | `eCommerce:Reports:0014`, 0 kỳ `DaChot`; **đỏ** trên code hôm nay | **BR-012** |
| **TC-28** | ⬜ *(kế hoạch `WP-32` lát `2b2`)* Đối chiếu lại tự đóng dòng đã khớp, giữ mở dòng không so được (`D-578`, `D-696`) | Integration (PostgreSQL thật) | lệch → tổng hợp lại → chốt kỳ; dòng `TonKho` ngày cũ → đối chiếu lại. Đủ sáu ca ở TC-96 của `rep-002` | kỳ `DaChot`, dòng có `ResolvedAtUtc`, `ResolvedBy` trống; dòng `TonKho` ngày cũ vẫn mở | **BR-012** |
| **TC-29** | *(`WP-32`, code `1274be22`)* Không chốt được kỳ chưa kết thúc (`D-712` ⑥) | Unit (`RepVanHanhAppServiceTests`, đồng hồ giả; hàm thuần ở `RepVanHanhTests`) | cờ `Reporting:DonHangTheoMocGiao` bật, trừ (v). (i) `ToDate` = hôm nay, và = hôm nay + 1; (ii) `ToDate` = hôm qua; (iii) lúc 00:30 giờ VN, ngày UTC còn là hôm trước: `ToDate` = hôm qua theo giờ VN; (iv) gọi lại kỳ đã `DaChot` có `ToDate` ≥ hôm nay; (v) cờ tắt, `ToDate` = hôm nay; (vi) kỳ ở (iv): mở lại, rồi chốt lại; (vii) rebuild `DoanhThu` và đối chiếu tới hôm nay | (i) `eCommerce:Reports:0002`, 0 dòng kỳ (**đỏ** trên `b27fcc39`): `TC29_chot_ky_chua_ket_thuc__nem_0002__0_dong_ky`; (ii) `DaChot`: `TC29_chot_toi_hom_qua__duoc`; (iii) `DaChot`, **đỏ** nếu code lấy ngày UTC: `TC29_luc_00h30_gio_VN_chot_toi_hom_qua__duoc`; (iv) `AlreadyClosed`: `TC29_goi_lai_ky_da_chot_toi_hom_nay__AlreadyClosed`; (v) `0021`, không phải `0002`: `TC29_co_tat_va_ky_chua_ket_thuc__van_0021`; (vi) mở lại được, chốt lại ⇒ `0002`: `TC29_mo_lai_ky_chua_ket_thuc_duoc__chot_lai_thi_0002`; (vii) chạy được: `TC29_rebuild_va_doi_chieu_toi_hom_nay__van_chay` | §3.3, §12, D8 |

**Tổng:** **29** test case · phủ **16** BR và **10** NFR.

### 14.2 Fixture skeleton (xUnit)

```csharp
// test/eCommerce.Tests/Reporting/TongHopDoanhThuTests.cs
// Unit test KHÔNG cần DB (khuôn: test/eCommerce.Tests/Observability/MetricsTests.cs)
// ⇒ TC-03b/TC-12/TC-17 chạy được NGAY; test cần DB chạy trong test/eCommerce.IntegrationTests (Testcontainers).

using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

public class TongHopDoanhThuTests
{
    /// TC-12 — doanh thu = Σ thành tiền dòng − chiết khấu chứng từ (D-48).
    /// ⚠️ So bằng Delta, KHÔNG so == trên decimal (XC-001 BR-003).
    [Fact]
    public void TC12_tong_khop_cong_thuc_duy_nhat()
    {
        var chungTu = new[] { new ChungTuBanHangNguon(NguonBaoCao.BanLe,
            Guid.NewGuid(), "HD-1", new DateOnly(2026, 11, 4), DateTime.UtcNow,
            null, null, null, ChietKhauChungTu: 50_000m) };
        var dong = new[] { new DongBanHangNguon(Guid.NewGuid(), chungTu[0].ChungTuId,
            "SP-1", null, 2m, 100_000m, 0m, 200_000m, 10m, 20_000m) };

        var ketQua = TongHopDoanhThu.TinhNgay(chungTu, dong);

        Assert.Equal(0m, ketQua.TongDoanhThu - 150_000m); // 200.000 − 50.000
    }

    /// TC-17 — "chưa tổng hợp" ≠ 0: mốc null ⇒ chưa biết, KHÔNG phải 0 (D7 · BR-014).
    [Fact]
    public void TC17_chua_tong_hop_khac_khong()
    {
        var moc = new RptWatermark(Guid.NewGuid(), NguonBaoCao.DonHang);
        Assert.Null(moc.LastAggregatedDate);
    }
}
```

> 📌 **Hạ tầng test (as-built):** unit test thuần ở `test/eCommerce.Tests` (`xunit` + `Microsoft.NET.Test.Sdk`, **không** DB)
> và **integration test PostgreSQL thật** ở `test/eCommerce.IntegrationTests` (`Testcontainers.PostgreSql 4.16.0`, vào solution `eCommerce.slnx`;
> vd `PostgreSqlWp08BaoCaoTests.cs` chèn `TenantId = NULL` để kiểm unique `NULLS NOT DISTINCT`). Các test đánh dấu **Integration** ở §14.1
> (TC-05, TC-05b, TC-06, TC-08, TC-09, TC-10, TC-11, TC-18, TC-19, TC-23) chạy được trên hạ tầng này — **không** được coi là "đã pass" khi chưa chạy.

### 14.3 Acceptance Criteria (Definition of Done)

- [ ] **29** test case ở §14.1 pass (Integration chạy được trên PostgreSQL thật; TC-26 ở `WP-34`, TC-27…TC-29 ở `WP-32`), phủ **hết 16 BR** và **10 NFR**
- [x] ✅ **8 bảng `Rpt*`** đã tạo bằng migration `20261104033300_Wp08_BaoCao_Reporting`; chạy được **từ DB trống** *và* trên **DB đã có dữ liệu**
- [x] ✅ ⭐ `DbSet` cho **8** entity đã khai trên `eCommerceDbContext.cs:260-274`; `TC-01` xanh
- [ ] **`TC-02` xanh**: **0** query bảng giao dịch ngoài job tổng hợp
- [ ] **`TC-15` xanh**: **0** module nguồn tham chiếu `eCommerce.Reporting.*` (một chiều)
- [ ] **`TC-03` xanh**: chạy lại cùng ngày **1.000** lần ⇒ số liệu **không đổi**
- [ ] **`TC-13` xanh**: **0** write endpoint trên bảng fact
- [ ] **`[Authorize]` ở cấp CLASS** trên `ReportAppService` + quyền `eCommerce.Reports` đã khai; test `401`/`403` xanh
- [x] ✅ **4 metric `reporting_*`** đã đăng ký + phát thật (`WP-26`); `All` = **30** (`eCommerceMetrics.cs:129-171`), nhãn `projection`; `XC-005` §5.1 cập nhật 30 dòng; test **không** còn chốt cứng số
- [ ] **Job chạy được trên 3 instance** ⇒ **0** dòng trùng (NFR-006)
- [ ] ⚠️ **Ghi rõ việc còn nợ**: snapshot `TaxRate`/`TaxClassificationId` **chưa có** ⇒ quay lại bổ sung khi `SAL-002` xong. Giá vốn đã có từ `WP-32` (đơn giá `CostUnitAmount` trên dòng fact, `rep-002` §5.2.2)
- [x] ✅ **Kế hoạch GĐ3 đã hiện thực (`WP-26`/`W26-2`)**: migration `20261126181842_Wp26_VanHanh_BaoCao` (3 bảng `Rep*`, 0 FK); `EXCLUDE USING gist` + 4 unique NND/partial; rebuild/backfill có audit + checkpoint; chốt/mở kỳ; đối chiếu lộ lệch; 10 route §6.2; 4 permission `eCommerce.Reports.*`
- [ ] ⬜ **Đo** `EXPLAIN` index (NFR-003/007), 3 instance (NFR-006), TC-06 2 tenant / TC-10 resume đầy đủ — **để QA**
- [ ] Tài liệu này cập nhật khớp code sau khi code

### 14.4 Definition of Ready (trước khi bắt đầu code)

- [ ] Tài liệu đã được **review và Approved** (Kiến trúc trưởng + Kế toán)
- [x] ✅ Vị trí module đã chốt: **`modules/Reporting/eCommerce.Reporting.{Domain,EntityFrameworkCore,Application,Application.Contracts}`**
- [x] ✅ Đã kiểm hiện trạng: module + **8 bảng `Rpt*`** + job + API **đã có (WP-08)**
- [x] ✅ Đã xác định danh sách **nguồn** (§7.1): POS + đơn + `InventoryItem`
- [x] ✅ Đã xác định **26** metric có trước `WP-26` và **4** metric mới ⇒ `All` = **30** (§13)
- [x] ✅ **Q1** — `Closed (D-170)`: `INV-001` ghi **2 bút toán đối ứng** (`TransferOut` + `TransferIn`); hệ quả cho `REP-003` ghi ở §5.3 (việc chéo còn nợ)
- [x] ✅ **Q2** — `Closed (D-171)`: `EXCLUDE USING gist` + `btree_gist` **đã chạy thật** trên `postgres:17-alpine` (Tax migration + `PostgreSqlSchemaTests` 96/96); `RepPeriodCloses` **đã đạt 4 ca** ở §5.2.6
- [ ] **Q3** — Chấp thuận thêm gói **`Dapper`** vào `Directory.Packages.props`? (D11) — **cần Kiến trúc trưởng**
- [x] ✅ **Q4** — `Closed (D-172)` nhưng **ngoài `WP-26`** (`D-273`): mặc định **Setting theo tenant** — job **5 phút**, lookback **3 ngày**, `IsStale` **900 s**; đo lại sau pilot. ⚠️ Code hiện `ReportingOptions.NhipJobPhut` = **15** (`ReportingOptions.cs:17-18`) + `ReportingAggregationWorker.NhipMacDinhPhut` = **15** (`ReportingAggregationWorker.cs:31`) — **chỗ lệch** cần sửa ở WP `D-172`; một `Timer.Period` ⇒ chạy nhịp nhỏ nhất và bỏ qua tenant chưa tới hạn, **cấm** cache Setting lúc khởi động
- [ ] **Q5** — Chốt **đơn vị ngày** của `FactDate` (**Asia/Ho_Chi_Minh**) và xử lý ca đơn tạo **23:59** giờ VN — **cần Kế toán**

---

## 15. Câu hỏi mở, giả định & lịch sử thay đổi

### 15.1 Câu hỏi mở

| # | Câu hỏi | Cần ai | Trạng thái | Ảnh hưởng nếu chưa trả lời |
|---|---|---|---|---|
| **Q1** | `INV-001` ghi bút toán `Transfer` thế nào — **2 bút toán đối ứng** (kho xuất âm + kho nhập dương) hay **1 bút toán có `ReferenceId` của kho đối ứng**? | Dev Inventory + Kiến trúc trưởng | `Closed (D-170)` — `INV-001` ghi **2 bút toán đối ứng** (`TransferOut` + `TransferIn`, cùng `ReferenceLineId`, cùng UoW); `REP-001` không bị chặn (dùng ảnh tồn kho); hệ quả `ClosingQty`/`TransferInQty`/`TransferOutQty` cho `REP-003` ở §5.3 | — |
| **Q2** | `EXCLUDE USING gist` + `btree_gist` cho `RepPeriodClose` có chạy được trên PostgreSQL 17 (Docker) không? | Dev + Vận hành | `Closed (D-171)` — **đã chạy thật** trên `postgres:17-alpine` (Tax migration `20261013012648_Add_Tax_Module.cs:118-130` + `PostgreSqlSchemaTests` **96/96**); cảnh báo `XC-006` §14.5 *"chưa chạy thử"* nay **lạc hậu**; bảng mới vẫn phải đạt 4 ca + fallback ở §5.2.6 | — |
| **Q3** | Có được thêm gói **`Dapper`** vào `Directory.Packages.props` không? (D11) | Kiến trúc trưởng | ✅ `Đã chốt — code`: as-built dùng EF `Delete` + `InsertMany`, **không** Dapper (`TongHopBaoCaoService.cs:154-166`) ⇒ không cần thêm gói | — |
| **Q4** | Nhịp job đối chiếu (**5 phút**) + lookback (**3 ngày**) + ngưỡng `IsStale` (**900 s**) có phù hợp với lưu lượng thật? | Vận hành + Kế toán | `Closed (D-172)` nhưng **ngoài `WP-26`** (`D-273`) — **Setting theo tenant**: job **5 phút**, lookback **3 ngày**, `IsStale` **900 s** (= 3× nhịp), đo lại sau pilot; `WP-26` **giữ** nhịp as-built **15 phút**, mở WP riêng. ⚠️ Code hiện `ReportingOptions.NhipJobPhut` = **15** (`ReportingOptions.cs:17-18`) + `ReportingAggregationWorker.NhipMacDinhPhut` = **15** (`ReportingAggregationWorker.cs:31`); một `Timer.Period` ⇒ chạy nhịp nhỏ nhất + bỏ qua tenant chưa tới hạn qua `ISettingProvider`, **cấm** cache Setting lúc khởi động | — |
| **Q5** | `FactDate` chốt theo **giờ VN** — đơn tạo **23:59 ngày 30/09** nhưng sự kiện `Paid` tới **00:05 ngày 01/10** thì tính vào kỳ nào? | Kế toán trưởng | ✅ `Đã chốt — D-114 (P4)`: kỳ = **ngày UTC+7 của sự kiện**; ghi nhận khi `Delivered` đã đối soát; kỳ đã chốt **không sửa**, lệch điều chỉnh **kỳ sau**. ⚠️ as-built tính ngày từ `CreationTime` (D-47 ④); chuyển mốc ghi nhận sang `Delivered` là việc **còn lại của GĐ3** | — |
| **Q6** | Projection **COD** (`SHP-003`/`REC-003`) có cần `REP-001` không, hay để `REC-003` tự lo bảng riêng? | Kiến trúc trưởng + Kế toán | `Closed (D-173)` — `REP-001` **không** thêm bảng/cột/job COD; số COD lấy từ bảng đối soát `REC-003` (**chỉ** dòng đã khớp/đã xử lý), dòng chưa đối soát mang cờ `CodUnreconciled` ở `REP-003`; **không** tạm duyệt `REC-003`. Chi tiết §7.2 | — |
| **Q7** | `CostAmount` (giá vốn): lấy giá vốn **tại thời điểm bán** (snapshot) hay **bình quân gia quyền** theo kỳ? | Kế toán trưởng + Kiến trúc trưởng | ✅ `Đã chốt — D-114 (P2)`: **bình quân gia quyền di động, chụp vào fact lúc bán**, có cấu hình; **chặn release** tới khi kế toán duyệt. ⚠️ fact **chưa có cột giá vốn** — cần bổ sung (còn nợ) | — |
| **Q8** | Có cần **bảng fact theo giờ** (`RepSalesHourlyFact`) cho báo cáo flash-sale không? | Kế toán trưởng + BA | `Closed (D-174)` — **không** thêm bảng/job giờ ở GĐ3; tổng hợp giờ = `GROUP BY date_trunc('hour', "OccurredAtUtc")` trên `RptFactSalesLines`; flash-sale ngoài phạm vi GĐ3, điều kiện mở lại ở §0 | — |

### 15.2 🚨 Phát hiện / khoảng trống đã kiểm chứng

| # | Vấn đề | Bằng chứng | Mức độ | Xử lý |
|---|---|---|---|---|
| **F1** | ✅ **ĐÃ GIẢI QUYẾT** — module `Reporting` (WP-08) + **8 bảng `Rpt*`** + job tổng hợp + API **đã có** | `modules/Reporting/…`; `eCommerceDbContext.cs:260-274`; migration `20261104033300_Wp08_BaoCao_Reporting` | ✅ (đúng kế hoạch) | Ghi ở §0/§5/§11 |
| **F2** | **`OrderLine` CHƯA có snapshot thuế** (`TaxRate`, `TaxClassificationId`) — `XC-006` D3/BR-002 yêu cầu có; hiện chỉ có `TaxAmount` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:832-840` | 🔴 **Cao** — `REP-001` **không** xuất được báo cáo theo **thuế suất** / đối chiếu Mẫu 01 theo từng mức thuế (`XC-006` BR-008) | ⬜ **Chưa sửa** — thuộc `SAL-002`; ghi vào §11/§15 Q |
| **F3** | Giá vốn: entity `Pricing.CostPrice` **đã có** (PRC-001) + `DbSet`; **nhưng** bảng fact **chưa có cột giá vốn** | `eCommerceDbContext.cs:128`; `modules/Pricing/eCommerce.Pricing.Domain/CostPrice.cs` | 🟠 Trung bình — `REP-002` (lãi gộp) bị **chặn** | ⬜ Cần bổ sung cột giá vốn vào fact + chụp theo P2 (D-114); **cấm** hiện lãi gộp khi thiếu |
| **F4** | ✅ **ĐÃ GIẢI QUYẾT (`WP-26`)** — trước đó **0** metric nào cho projection ⇒ read-model tụt lại thì **không có gì cảnh báo** | Nay `All` = **30** (`eCommerceMetrics.cs:129-171`), 4 metric `reporting_*` phát thật (§13) | ✅ | Ghi ở §13 |
| **F5** | **Có thư mục module "mồ côi"** từ lần đổi tiền tố (`ChannelHub.Domain`, `PaymentHub.Domain`) — chỉ còn `obj/`, **không** nằm trong solution | `modules/ChannelHub/ChannelHub.Domain/obj/…` và `modules/PaymentHub/PaymentHub.Domain/obj/…`; `eCommerce.slnx` **không** tham chiếu (chỉ `eCommerce.ChannelHub.*`) | 🟡 Thấp (không ảnh hưởng build) | ⬜ **Chưa dọn** — ghi nhận; khi tạo `modules/Reporting` **phải** dùng đúng tiền tố `eCommerce.Reporting.*` để không lặp lại |
| **F6** | ✅ **ĐÃ GIẢI QUYẾT** — hạ tầng integration test PostgreSQL thật đã có | `test/eCommerce.IntegrationTests` (vào solution `eCommerce.slnx`) dùng `Testcontainers.PostgreSql 4.16.0`; `PostgreSqlWp08BaoCaoTests.cs` kiểm `TenantId = NULL` + index `NULLS NOT DISTINCT` | ✅ (đúng kế hoạch) | Ghi ở §14.2 |
| **F7** | ✅ **ĐÃ ĐÓNG phần kỹ thuật** — `EXCLUDE USING gist` + `btree_gist` **đã chạy thật** trên `postgres:17-alpine`: migration Tax `20261013012648_Add_Tax_Module.cs:118-130` + `PostgreSqlSchemaTests` **96/96** (`D-171`) | `D-171` ①; cảnh báo `XC-006` §14.5 *"CHƯA chạy thử"* nay **lạc hậu** (BA `XC-006` cập nhật — ngoài WP-14) | ✅ (kỹ thuật) | Bảng `RepPeriodClose` vẫn phải đạt **4 ca** + fallback ở §5.2.6 trước `migrations add` |

### 15.3 Giả định

| # | Giả định | Nếu giả định SAI thì sao |
|---|---|---|
| 1 | **Báo cáo chấp nhận dữ liệu trễ** vài phút (near-real-time **không** bắt buộc) | Phải chuyển sang tổng hợp **đồng bộ trong transaction** đặt hàng ⇒ **tăng thời gian checkout** và **phá** mục tiêu "không query nặng trên DB giao dịch" |
| 2 | Mọi số tiền là **VND** (`XC-001` Q4: đa tiền tệ **chưa hoạt động**); fact **không** có cột `Currency` | Nếu đa tiền tệ ⇒ phải thêm chiều `Currency` và nhóm theo `Currency`; `SUM` không nhóm ⇒ **cộng VND với USD** vô nghĩa |
| 3 | **Múi giờ nghiệp vụ duy nhất** là `Asia/Ho_Chi_Minh`; ngày kinh doanh = `CreationTime` quy đổi UTC+7 (D-47 ④) | `BusinessDate` sẽ **lệch 1 ngày** cho chứng từ gần nửa đêm ⇒ **sai kỳ thuế** (`XC-006` BR-008) |
| 4 | Job tổng hợp **đọc thẳng bảng nguồn** cùng DB (monolith); chạy lại luôn khớp nguồn | Nếu tách DB vi mô ⇒ phải nhận dữ liệu qua ETO/outbox thay vì đọc repo |
| 5 | **Read-model chấp nhận được việc mất** và dựng lại được từ nguồn bất cứ lúc nào | Nếu bảng fact trở thành **nguồn sự thật** ⇒ **phá** BR-REP-001-010 và không thể rebuild an toàn |
| 6 | Mốc chạy **hàng ngày**; một lượt tổng hợp chỉ xử lý cửa sổ ngày ngắn | Lượng dữ liệu mỗi ngày quá lớn ⇒ vượt NFR-001; phải chia nhỏ khoảng (giới hạn 366 ngày) |
| 7 | **Redis 7** sẵn sàng; mất Redis vẫn an toàn nhờ unique index + thay thế theo ngày (D-47 ①) | Nếu không có unique index đúng ⇒ Redis chết có thể ghi trùng ⇒ doanh thu nhân đôi |

### 15.4 Lịch sử thay đổi

| Phiên bản | Ngày | Người | Thay đổi |
|---|---|---|---|
| `v0.1` | 13/10/2026 | *(điền)* | Bản nháp đầu — lập **hiện trạng từ code thật** (chưa có module Reporting/bảng read-model/job tổng hợp); chốt **14 ADR**; phát hiện **F2** (`OrderLine` thiếu snapshot thuế ⇒ chặn báo cáo theo mức thuế) và **F4** (12 metric hiện có **0** metric cho projection ⇒ mù vận hành); đề xuất **4 metric mới** kèm 5 việc phải sửa (gồm `TC-06` của `XC-005`: 12 → 16) |
| `v0.2` | 24/11/2026 | *(điền)* | **Đối chiếu mô hình Nhanh (WP-14)**: sửa thân theo `D-47`/`D-48` (grain dòng chứng từ, thay thế theo `(ngày, nguồn)`, doanh thu `Σ thành tiền dòng − chiết khấu chứng từ`, VAT tách, loại chứng từ huỷ); thêm POS `RetailBill` làm nguồn (D-18/D-42); bỏ `ProductVariantId` khỏi fact (D-07), tồn 9–10 chiều (D-27), số lượng `numeric(18,3)` (D-31); cập nhật hiện trạng (module + 8 bảng đã có), mã lỗi `eCommerce:Reports:*`, quyền `eCommerce.Reports`; đóng Q3 (code), Q5 (**D-114 P4**), Q7 (**D-114 P2**) |
| `v0.3` | 24/11/2026 | *(điền)* | **Áp quyết định WP-14 (đợt C)**: đóng Q1 (**D-170** — `INV-001` 2 bút toán, hệ quả §5.3), Q2 (**D-171** — `EXCLUDE`/`btree_gist` đã chạy thật, điều kiện 4 ca ở §5.2.6), Q4 (**D-172** — Setting 5 phút/3 ngày/900 s), Q6 (**D-173** — không COD trong `REP-001`, nguồn `REC-003`, §7.2), Q8 (**D-174** — không bảng fact giờ, §0/§5.2); không đổi NFR/BR đã chốt |
| `v0.4` | 27/11/2026 | vai `ba` (N89/W26-2) | **Đồng bộ SRS với `REP-001-arch` đã duyệt + code as-built `WP-26`** — áp `D-270`…`D-274` và 10 `docDeviation`/10 P3 vòng 3: §0/§0.1/§1/§3.1/§3.3/§5.1/§5.2.4–§5.2.6/§6.1/§6.2/§7.3/§8.1/§8.2/§8.3/§9/§10/§11/§12/§13/§14.1–§14.4/§15.1/§15.2. Sửa chính: quyền `eCommerce.Reports.*` (4 quyền con + `Reconcile`); metric **26→30** + tên `rows_written`/`replace_conflict` (mô hình **thay thế**); `Projection smallint`/`RowsWritten bigint`/`Reason` NOT NULL ≥10/`IdempotencyKey` NOT NULL + unique partial `WHERE RequestedBy IS NOT NULL`; `EXCLUDE` chỉ chặn kỳ `DaChot` + `btree_gist`; khoá `report:rebuild` 30 s tách `report:tong-hop` 2 s; `DaChot → DaMoLai` giữ dòng, chốt lại **tái dùng** dòng; `0010–0017` + map HTTP; NFR-007 theo `D-271`; 23→**25** test case; ERD đủ **8** bảng `Rpt*` |
| `v0.5` | 20/12/2026 | vai `ba` (N273, `T-34`) | **Additive sau biên bản ký 06/12/2026 — đưa vào lô ký `gd3-3` `T-n`** (không đổi hành vi as-built): áp `D-581` (§7.3 `GetPeriodAsync` = đường đọc trạng thái kỳ duy nhất cho module ngoài; sửa "`ACC-001` đọc qua `IReportAppService`" ⇒ `IReportFactReader`, `D-183`), `D-582` (bảng kế hoạch `RptFactSalesDocuments` §5.1 ERD + §5.2.7, BR-REP-001-016, §11, `TC-26`, §7.3 `GetSalesDocumentsAsync`), `D-583` (cột `ChannelCode varchar(32) NULL` trên bảng đó). Tổng 25→**26** test case, 15→**16** BR |
| `v0.6` | 21/12/2026 | vai `ba` (N274, `T-34`) | **Additive sau biên bản ký 06/12/2026 — đưa vào lô ký `gd3-3` `T-n`** (không đổi hành vi as-built, 0 migration): áp `D-585` — §7.3 thêm một câu `GetDailySalesAsync` (method thứ 7 của `IReportFactReader`, đọc `RptAggDailySales` có sẵn) = đường đọc doanh thu ngày × nguồn cho `ACC-001` BR-08 (i). **Không** thêm BR/TC/bảng (vẫn **26** test case, **16** BR) |
| `v0.7` | 26/12/2026 | vai `ba` (N311, `WP-32` `W32-1`) | **Chờ người ký ở `W32-n`, trước code lát `2b2`.** Áp `D-695`, `D-696`: BR-012 thêm hai câu (lệch thấy lúc chốt kỳ phải được đếm; dòng lệch tự đóng khi đối chiếu lại khớp), §5.2.5 và §6.1 ghi phần đi kèm, §8.2 thêm khoá đối chiếu, thêm `TC-27`, `TC-28`; §14.3 sửa số đếm. Áp `D-686` (lát `2c2`): §1, §3.2, §5.2.4 ghi kế hoạch khoảng đọc lại 3 ngày, luật ghi mốc và dòng `RepRunLog`; test ở `rep-002` §14.1 (TC-88, TC-89, TC-94). §13: ghi các giá trị `reason`, cảnh báo loại `resolved`. 0 migration, 0 mã lỗi. **28** test case, **16** BR |
| `v0.8` | 26/12/2026 | vai `ba` (N312, `WP-32`) | Áp `D-705` (TẠM CHỐT, DEC): cờ `Reporting:DonHangTheoMocGiao` tắt ⇒ từ chối chốt kỳ, mã `0021` (§3.3, bảng mã lỗi §6.2). Test ở `rep-002` §14.1 (TC-99 ⑥–⑪). 0 migration. **28** test case, **16** BR |
| `v0.9` | 28/12/2026 | vai `ba` (N316, `WP-32`) | **Chờ người ký lại ở `W32-n`, cùng phần v0.8 chưa ký; trước khi bật cờ `Reporting:DonHangTheoMocGiao` ở production.** **Điểm cần ký** — `D-712` (TẠM CHỐT, DEC): không cho chốt kỳ chưa kết thúc, `ToDate` ≥ hôm nay (UTC+7) ⇒ `0002` (400) (§3.3, §6.2, §12, thêm `TC-29`). Đi kèm — `D-711` (TẠM CHỐT, DEC): lượt tự động gồm cả ngày của mốc, mốc chỉ tiến khi khoảng phủ ngày đó (§1, §3.2); test ở `rep-002` §14.1. §3.3 dẫn bước trước khi chốt của `D-713`. `D-705`, `D-686`, `D-711`, `D-712`: đánh dấu đã có code. 0 migration, 0 mã lỗi mới. **29** test case, **16** BR |
| `v0.11` | 28/12/2026 | vai `ba` (N322, `WP-33` `W33-1`) | **Chờ người ký, cùng lô với `rep-003` v0.10.** Khớp `REP-003-arch` §4 (`D-719`): §3.1 tên `LuotMatChu`, `resume` khi có lượt `Rebuild` khác ⇒ `Lock:0001`; §5.2.4 thêm cột `AttemptNo` (một migration chỉ thêm cột, thay câu "0 migration" của v0.10). Test ở `rep-003` (TC-07 (d), TC-48). **29** test case, **16** BR |
| `v0.10` | 28/12/2026 | vai `ba` (N322, `WP-33` `W33-1`) | **Chờ người ký, cùng lô với `rep-003` v0.10.** Chỉ §3.1 và hàng "Job đứt giữa đường" §12: lượt `Running` không còn ai chạy được nhịp sau kết thúc (`D-719`, TẠM CHỐT); chỉ lượt `Rebuild` chạy tiếp được; sơ đồ sửa `PartiallySucceeded`/`Failed` về `Queued` cho khớp bảng và code. Code ở `WP-33`; test ở `rep-003` (TC-07, TC-48). 0 migration, 0 mã lỗi `Reports:*` mới. **29** test case, **16** BR |
| `v0.12` | 29/12/2026 | vai `ba` (N325, `WP-33` `W33-2`) | Chỉ ghi lại trạng thái ký ở dòng đầu tệp, §3.3, §6.2, §12: `v0.8` ký ở `D-735`, `v0.9`–`v0.11` ký ở `D-732`. Cuối tệp trỏ tới tiến độ `D-719`. Không đổi yêu cầu. **29** test case, **16** BR |

---

## Đối chiếu mô hình Nhanh (24/11/2026 · bổ sung 27/11/2026 · 20/12/2026)

Đối chiếu bằng `codegraph_explore` + `read` trên `modules/Reporting/**`, `modules/Sales/**`, `modules/Pos/**`, `modules/Pricing/**`, `src/eCommerce.EntityFrameworkCore/**`. Bảng dưới là các chỗ lệch **đã sửa trong thân**; phần **chưa có trong code** ghi rõ "kế hoạch GĐ3".

> 🔁 **Bổ sung 27/11/2026 (`WP-26`/`W26-2`):** đồng bộ SRS với `REP-001-arch` v0.4 (10 `docDeviation` `#1`–`#10`) + code as-built `WP-26` + `D-270`…`D-274`; 10 P3 vòng 3 của `docs/reviews/REP-001-docreview.md:37-48` đã đóng.

> 🔁 **Vòng DOCREV 24/11/2026:** sửa hợp đồng as-built đúng code (`ChayTongHopAsync(ChayTongHopInput)`, `GetTongQuanDonHangAsync`/`GetTongQuanTonKhoAsync`, `ReportAppService`, `eCommerce:Lock:0001`, khoá `report:*`) và đồng bộ §2/TC-03/TC-16/TC-20 với `D-47` (bỏ đường `OrderStatusChangedEto`).

| D-xx | Tài liệu cũ nói (§mục) | Đã sửa thành (§mục) | Code thật (`file:dòng`) / kế hoạch |
|---|---|---|---|
| D-07 | §5.2.1: cột `ProductVariantId` trong fact doanh thu | §5.2.1: khoá theo `Sku`; `ProductVariantId` chỉ còn legacy trên `OrderLine` | `modules/Sales/eCommerce.Sales.Domain/Order.cs:816,827`; `FactSalesLine.cs:144` |
| D-18/D-42 | Nguồn dữ liệu chỉ có `Order` (thiếu POS) | §7.1: POS `RetailBill`/`RetailBillLine` = nguồn `BanLe` | `TongHopBaoCaoService.cs:255-293`; `AnhXaNguonBanHang.cs:29` |
| D-27 | §5.2.2/§5.3: fact luân chuyển Opening/Inbound/Outbound/Closing từ ledger, "tồn một số" | §5.2.2/§5.3: ảnh tồn **9–10 chiều** + `InWarehouse`/`Available`; không dựng fact luân chuyển | `FactInventorySnapshot.cs:69-131`; `TongHopBaoCaoService.cs:330-361` |
| D-31 | §5.2.1: `Quantity` kiểu `int` | §5.2.1: `numeric(18,3)` | `AggDailySales.cs:32`; `FactSalesLine.cs:146` |
| D-47 | §5.1/§5.2: `RepSalesDailyFact` grain (ngày, kênh, SKU), upsert `ON CONFLICT` + `AggregateVersion` | §5: `RptFactSalesLines` grain **dòng chứng từ nguồn**, **thay thế** theo `(ngày, nguồn)` | `ReportingDbContextModelCreatingExtensions.cs:110`; `TongHopBaoCaoService.cs:154-166` |
| D-47 | §3.2/§8: `RepWatermark` theo **projection** + `LastProcessedUtc` | §5.2.3: `RptWatermarks` theo **nguồn**, `LastAggregatedDate` **chỉ tiến** | `AggDailySales.cs:103-150` |
| D-48 | §5.2.1: `RevenueNet = Σ(UnitPrice×Qty − Discount)`; không nói loại chứng từ huỷ | §0 D6/§5.2.1: `Σ thành tiền dòng − chiết khấu chứng từ`; **loại** `IsCancelled`/`Voided`; VAT tách riêng | `TongHopDoanhThu.cs:72-100`; `TongHopBaoCaoService.cs:255-259` |
| D-48 | §5.2.1: dòng đơn tính thành tiền (nguy cơ dùng `LineTotal` gồm VAT) | §5.2.1: thành tiền dòng = `UnitPrice×Qty − Discount` (**trừ** VAT, không dùng `LineTotal`) | `AnhXaNguonBanHang.cs:108-120`; `Order.cs:840` |
| — (code) | §0 hiện trạng: "module Reporting/bảng read-model **chưa có**" | §0: module + **8 bảng `Rpt*`** + job + API **đã có (WP-08)** | `eCommerceDbContext.cs:260-274`; migration `20261104033300_Wp08_BaoCao_Reporting` |
| — (code) | §6/§9: mã lỗi `eCommerce:Reporting:*`, quyền `eCommerce.Reporting.*` | §6/§9: `eCommerce:Reports:*`, `eCommerce.Reports`/`.Aggregate` | `ReportingErrorCodes.cs:11-38`; `eCommerceConsts.cs:340-343` |
| — (Q) | §15 Q3/Q5/Q7 `Open` | Đóng Q3 (code), Q5/Q7 (**D-114 P2/P4**) | `TongHopBaoCaoService.cs:154-166`; `docs/agents/uy-quyen-chu-du-an.md` §3 |
| D-03/D-45/D-17 | Không thiết kế sổ cái kép; không tự ghi công nợ; enum chỉ append | **Không lệch** — `REP-001` chỉ đọc/ghi read-model | `ReportAppService.cs`; `DongBanHang.cs:13-27` |
| D-170 (Q1) | §5.3: Q1 `Open`, chưa rõ `INV-001` ghi mấy bút toán | §5.3/§15.1: `INV-001` ghi **2 bút toán**; `REP-003` đọc theo từng `(WarehouseId, Sku)`, cấm `Transfer=6` | `StockPostingService.cs:128-143,172-197`; `TinhButToanChungTu.cs:43-55` |
| D-171 (Q2) | §5.2.6/§15.2 F7: `EXCLUDE` "chưa từng chạy thật" | §5.2.6/§15.1 Q2/F7: `EXCLUDE` + `btree_gist` **đã chạy thật** (96/96); 4 ca + fallback trước migration | `20261013012648_Add_Tax_Module.cs:118-130`; `PostgreSqlSchemaTests.cs:824-868` |
| D-172 (Q4) | §15.1 Q4: nhịp/lookback/`IsStale` `Open` | §15.1/§14.4: `Closed` — Setting 5 phút/3 ngày/900 s; code 15 phút là **lệch cần sửa** | `ReportingOptions.cs:17-18`; `ReportingAggregationWorker.cs:31` |
| D-173 (Q6) | §7.2/§15.1 Q6: projection COD còn bỏ ngỏ | §7.2/§15.1: `REP-001` **không** có bảng/cột/job COD; nguồn `REC-003`, cờ `CodUnreconciled` ở `REP-003` | kế hoạch (0 code COD trong `modules/Reporting` — `D-173`) |
| D-174 (Q8) | §15.1 Q8: cân nhắc `RepSalesHourlyFact` | §0/§5.2/§15.1: **không** bảng giờ; tổng hợp giờ = `date_trunc('hour', OccurredAtUtc)` lúc đọc | `FactSalesLine.cs:60-61,152` |
| D-270 | §9: `eCommerce.Reporting.Rebuild/PeriodClose/PeriodReopen` | §6.1/§9: `eCommerce.Reports.{Rebuild,PeriodClose,PeriodReopen,Reconcile}` — 4 quyền **con** của `Reports.Default`, chỉ role `admin` tenant | `eCommerceConsts.cs:340-361`; `eCommercePermissionDefinitionProvider.cs:196-204` |
| D-271 | §13 NFR-007: **100 %** lần chạy job có dòng `RepRunLog` | §13/§5.2.4: rebuild/reconcile **luôn**; `Aggregate` **chỉ** khi có việc/lỗi (lượt rỗng vẫn log + metric) | `RepRunLog.cs:29-33`; as-built `W26-2`/`D-275`: `ReportingAggregationWorker.cs:75-171` ghi dòng khi **có việc/lỗi** |
| D-272 | §5.3/§10: rebuild `TonKho` mọi ngày | §3.1/§12: chỉ `FromDate == ToDate == hôm nay (UTC+7)`, `WindowsTotal = 1`; ngày cũ ⇒ `0013` (400) | `KhoangChot.KiemRebuildTonKho:52`; `ReportAdminAppService.cs:93` |
| D-273 | §13 NFR-003/§15.1 Q4: nhịp 5 phút/lookback 3 ngày/`IsStale` 900 s | §13/§15.1: **ngoài `WP-26`**, giữ **15 phút** as-built; mở WP riêng | `ReportingOptions.cs:17-18`; `ReportingAggregationWorker.cs:31` |
| D-274 | §3.3: chỉ mở lại ≥ **20** | §3.3/§6.2/§12: đóng **≥ 10**, mở lại **≥ 20**, rebuild **≥ 10** (sau `Trim`); thiếu ⇒ `0016` (400) | `RepPeriodClose.cs:19-23`; `ReportAdminAppService.cs:571-583` |
| — (arch `#2`/`#9`) | §13: metric `rows_upserted`/`upsert_conflict`, `All` = 16 → 20 | §13: `reporting_rows_written_total`/`reporting_replace_conflict_total`; `All` = **26 → 30** | `eCommerceMetrics.cs:115-171` |
| D-578 / D-695 / D-696 (26/12/2026) | §8.1 BR-012: không nói lệch vừa thấy lúc chốt có được đếm không, dòng lệch đóng khi nào | BR-012 thêm hai câu; `TC-27`, `TC-28` | `ReportAdminAppService.cs:245-252`, `:510-513`; `RepConsistencyCheck.cs:117` (0 bên gọi ngoài test); kế hoạch `WP-32` lát `2b2` |
| D-686 (26/12/2026) | §1, §3.2, §5.2.4: khoảng chỉ tính từ mốc; mọi lượt ghi `LastRunAtUtc`; dòng `BanHang` có khi lượt có dòng, `WindowsTotal = SoNgay` | Thêm kế hoạch: đọc lại 3 ngày; mốc chỉ tiến khi khoảng liền; dòng log chỉ ghi khi có ô đổi | `KhoangTongHop.cs:62-72`; `AggDailySales.cs:134-150`; `NhatKyAggregate.cs:35-39`; kế hoạch `WP-32` lát `2c2` |
| D-711 / D-712 (28/12/2026) | §1, §3.2 (v0.8): khoảng và luật mốc tính từ `mốc + 1`; §3.3, §6.2, §12: chốt được kỳ chưa kết thúc | Khoảng gồm ngày của mốc; `ToDate` ≥ hôm nay ⇒ `0002`; `TC-29` | `KhoangTongHop.cs:43-61`; `AggDailySales.cs:182`; `ReportAdminAppService.cs:241` (`1274be22`) |
| D-719 (28/12/2026) | §3.1: không nói lượt `Running` khi Host dừng; sơ đồ cho `PartiallySucceeded`/`Failed` về thẳng `Running` | §3.1: nhánh "không còn ai chạy", chỉ `Rebuild` chạy tiếp, sơ đồ về `Queued` | `ReportRebuildWorker.cs:53`; `RepRunLog.cs:243-259`; kế hoạch `WP-33` |

---

## Trạng thái triển khai (WP-26 / N89 — BE, `D-270`..`D-274`)

> Cập nhật cuối phiên N89 (27/11/2026), vai `be`, nhánh `feat/gd3-wp26-read-model`.
> Các chỗ trên còn ghi "kế hoạch `WP-32` lát `2b2`", `2c2` và nhịp job 15 phút tả code trước `WP-32`; tiến độ `WP-32` xem mục cùng tên ở cuối [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md).
> Các chỗ ghi ⬜ `WP-33` (`D-719`) đã có code từ lát `1b` (`9cff6294`), xem mục cùng tên ở cuối [`rep-003`](./rep-003-bao-cao-ton-kho-hieu-suat-kenh.md).

**Đã làm (W26-2 BE):**
- Domain `Reporting`: 4 enum (`RepProjection`/`RepRunStatus`/`RepPeriodStatus`/`RepMismatchKind`, `smallint` + CHECK), 3 aggregate `RepRunLog`/`RepConsistencyCheck`/`RepPeriodClose` (máy trạng thái NÉM `0015`), hàm thuần `SoDoiChieu`/`BamKyChot`/`KhoangChot`, `RepIdempotency`, `ReportingLockKeys`, mã lỗi `0010–0017`.
- Application.Contracts: `IReportAdminAppService` + DTO §4.1 (map tay, enum số, 0 PII).
- Application: `ReportAdminAppService` (rebuild/resume/get/list · close/reopen/get/list · reconcile/getLech), `ReportRebuildWorker` (`ICurrentTenant.Change` trước UoW, mỗi ngày một UoW + `GhiCuaSo` cùng commit, terminal UoW riêng, resume từ `CheckpointDate+1`), `TongHopBaoCaoService.ChayKhoangAsync` (không giành khoá toàn cục).
- 🆕 `D-275` (giữ `D-271`): `ReportingAggregationWorker` ghi `RepRunLog` cho lượt `Aggregate` — **có việc** (`BanHang`/`TonKho`) ghi trong **cùng UoW** trước `CompleteAsync`; **lỗi** ⇒ **đúng 1** dòng `Failed` ở UoW **riêng** sau rollback (`LastErrorCode` = `BusinessException.Code` hoặc tên kiểu); **rỗng**/**bỏ nhịp vì khoá** ⇒ **0** dòng. Quyết định ghi dòng tách thành hàm thuần `NhatKyAggregate` (+6 ca unit). ⚠️ Worker thật `DoWorkAsync` **chưa** có harness cho module `Reporting` ⇒ QA dựng khuôn `D-248` (testplan ghi "chưa kiểm được"), **không** đánh dấu đã phủ.
- EF: 3 entity config + 3 `DbSet`; migration `20261126181842_Wp26_VanHanh_BaoCao` do EF sinh, sửa tay 4 unique index `NULLS NOT DISTINCT` (partial đúng §5.2/§5.3/§5.4) + `btree_gist` + `EXCLUDE USING gist` (§5.5). Expand-only (chỉ CREATE TABLE/INDEX/CHECK + EXTENSION/EXCLUDE).
- Permission `eCommerce.Reports.{Rebuild,PeriodClose,PeriodReopen,Reconcile}` (hằng + `AddChild`); `[Authorize]` cấp class + method ghi quyền hẹp.
- 4 metric (`reporting_watermark_lag_seconds`/`reporting_projection_failed_total`/`reporting_rows_written_total`/`reporting_replace_conflict_total`), `All` 26→30, nhãn `projection`; `XC-005` §5.1 cập nhật.
- Endpoint §4.2 (10 route mới trên `ReportsController`) + map 8 mã lỗi ở Host §4.3.
- Test: unit 2283→2342 (+59) gồm domain thuần/máy trạng thái/0013/0014/0016/0017/idempotency/enum/metric/endpoint metadata/`NhatKyAggregate` (D-275); integration 122/122 gồm 4 ca `EXCLUDE` (§10.2: EX-1..EX-5) + 4 unique NND + dòng hệ thống 2 lượt không `23505` + `UX_DangChay`.
- Migration đã áp dev DB bằng `DbMigrator` (sau `pg_dump` `artifacts/pg-dump/N89-W26-2.dump`, 497829 byte); kiểm `__EFMigrationsHistory` + 3 bảng + `EXCLUDE` (`contype='x'`) + 4 NND index.

**Chưa làm / để phiên sau:**
- Đo `EXPLAIN` index mới (NFR-003/007), test 3 instance (NFR-006), TC-06 cách ly 2 tenant/TC-10 resume đầy đủ — để QA ở G4.
- `D-172` (nhịp 5 phút/lookback/`IsStale`) vẫn ngoài `WP-26` (`D-273`); giữ 15 phút as-built.
- Báo cáo `TonKho` đối chiếu chỉ so được hôm nay (ảnh là trạng thái hiện tại — `D-47` ⑦).

**Lệch đã báo (docDeviation):** không có lệch mới ở W26-2 BE; 10 mục `docDeviation #1..#10` của `-arch` §12.1 vẫn chờ BA sửa SRS cùng chuỗi (W26 BA).

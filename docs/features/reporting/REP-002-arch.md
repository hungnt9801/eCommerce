# `REP-002` — Kiến trúc liên module: doanh thu theo mốc giao + lãi gộp (`WP-32`)

> **v0.12**, vai **ARCH**, phiên **N320**, chuỗi `gd3-3`, hàng `W32-5`, nhánh `feat/gd3-wp32-bao-cao-lai-gop`. Mọi lát BE đã có code (§9.1).
> Thiết kế kỹ thuật của [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) (gọi là **SRS**, đang ở v0.24), phần `ShippingHub` mà [`shp-002`](../shipping/shp-002-webhook-trang-thai-van-don.md) v0.4.23 giao cho `WP-32`, và hai câu mới ở BR-012 của [`rep-001`](./rep-001-read-model-job-tong-hop.md) (§4.4). Không code, không sinh migration, không sửa SRS.
> Người ký 26/12/2026 ([biên bản](../../bien-ban-duyet-gd3-3-wp32-2026-12-26.md)): tệp này v0.5 (G2), SRS v0.15, `shp-002` v0.4.23, `rep-001` v0.7.
>
> **Quyết định nền:** `D-566`…`D-572`, `D-577`, `D-578`, `D-581`, `D-183`, `D-610`, `D-622`/`D-623`, `D-631`, `D-172`/`D-273`, `D-171`.
> **Trả lời câu mở:** đã chốt `D-683`, `D-686`, `D-688`, `D-689`, `D-691`, `D-692`, `D-695`, `D-696`; người đã trả lời sáu câu còn lại ở `D-697`…`D-702` (thay cho đề xuất `D-684`, `D-685`, `D-687`, `D-690`, `D-693`, `D-694`); tạm chốt thêm `D-705`…`D-714`, `D-717`. Không câu nào còn chặn lát code. Trạng thái từng câu: §13.
> **Chữ ký:** `REP-002` đỏ cứng ⇒ G2 của tệp này là chữ ký **người**, DEC không tạm duyệt (tiền lệ `D-631`). Phần đổi ở v0.6 chép `D-697`…`D-706`, tách lát 2d2 (§9.1) và viết cách chạy khi cờ tắt (§5.4). Phần đổi ở v0.7 chép `D-707`, `D-709`; ở v0.8 chép `D-710` và khớp câu chữ với code 2d2b, 2g; ở v0.9 chép `D-711`, `D-712`, `D-713`; ở v0.10 chép `D-714`; ở v0.11 chép `D-717` và khớp câu chữ với code sửa sau review (`b5abffda`); ở v0.12 thêm runbook §7.4 và sửa đường lùi chung §10, không đổi thiết kế.
>
> **Dò code:** `codegraph_explore` (5 truy vấn đầu báo bận, chạy lại được) rồi `Read`/`Grep` để lấy số dòng. Chỉ mục `gitnexus` không có `ICostPriceLookup`/`ApplyProviderEvent` (cũ) nên không dùng.
> Tệp `-arch` là tài liệu bổ trợ, ngoài mẫu 16 mục của SRS (khuôn [`REP-001-arch.md`](./REP-001-arch.md)).

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đang có

Hiện trạng trước `W32-2`, kể cả số dòng. Cách chạy hiện nay: §4, §5.

| Việc | Hiện trạng | Nguồn |
|---|---|---|
| Nguồn `DonHang` | Lấy `Order` `!IsCancelled` theo `CreationTime`, chưa đọc `ShippingHub` | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:341-345` |
| Khoảng job tự chạy | `mốc + 1 → hôm nay`; mốc ghi = hôm nay | `KhoangTongHop.cs:62-72`, `TongHopBaoCaoService.cs:232-241` |
| Xoá–chèn một ngày | Xoá **cả hai nguồn** của ngày, rồi chèn | `TongHopBaoCaoService.cs:165-177`, `:277-290` |
| Cổng `0011` | Một lệnh đọc thường, không khoá | `TongHopBaoCaoService.cs:464-478` |
| Chốt kỳ | Khoá Redis `report:period-close` 2 s, đối chiếu, băm, ghi `DaChot` | `ReportAdminAppService.cs:190-263` |
| Rebuild | Mỗi ngày một UoW, khoá Redis `report:rebuild`, **không** giành `report:tong-hop` | `ReportRebuildWorker.cs:102-143` |
| Đối chiếu | Tính lại nguồn bằng `TinhNgayNguonAsync` rồi so với read-model. Không lệch thì trả về ngay, **không** đóng dòng lệch cũ | `ReportAdminAppService.cs:471-492`, `:510-513` |
| Đếm dòng lệch lúc chốt kỳ | Bằng truy vấn DB, trong khi dòng vừa chèn chưa được lưu ⇒ lệch vừa thấy **không** được đếm, kỳ vẫn `DaChot` | `ReportAdminAppService.cs:245-252`, `:536` |
| Mốc `Delivered` của hãng | Có biến `mocSuKien` đã kẹp, **không** lưu riêng | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:302`, `:353`, `:486-492` |
| Giá vốn | Port `ICostPriceLookup` có trong Contracts, nhưng Host **không** resolve được (§6.3) | `CostPriceContracts.cs:108-115`, `CostPriceLookupAdapter.cs:15` |

### 1.2 Trong phạm vi

1. Mốc giao ở `ShippingHub` + cổng đọc (§3).
2. Cổng kỳ chốt dùng chung `REP-002`/`REP-003` (§4).
3. Chuyển nguồn `DonHang` sang mốc giao đã đối soát, ghi theo bao đóng ô (§5).
4. Chụp giá vốn vào fact, gộp phí vào ô ngày (§5.5, §5.6).
5. API đọc lãi gộp + chất lượng dữ liệu + quyền `Reports.GrossMargin` (§6.4, §8).
6. Sửa đăng ký DI của hai adapter giá vốn (§6.3).
7. Đọc lại 3 ngày, nhịp 5 phút, độ tươi và lặp tenant của job (§5.3, §5.7, `D-686`).
8. Chốt kỳ đếm cả lệch vừa thấy; đối chiếu tự đóng dòng lệch đã khớp (§4.4, `D-695`, `D-696`).

### 1.3 Ngoài phạm vi

`ExportAsync`, `RptExportRunLog`, `IReportFactReader` và `GetPeriodAsync` (`ACC-001`/`WP-34`, `D-183`, `D-581`); mọi bảng của `REP-003`; settlement (`REC-002`);
chiều thuế suất; tự chuyển `Order` sang `Delivered` từ `ShipmentDeliveredEto` (việc của `SAL-003`, `SAL-006-arch.md:82`).

---

## 2. Ranh giới module

```text
Host ──► Reporting.Application ──► Reporting.Application.Contracts ──► Reporting.Domain
              │
              ├─(MỚI)─► ShippingHub.Application.Contracts   IDeliveredShipmentReader
              ├─(MỚI)─► Pricing.Application.Contracts       ICostPriceLookup (đã có)
              └─(nợ WP-08, không mở thêm)─► Pos.Domain · Sales.Domain · Inventory.Domain
Reporting.EntityFrameworkCore ──► Reporting.Domain          cài ICongKyChot
```

| # | Luật áp dụng |
|---|---|
| R1 | Hai `ProjectReference` mới, **chỉ** từ `eCommerce.Reporting.Application.csproj`; thêm hai `*ApplicationContractsModule` vào `[DependsOn]` của `ReportingApplicationModule` (gộp một attribute). Không tham chiếu `.Domain`/`.Application` của hai module đó. |
| R2 | `Pricing.Application.Contracts` tham chiếu `Pricing.Domain` (`eCommerce.Pricing.Application.Contracts.csproj:9`) nên `CostPrice` **nhìn thấy được** từ Reporting. Test kiến trúc: assembly `eCommerce.Reporting.Application` không có `eCommerce.Pricing.Domain`, `eCommerce.ShippingHub.Domain` trong `GetReferencedAssemblies()`. |
| R3 | Chiều ngược giữ nguyên: mở rộng `TC15_module_nguon_KHONG_tham_chieu_assembly_Reporting` (`test/eCommerce.Tests/Reporting/RepBatBienTests.cs:236`) thêm assembly `ShippingHub.Application`, `Pricing.Application`. |
| R4 | Đọc `Order`/`OrderLine` qua `Sales.Domain` là ngoại lệ as-built của `WP-08` (SRS §7.2). `WP-32` dùng tiếp trong **đúng** `TongHopBaoCaoService` (gồm cả câu liệt kê tenant ở §5.7) và thêm **một** bảng của chính module đó: `OrderStatusHistory`, chỉ cho câu đếm ở §5.2. Không thêm repository của module khác. |
| R5 | `eCommerce.Web` nạp `ReportingApplicationModule` (`eCommerceApplicationModule.cs:50`) nhưng **không** nạp `ShippingHubApplicationModule` (`eCommerceWebModule.cs:46-88`). Hôm nay Web không resolve dịch vụ báo cáo nào và worker đã tắt (`eCommerceWebModule.cs:135-137`) nên không vỡ. Ai thêm màn báo cáo vào MVC phải nạp module ShippingHub trước. |

Không có sự kiện mới, không có transaction xuyên module: Reporting chỉ **đọc** ShippingHub/Pricing/Sales và chỉ **ghi** bảng của mình.

---

## 3. Mốc giao hàng — `ShippingHub` (`D-567` (4)(5))

### 3.1 Chọn cột mới, không suy từ sổ sự kiện

Cột **`ShpShipments.ProviderDeliveredAtUtc timestamptz NULL`**. Sổ `ShpShipmentEvents` không có `ShipmentId`, phải nối bằng chuỗi `reconcile:{runId}:{shipmentId:N}` nên bị loại.

| Câu hỏi | Trả lời |
|---|---|
| Ai ghi | Chỉ `Shipment.XacNhanDoiSoat` (`Shipment.cs:486-492`), cùng lúc với `ConfirmedAtUtc`. Cột `private set`. |
| Khi nào | Đích `Delivered` và nguồn `Reconciliation`. `Returned`, webhook, kéo, sửa tay: không đụng cột. |
| Giá trị từ `ApplyProviderEvent` | `mocSuKien` (đã kẹp theo `ReceivedAtUtc`, `Shipment.cs:302`), kẹp thêm một lần với `nowUtc`. Không lấy từ `LastProviderEventAtUtc`: webhook trước đó có thể mang mốc muộn hơn (`shp-002` TC-58 (h)). |
| Giá trị từ `ConfirmFromReconciliation` | `nowUtc` (không có mốc hãng). Method này hôm nay chưa có bên gọi trong `modules/**`. |
| Mốc < `CreatedAtUtc` | Ghi `NULL` (bên đọc rơi về `ConfirmedAtUtc`). `ShipmentReconciler` log **một** `Warning` sau `ApplyProviderEvent` (`ShipmentReconciler.cs:389`); entity không có logger. |
| `NULL` nghĩa là | Dòng có trước migration, hoặc mốc hãng vô lý. Luôn đọc bằng `ProviderDeliveredAtUtc ?? ConfirmedAtUtc`. |

```csharp
private void XacNhanDoiSoat(ShipmentStatus target, DateTime mocSuKienUtc, DateTime nowUtc)
{
    Status = target;
    StatusSource = ShipmentStatusSource.Reconciliation;
    ConfirmedAtUtc = nowUtc;
    PendingConfirmStatus = null;
    if (target == ShipmentStatus.Delivered)
    {
        var moc = mocSuKienUtc < nowUtc ? mocSuKienUtc : nowUtc;
        ProviderDeliveredAtUtc = moc < CreatedAtUtc ? null : moc;
    }
}
```

`ShipmentDeliveredEto.DeliveredAtUtc` giữ nguyên nghĩa `= ConfirmedAtUtc` (`ShipmentEtoFactory.cs:145-167`).

### 3.2 Cổng đọc

Assembly `eCommerce.ShippingHub.Application.Contracts`, namespace `eCommerce.ShippingHub.Deliveries`, tệp `Deliveries/IDeliveredShipmentReader.cs`.
Khuôn `ICodLedgerReader`: không `IApplicationService`, không `[Authorize]`, tenant từ data filter, không nhận `TenantId`.

```csharp
public interface IDeliveredShipmentReader
{
    /// Vận đơn Delivered đã đối soát có mốc giao HOẶC ConfirmedAtUtc trong [FromUtc, ToUtc). Keyset (ConfirmedAtUtc, ShipmentId).
    Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default);

    /// Cùng bộ lọc Delivered + Reconciliation, theo tập đơn (1..1000; rỗng, quá 1000 hoặc có OrderId trùng ⇒ ArgumentException).
    /// Đơn không có vận đơn đã giao ⇒ vắng mặt; đơn có nhiều vận đơn đã giao ⇒ trả đủ.
    Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);
}

public sealed class GetDeliveredShipmentPageInput
{
    public required DateTime FromUtc { get; init; }          // Kind = Utc, sai ⇒ ArgumentException
    public required DateTime ToUtc { get; init; }            // > FromUtc
    public DateTime? AfterConfirmedAtUtc { get; init; }      // đi cặp với AfterShipmentId
    public Guid? AfterShipmentId { get; init; }
    public int PageSize { get; init; } = 1000;               // 1..1000
}

public sealed class DeliveredShipmentPageDto
{
    public required IReadOnlyList<DeliveredShipmentDto> Items { get; init; }
    public required bool HasMore { get; init; }
}

public sealed class DeliveredShipmentDto
{
    public required Guid ShipmentId { get; init; }
    public required Guid OrderId { get; init; }
    public required DateTime DeliveryEventAtUtc { get; init; }   // ProviderDeliveredAtUtc ?? ConfirmedAtUtc; luôn <= ConfirmedAtUtc
    public required DateTime ConfirmedAtUtc { get; init; }
}
```

| Điểm | Chi tiết |
|---|---|
| Bên gọi | `TongHopBaoCaoService` (`WP-32`); `REP-003` ở `WP-33`. Bên khác: chưa có. |
| Ba truy vấn của SRS §7.2 | (1) cửa sổ job và (2) nạp đủ một ô dùng chung `GetPageAsync`: mốc giao ≤ `ConfirmedAtUtc` ≤ bây giờ nên với cửa sổ kết thúc ở hiện tại, (1) là tập con trùng với (2). (3) = `GetByOrderIdsAsync`. |
| Cài đặt | Lớp `DeliveredShipmentReader` ở `ShippingHub.Application/Shipments` + `ITransientDependency`; tên khớp quy ước ABP nên tự đăng ký. Mỗi method một câu SQL, chiếu cột, không theo dõi entity. |
| Lọc SQL | `Status = Delivered AND StatusSource = Reconciliation` và `(ProviderDeliveredAtUtc ∈ cửa sổ OR ConfirmedAtUtc ∈ cửa sổ)`. Không dùng `COALESCE` trong `WHERE` để đi được hai index ở §7.1. |
| Tên trường | `DeliveryEventAtUtc`, tránh `DeliveredAtUtc` vì ETO đã dùng tên đó với nghĩa khác. |
| Một đơn nhiều vận đơn đã giao | DB chỉ duy nhất theo `(TenantId, OrderId, Generation)` nên không loại trừ được. Cổng trả **đủ**; bên gọi chọn vận đơn có `(ConfirmedAtUtc, ShipmentId)` nhỏ nhất, log `Warning`, để đơn chỉ tính **một** lần. Phải chọn trên kết quả `GetByOrderIdsAsync`, không chọn trên một trang `GetPageAsync`: trang chỉ chứa vận đơn trong cửa sổ, có thể thiếu vận đơn sớm hơn (§5.4). |
| Đầu vào sai | Ném `ArgumentException` (hoặc lớp con) **trước** mọi truy vấn, khuôn `CodLedgerReader.cs:96-128`: `Kind` khác `Utc`, `FromUtc` ≥ `ToUtc`, con trỏ lẻ cặp, `PageSize` ngoài 1..1000, danh sách đơn rỗng / trùng / quá 1000. Cổng **không** tự bỏ trùng; bên gọi bỏ trùng, chia lô ≤ 1000 và không gọi khi danh sách rỗng. |

Khối mã và bảng này khớp `shp-002` §7.4 (v0.4.23). Lệch nhau thì `shp-002` thắng.

---

## 4. Cổng kỳ chốt dùng chung (`D-572` (3), đóng DOCREV vòng 8 P2 #1)

### 4.1 Hợp đồng

Interface ở `eCommerce.Reporting.Domain/VanHanh/ICongKyChot.cs`; lớp `CongKyChot : ICongKyChot, ITransientDependency` ở `eCommerce.Reporting.EntityFrameworkCore`
(lấy `DbContext` bằng `IRepository<RepPeriodClose, Guid>.GetDbContextAsync()`, khuôn `AddressDirectory.cs:343`).

```csharp
public sealed record KyDaChot(Guid Id, DateOnly Tu, DateOnly Den, DateTime ChotLucUtc);

public interface ICongKyChot
{
    /// GHI: giữ khoá SHARED tới commit rồi MỚI đọc các kỳ DaChot của tenant. Bên giữ khoá được dùng danh sách này tới hết UoW.
    Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default);

    /// CHỐT/MỞ KỲ: giữ khoá EXCLUSIVE tới commit.
    Task GiuDeChotAsync(CancellationToken ct = default);

    /// GHI Ô DonHang: tuần tự hoá job, POST /aggregate và rebuild của cùng tenant (DOCREV vòng 8 P3 #3).
    Task GiuDeGhiDonHangAsync(CancellationToken ct = default);

    /// ĐỐI CHIẾU (lát 2b2): mỗi tenant một lượt ghi/đóng dòng lệch tại một thời điểm, giữ EXCLUSIVE tới commit.
    Task GiuDeDoiChieuAsync(CancellationToken ct = default);

    /// ĐỌC, KHÔNG KHOÁ (lát 2d2): các kỳ DaChot của tenant. Chỉ cho đối chiếu; đường ghi Rpt* phải dùng GiuDeGhiAsync.
    Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default);
}

public static class LuatKyChot   // hàm thuần
{
    public static KyDaChot? TimKy(IReadOnlyList<KyDaChot> ky, DateOnly ngay);
    public static void ChanNeuDaChot(IReadOnlyList<KyDaChot> ky, DateOnly ngay);   // ném Reports:0011
}
```

### 4.2 SQL và hạn chờ

| Method | Lệnh | Hạn chờ mặc định (`ReportingOptions`) |
|---|---|---|
| `GiuDeGhiAsync` | `pg_advisory_xact_lock_shared(KhongGianKyChot, khoaTenant)` | `ChoKhoaGhiGiay = 30` |
| `GiuDeChotAsync` | `pg_advisory_xact_lock(KhongGianKyChot, khoaTenant)` | `ChoKhoaChotGiay = 2` |
| `GiuDeGhiDonHangAsync` | `pg_advisory_xact_lock(KhongGianGhiDonHang, khoaTenant)` | `ChoKhoaGhiGiay` |
| `GiuDeDoiChieuAsync` | `pg_advisory_xact_lock(KhongGianDoiChieu, khoaTenant)` | `ChoKhoaChotGiay` |
| `DocKyDaChotAsync` | một câu `SELECT` thường, không theo dõi entity | không chờ |

- Trình tự mỗi lần: `SET LOCAL lock_timeout = '<n>s'` → lệnh khoá → `SET LOCAL lock_timeout TO DEFAULT`.
- **Hạn lệnh phải dài hơn hạn khoá.** Npgsql tự huỷ một lệnh sau 30 s theo mặc định, repo không đặt khác, và `ChoKhoaGhiGiay` cũng là 30: client có thể huỷ trước, lỗi khi đó không mang `55P03` ⇒ `500` thay cho `409`. Vì vậy chạy lệnh khoá bằng một `DbCommand` riêng gắn vào giao dịch hiện tại, `CommandTimeout = hạn khoá + 10` giây. Không đổi hạn lệnh của `DbContext` hay chuỗi kết nối.
- **Đã đo** trên PostgreSQL 17.12 (container `ecommerce-postgres`, hai phiên, đều `ROLLBACK`): một phiên giữ shared, phiên kia xin exclusive với `lock_timeout = 1s` nhận `canceling statement due to lock timeout`; xin shared thì được ngay. Điểm "chưa xác minh" của `D-572` (3) coi như đóng, TC-42 vẫn giữ ca đo.
- `SqlState = 55P03` (đọc qua `DbException.SqlState`) ⇒ `BusinessException(LockErrorCodes.KhongGianhDuocKhoa)` = `eCommerce:Lock:0001`. Giao dịch đã hỏng, bên gọi để rollback.
- `khoaTenant`: gộp XOR bốn `int` của 16 byte `Guid`, host = 0. Không dùng `GetHashCode()`. Trùng băm chỉ gây chờ thừa.
- Ba hằng không gian đặt trong `ReportingLockKeys`, ba số khác nhau. Repo hôm nay chưa dùng `pg_advisory*` ở đâu nên không đụng số.
- **Fail-closed:** không có UoW hoặc UoW không transactional ⇒ `InvalidOperationException`. Khoá `xact` ngoài transaction nhả ngay, tức là không bảo vệ gì.
- Cần mức cô lập `READ COMMITTED` (mặc định; chỉ đường đọc `gross-margin`, `data-quality` đặt khác, §6.4): lệnh đọc kỳ sau khi có khoá mới thấy bản vừa commit. Cấm chuyển UoW nào **giành khoá** của cổng này (bốn method `GiuDe…`) sang `REPEATABLE READ`. Lệnh cấm không áp cho UoW chỉ đọc, chỉ gọi `DocKyDaChotAsync`, như đường đọc lãi gộp (§6.4).

### 4.3 Chỗ chạm và thứ tự khoá

| Đường | Thứ tự |
|---|---|
| Job / `POST /aggregate` (`ChayAsync`) | Redis `report:tong-hop` (theo tenant từ lát 2g, §5.7) → `GiuDeGhiAsync` → `GiuDeGhiDonHangAsync` → lập S → cổng → ghi |
| Rebuild `DoanhThu` (`ChayKhoangAsync`) | Redis `report:rebuild` → như trên, trong UoW của cửa sổ ngày |
| Ảnh tồn kho (`ChupAnhTonKhoAsync`, `:420`) | `GiuDeGhiAsync` → cổng → ghi |
| `ClosePeriodAsync` (`ReportAdminAppService.cs:198-292`) | Redis `PeriodClose` (`:207`) → **`GiuDeChotAsync`** (`:219`) → đọc kỳ (`:223`), đã `DaChot` ⇒ trả `AlreadyClosed` (`:225-228`) → cổng `0021` (`:231-237`) → **`ToDate ≥ hôm nay` ⇒ `0002`** (`:241`, `D-712`) → `0012`, tạo kỳ (`:243-265`) → **`GiuDeDoiChieuAsync`** (`:269`) → đối chiếu → lưu → đếm (`:270-280`) → băm → `Chot`. Chi tiết §4.4 |
| `RunReconciliationAsync` (lát `2b2`) | Redis `Reconciliation` (`:341-348`) → `GiuDeDoiChieuAsync` → đối chiếu → lưu. **Không** xin `KhongGianKyChot` |
| `ReopenPeriodAsync` | Redis `PeriodClose` (`:278-285`) → `GiuDeChotAsync` → **đọc lại** kỳ → `MoLai`. Hôm nay kỳ được đọc trước khoá (`:272`), phải chuyển xuống. |
| Cổng fail-sớm lúc xếp hàng (`ReportAdminAppService.cs:570-584`) | Giữ nguyên, chỉ là thông báo sớm |

- Bỏ `ChanNeuGiaoKyDaChotAsync` riêng tư của `TongHopBaoCaoService`; mọi nơi dùng `LuatKyChot.ChanNeuDaChot` với danh sách đã đọc dưới khoá. Mã lỗi vẫn `0011`.
- **Danh sách kỳ `DaChot`, đường nào lấy ở đâu:** đường ghi (job, `POST /aggregate`, rebuild, ảnh tồn) dùng danh sách `GiuDeGhiAsync` trả về. Đối chiếu (`TinhNgayNguonAsync`, cả từ `RunReconciliationAsync` lẫn `ClosePeriodAsync`) gọi `DocKyDaChotAsync` **sau** `GiuDeDoiChieuAsync`, một lần cho cả lượt, rồi truyền vào `TinhNgayNguonAsync(ngay, kyChot)` (từ lát 2d2; bộ nạp cũ không cần danh sách này). Khi giữ khoá đối chiếu thì không lượt chốt kỳ nào commit được, nên danh sách không thêm kỳ mới giữa chừng.
- Không khoá chéo: đường ghi xin `KhongGianKyChot` rồi `KhongGianGhiDonHang`; chốt kỳ xin `KhongGianKyChot` rồi `KhongGianDoiChieu`; đối chiếu chỉ xin `KhongGianDoiChieu`. Không đường nào nâng shared lên exclusive trong một giao dịch.
- Chốt kỳ khi có lượt ghi hoặc lượt đối chiếu dài hơn 2 s ⇒ `409 Lock:0001`, người dùng thử lại. Đúng `D-572` (3).
- `BamKyChot`/`SnapshotHash` không đổi (`D-572` (4)).

**Đường lùi:** bỏ các lời gọi khoá, cổng trở về đọc thường; 0 dữ liệu, 0 migration.

### 4.4 Đối chiếu, đóng dòng lệch và chốt kỳ (`D-695`, `D-696`, lát `2b2`)

Sửa hai lỗi có sẵn từ `WP-26`: lệch vừa thấy lúc chốt không được đếm, và dòng lệch đã khớp không có đường đóng. Áp cho cả `BanHang` lẫn `TonKho` bằng một luật. Rebuild **không** đóng dòng nào.

**Kết quả ba trạng thái** (`eCommerce.Reporting.Domain/VanHanh/SoDoiChieu.cs`; chỉ trong bộ nhớ, không lưu DB):

```csharp
public enum TrangThaiSo { KhongSoDuoc = 0, Khop = 1, Lech = 2 }

public sealed record KetQuaSoNgay(TrangThaiSo TrangThai, IReadOnlyList<LechSo> DongLech, IReadOnlySet<RepMismatchKind> LoaiDaKiem);

// SoDoiChieu — hàm thuần: dòng đang mở nào được đóng. KhongSoDuoc ⇒ rỗng.
public static IReadOnlyList<RepConsistencyCheck> ChonDongDong(KetQuaSoNgay ketQua, IReadOnlyList<RepConsistencyCheck> dangMo);

// RepConsistencyCheck — đặt ResolvedAtUtc, để ResolvedBy trống; đã đóng thì không đổi gì.
public void DongDoDoiChieuKhop(DateTime lucUtc);
```

| Phép chiếu, ngày | Trạng thái | `LoaiDaKiem` |
|---|---|---|
| `BanHang`, mọi ngày | `Khop` hoặc `Lech` | `SoDong`, `SoChungTu`, `DoanhThu` |
| `TonKho`, hôm nay | `Khop` hoặc `Lech` | `AnhTonKho` |
| `TonKho`, ngày khác; phép chiếu chưa có bộ so | `KhongSoDuoc` | rỗng |

Dòng được đóng khi đủ cả ba: đang mở ở `(FactDate, Projection)` này · `MismatchKind` thuộc `LoaiDaKiem` · `(MismatchKind, FactKey)` không có trong `DongLech`. Loại ngoài tập (ví dụ `SuKienTre`) giữ mở.

**`DoiChieuMotNgayAsync` (`ReportAdminAppService.cs:471-545`):** `KhongSoDuoc` ⇒ dừng, không đọc, không ghi. Ngược lại **luôn** nạp các dòng đang mở, kể cả khi `Khop` (bỏ nhánh trả về sớm `:510-513`); đóng các dòng `ChonDongDong` trả về; thêm dòng mới như as-built (`:523-542`). Trả thêm số dòng đã đóng. `SoDoiChieu.KiemNgay` giữ nguyên chữ ký; hàm này bọc kết quả của nó thành `KetQuaSoNgay`.

**Hai đường gọi:**

```text
ClosePeriodAsync:
    Redis PeriodClose → GiuDeChotAsync → đọc kỳ; đã DaChot ⇒ trả AlreadyClosed          // as-built + lát 2b
    cờ tắt ⇒ 0021 (D-705);  ToDate ≥ hôm nay ⇒ 0002 (D-712);  kiểm 0012, chèn kỳ Mo
    GiuDeDoiChieuAsync
    DoiChieuKhoangAsync(...)
    LuuDoiChieuAsync()                                                                // MỚI: trước khi đếm
    đếm dòng mở bằng truy vấn DB → KiemConLechChuaXuLy                                // còn ⇒ 0014, cả giao dịch lùi
    log + metric số dòng đã đóng → băm → Chot

RunReconciliationAsync:                    // thêm [UnitOfWork(isTransactional: true)]
    Redis Reconciliation → GiuDeDoiChieuAsync → DoiChieuKhoangAsync → LuuDoiChieuAsync → log + metric

LuuDoiChieuAsync:
    CurrentUnitOfWork!.SaveChangesAsync()  // lưu, KHÔNG commit; không viết "?."
    bắt 23505 ⇒ BusinessException Lock:0001
```

- **Vì sao khoá DB chứ không thêm khoá Redis vào chốt kỳ.** `D-696` (4) cho chọn; tệp này chọn "chốt kỳ giữ cùng khoá đối chiếu", đặt khoá đó ở tầng DB. Khoá Redis nằm trong thân hàm (`await using`, `:341`), nhả khi hàm trả về, còn giao dịch commit **sau** đó. Trong khe này lượt chốt kỳ lấy được khoá Redis nhưng chưa thấy dòng lệch vừa chèn ⇒ `23505`. Khoá Redis của `RunReconciliationAsync` giữ nguyên để báo bận sớm.
- **`23505` vẫn phải ra `Lock:0001`.** Có khoá rồi thì chỉ gặp khi ai đó ghi ngoài hai đường trên. Không bắt thì bộ lọc của Host trả `403 Db:0001` (`BoLocViPhamRangBuocDb`), sai nghĩa. Đọc `DbException.SqlState` qua chuỗi `InnerException` + `ViPhamRangBuocDb.LaViPhamDuyNhat`, khuôn `AddressNormalizer.cs:623`; Reporting.Application không tham chiếu Npgsql. Không thử lại trong cùng giao dịch.
- **Chặn chốt kỳ chưa kết thúc (`D-712`, câu hỏi `REP-002-AQ14`; `1274be22`).** Hàm thuần trong `KhoangChot` (`KhoangChot.cs:52-61`):

  ```csharp
  public static void KiemDaKetThuc(DateOnly toDate, DateOnly homNay);   // toDate ≥ homNay ⇒ KhoangKhongHopLe (Reports:0002, HTTP 400)
  ```

  - `ClosePeriodAsync` là bên gọi duy nhất, ngay sau cổng `0021` và trước lệnh kiểm `0012`. `homNay` = `NgayHomNay()` (`ReportAdminAppService.cs:717`, qua `NgayKinhDoanh.TuUtc`), không lấy ngày UTC. `lyDo` nói kỳ chưa kết thúc. Ngày cuối hợp lệ muộn nhất là hôm qua.
  - Đứng sau nhánh `AlreadyClosed`: gọi lại kỳ đã chốt vẫn trả như cũ. Đứng sau `0021`: cờ tắt vẫn ra `0021`. Kỳ `DaMoLai` chốt lại cũng bị kiểm.
  - **Không** đặt trong `KhoangChot.Kiem` (`KhoangChot.cs:26-46`): rebuild, đối chiếu và hàm dựng `RepPeriodClose` cùng gọi hàm đó, mà rebuild và đối chiếu phải chạy được cho hôm nay. `ReopenPeriodAsync` không bị chặn.
  - Lùi: bỏ một lời gọi; 0 migration, 0 mã lỗi mới.
- **`0014` lùi cả giao dịch** (`D-578` (3)): không có kỳ, dòng lệch vừa thấy và dòng vừa đóng cùng mất. Lần `POST /reconciliation` sau sẽ ghi lại.
- **Hợp đồng:** `KetQuaDoiChieuDto` thêm `SoDongDaDong` (`int`) ⇒ `pnpm gen:api` + `tools/kiem-openapi-drift.ps1`. FE chưa có nơi dùng.
- **Quan sát:** một log `Information` mỗi phép chiếu có dòng được đóng (khoảng ngày, số dòng); counter có sẵn `reporting_projection_failed_total` với `reason=resolved` (nhãn `rep-003` §13 đã chọn), 0 tên metric mới. Phát **sau** khi lưu, với chốt kỳ là sau khi qua `0014`.
- **Test as-built phải sửa dữ liệu:** `TC19_chot_ky_con_dong_lech_MO__nem_0014_va_ky_giu_Mo` (`RepVanHanhAppServiceTests.cs:234`) gieo dòng lệch trong khi nguồn và read-model đều rỗng ⇒ từ nay dòng đó được đóng và ca đỏ. Gieo thêm một hoá đơn chưa tổng hợp để lệch là thật; giữ nguyên khẳng định `0014`. `HaTangBaoCao.Noi` thêm UoW giả.

**Đường lùi:** hoàn tác commit của lát; 0 migration, 0 mã lỗi. Dòng đã tự đóng nhận ra bằng `ResolvedBy` trống và `ResolvedAtUtc` có giá trị.

---

## 5. Job tổng hợp

### 5.1 Xếp ngày — một hàm thuần

`eCommerce.Reporting.Domain/BaoCao/XepNgayGhiNhan.cs`:

```csharp
public enum LoaiXepNgay { GiuNguyen = 0, NgayGiao = 1, NgayXacNhan = 2, BiKyChotChan = 3, KhongCoVanDon = 4 }   // không lưu DB
public readonly record struct MocVanDon(DateTime MocGiaoUtc, DateTime XacNhanUtc);
public readonly record struct KetQuaXepNgay(LoaiXepNgay Loai, DateOnly? Ngay);

public static class XepNgayGhiNhan
{
    public static KetQuaXepNgay Tinh(MocVanDon? vanDon, DateOnly? ngayFactHienCo,
                                     IReadOnlyList<KyDaChot> kyDaChot, int gioLech);
}
```

Xét theo thứ tự, dừng ở dòng đầu tiên đúng:

| Thứ tự | Điều kiện | `Loai` | `Ngay` |
|---|---|---|---|
| 1 | `ngayFactHienCo` thuộc kỳ `DaChot`, **kể cả khi không có vận đơn** | `GiuNguyen` (nhánh i, SRS §4.2) | ngày fact hiện có |
| 2 | `vanDon` trống | `KhongCoVanDon` | trống |
| 3 | Ngày UTC+7 của mốc giao thuộc kỳ mở | `NgayGiao` | ngày giao |
| 4 | Ngày UTC+7 của `ConfirmedAtUtc` thuộc kỳ mở | `NgayXacNhan`; `OccurredAtUtc` của fact vẫn là mốc giao | ngày xác nhận |
| 5 | Cả hai đều `DaChot` | `BiKyChotChan` ⇒ đường ghi ném `0011`. **Cấm** xoá fact cũ rồi không chèn (DOCREV vòng 8 P3 #2) | ngày giao (chỉ đối chiếu dùng) |

Đã chốt (`D-683`): `REP-002` **không** dùng luật so `ClosedAtUtc` của `D-577` (3)(4). Job, rebuild và đối chiếu gọi cùng hàm này. Đơn xác nhận trước lúc chốt mà chưa có fact ⇒ dòng 4 hoặc 5, không bao giờ bỏ qua (TC-83). Đơn huỷ xử lý ở bên gọi (§5.4), hàm này không biết.

### 5.2 Đơn đủ điều kiện

Khi cờ `Reporting:DonHangTheoMocGiao` bật, đơn vào nguồn `DonHang` khi `IDeliveredShipmentReader` trả vận đơn của nó **và** `!Order.IsCancelled`. Cờ tắt: §5.4.

| Điểm người đã chốt | Phương án | Log mỗi lượt, chỉ khi cờ bật |
|---|---|---|
| `D-697`: có đòi `FulfillmentStatus = Delivered` không | **Không đòi** | Một `Warning`, `SoDon` = số đơn lượt đó đã tính vào doanh thu mà trục giao hàng chưa `Delivered`, kể cả đơn ở ô giống hệt không ghi lại (TC-97) |
| `D-698`: đơn không có vận đơn | **0 fact.** Kế toán chọn mốc ghi nhận trước khi bật cờ ở production | Một `Warning`, `SoDon` = số đơn thuộc nhóm này (cách đếm dưới bảng); câu log ghi "không có vận đơn được xác nhận" (TC-98) |

- **`SoDon = 0` vẫn log:** cờ bật ⇒ mỗi lượt đủ hai `Warning`; cờ tắt ⇒ không log cả hai. `SoDon` là trường có cấu trúc (SRS §13). Viết `if (soDon > 0)` làm TC-98 ② đỏ.
- "Lượt" = một lời gọi `ChayLuotAsync` hoặc `ChayKhoangAsync`; rebuild chạy mỗi ngày một UoW nên log theo từng ngày. Đối chiếu không log hai câu này.

**Cách đếm nhóm `D-698`:** đơn chưa huỷ, đang `FulfillmentStatus = Delivered`, có dòng `OrderStatusHistory` với `Axis = "Fulfillment"`, `ToStatus = Delivered`, `OccurredAtUtc` trong cửa sổ của lượt (đổi biên ngày UTC+7 sang UTC), và `GetByOrderIdsAsync` **không** trả vận đơn nào của đơn. `Order` không có cột ngày giao nên phải lấy mốc từ lịch sử. Index `IX_OrdStatusHistory_TenantId_Axis_OccurredAtUtc` sẵn có phục vụ câu này. Chia lô ≤ 1000 khi hỏi cổng.

### 5.3 Tập ngày của một lượt (`D-686`)

Hàm thuần trong `KhoangTongHop`, trả từng ngày kèm lý do *bắt buộc* hoặc *đọc lại*:

| Lượt | Tập ngày | Dùng từ lát |
|---|---|---|
| Tự động (`tu`, `den` trống) | từ `min(BatBuocTu, hôm nay − (LookbackNgay − 1), ngày mốc nhỏ nhất trong các nguồn đã có mốc)` tới hôm nay, cho **cả** `BanLe` và `DonHang`. `BatBuocTu` = `mốc + 1` nhỏ nhất của hai nguồn, nguồn chưa có mốc tính `hôm nay − 29` (30 ngày như as-built) | `2c2`, trên bộ nạp cũ; vế ngày của mốc: `D-711`, từ `1274be22` (`KhoangTongHop.cs:43-61`) |
| Tự động, `DonHang` theo mốc giao | cùng cửa sổ đó, nhưng chỉ dùng để nhặt **đơn mầm**: đơn của mọi vận đơn mà `GetPageAsync(cửa sổ)` trả về, tức có mốc giao **hoặc** `ConfirmedAtUtc` trong cửa sổ (§3.2). Ô bị chạm suy từ đơn mầm (§5.4) | 2d2b, khi cờ bật |
| Có `tu`/`den`, hoặc rebuild | đúng khoảng yêu cầu, mọi ngày là *bắt buộc* | as-built |

- **Ngày trước `BatBuocTu` là ngày *đọc lại*, còn lại là ngày *bắt buộc*.** Vì vậy khoảng luôn chứa ngày của mốc mà không bắt buộc ngày đó (`D-711` (1)). Mốc = D chỉ nói job đã chạy *trong* ngày D: job chết 10:00 ngày D, sống lại từ D+3, mà khoảng bắt đầu ở D+1 thì chứng từ sau 10:00 ngày D mất khỏi báo cáo, không có lỗi (TC-88). Coi ngày của mốc là bắt buộc thì mốc ở ngày cuối kỳ vừa chốt làm lượt đầu kỳ mới ném `0011`, trái TC-89.
- **Trần 366 ngày tính cả ngày của mốc** (`D-711` (3)): mốc đúng `hôm nay − 366` ⇒ `Reports:0003`. Không bỏ ngày của mốc để lách trần; gỡ theo runbook §7.4.
- Ngày *đọc lại* mà `DaChot` ⇒ bỏ **ô** `(BusinessDate, Nguon)` của ngày đó, **đúng một** log `Information` "bỏ ô" cho cả lượt (TC-89 chỉ đếm log này; log "giữ nguyên" ở §5.4 là câu khác). Ngày *bắt buộc* mà `DaChot` ⇒ `0011` như as-built (TC-89).
- Khi cờ bật (từ 2d2b), luật bỏ ô **không** bỏ đơn `DonHang`: cửa sổ nhặt đơn mầm giữ nguyên cả ngày `DaChot`, và mọi đơn mầm chưa huỷ đều qua `XepNgayGhiNhan`. Đơn chưa có fact mà cả hai ngày đích `DaChot` ⇒ lượt tự động ném `0011` (TC-83 (b)); đơn đã có fact ở ngày `DaChot` ⇒ giữ nguyên, không ném (TC-83 (d)).
- `LookbackNgay`: ABP Setting `Reporting.LookbackNgay`, mặc định 3; trống, sai, < 1 hoặc > 366 ⇒ 3. Đọc trong ngữ cảnh tenant của lượt.
- Với `DonHang`, đọc lại là bắt buộc cả khi không có `D-686`, vì `ConfirmedAtUtc` gán trước commit (`D-577` (2)).
- UoW của lượt phải transactional (§4.2).

**Ghi mốc của `BanLe`/`DonHang`** (lát `2c2`, `AggDailySales.cs:178-201`): `RptWatermark.GhiNhanKhoang(tuNgay, denNgay, homNay, lucUtc, soDong)`, trả `true` khi khoảng **liền** với mốc. Nguồn đã có mốc thì liền ⇔ `tuNgay ≤ mốc`, tức khoảng phủ **cả ngày của mốc** (`D-711` (2)). Gọi ở cuối mọi lượt `ChayAsync` thành công có khoảng khác rỗng, kể cả lượt không ghi ô nào.

| Khoảng của lượt | `LastAggregatedDate` | `LastRunAtUtc` | `LastRowCount` |
|---|---|---|---|
| Hở: `tuNgay` > `mốc` (`D-711`); chưa có mốc thì `tuNgay` > `hôm nay − 29` **hoặc** `denNgay` < `hôm nay − 30` (vế sau: `D-709`, từ lát 2g) | giữ | giữ | giữ |
| Liền, `denNgay` < hôm nay | tiến tới `denNgay` nếu lớn hơn | **giữ** | ghi |
| Liền, `denNgay` = hôm nay | như trên | ghi | ghi |

- Lượt hở vẫn tính lại ô của nó và trả `200`; log một `Information` nói mốc giữ nguyên. Trước `2c2` mọi lượt đều đẩy mốc: job dừng từ 01/12, gọi tay riêng 10/12 thì các ngày 02–07/12 không bao giờ được tính (TC-94 (b)).
- **`mốc + 1 .. hôm nay` là khoảng hở** (`D-711` (2)): coi là liền thì một lần gọi tay đẩy mốc lên hôm nay và phần còn thiếu của ngày mốc mất hẳn. Gọi tay chỉ gửi `denNgay` cũng rơi vào đây, vì `KhoangTongHop.XacDinh` lấy đầu khoảng = `mốc + 1` nhỏ nhất (`KhoangTongHop.cs:95-97`; giữ nguyên theo `D-713` (4)): ô vẫn ghi, trả `200`, mốc đó giữ nguyên, lượt tự động sau bù. Muốn đẩy mốc thì gửi `tuNgay` ≤ ngày của mốc.
- Chưa có mốc mà gọi tay riêng hôm nay ⇒ mốc vẫn trống, lượt tự động sau đó chạy đủ 30 ngày (TC-94 (c)). Số 29 = `KhoangTongHop.SoNgayLanDau − 1`, dùng hằng đó.
- Lượt liền nhưng kết thúc ở ngày cũ không đổi `LastRunAtUtc`; nếu đổi, báo cáo hôm nay trông như vừa tổng hợp (§6.4, TC-94 (a)).
- Xét liền **riêng từng dòng mốc**. Đầu khoảng tự động ≤ ngày mốc của mọi nguồn đã có mốc, và ≤ `hôm nay − 29` khi có nguồn chưa có mốc. Nhờ vậy lượt tự động luôn liền với cả hai mốc. Hai chỗ (`XacDinhTuDong`, `GhiNhanKhoang`) phải luôn đổi **cùng** nhau: chỉ đổi `GhiNhanKhoang` thì sau khi job nghỉ dài, lượt tự động tự thấy mình hở và mốc đứng yên.
- `KhoangTongHop.NgayChuaTongHop` không đổi: vẫn cho `BatBuocTu`, và cho điều kiện liền của nguồn **chưa có** mốc.
- `GhiNhan` cũ giữ nguyên cho `TonKho`: ảnh tồn chỉ chụp cho hôm nay nên không có khái niệm liền. Rebuild không đụng mốc, như as-built.

### 5.4 Bao đóng S và ghi

"Ô" = cặp `(BusinessDate, Nguon)`. Hai luật *tách nguồn khi xoá* và *ô giống hệt* có từ lát `2c2`; bao đóng S viết ở 2d1, nối vào đường ghi ở 2d2a. Khối dưới là cách chạy khi cờ **bật** (`BoNapDon.cs`, `BaoDongNgay.cs`, `TongHopBaoCaoService.cs:384-450`); cờ tắt khác ở bảng cờ cuối mục.

```text
kyChot = GiuDeGhiAsync();  GiuDeGhiDonHangAsync()

NapDon(orderIds):                                    // chỗ DUY NHẤT lấy mốc của đơn; GetByOrderIdsAsync còn được gọi để đếm (§5.2)
    bỏ trùng; rỗng ⇒ trả rỗng, KHÔNG gọi cổng; chia lô ≤ 1000
    vanDon = dòng (ConfirmedAtUtc, ShipmentId) nhỏ nhất của mỗi đơn, đơn có > 1 dòng ⇒ log Warning
    kèm Order + OrderLine, KHÔNG lọc IsCancelled
    kèm ngayCu = ngày fact hiện có, tra theo (Nguon, SourceLineId)       // UNIQUE sẵn có

XepDon(đơn):                                         // chỉ đường GHI; đối chiếu xem dưới khối này
    ngayCu mở và ngayCu ∉ S ⇒ vào hangDoi                                // kể cả đơn huỷ
    đơn huỷ ⇒ không có ô đích, dừng
    kq = XepNgayGhiNhan.Tinh(vanDon, ngayCu, kyChot, gioLech)
        GiuNguyen     ⇒ không ghi, đếm để log Information "giữ nguyên" theo ô
        KhongCoVanDon ⇒ không có ô đích
        BiKyChotChan  ⇒ ném 0011
        còn lại       ⇒ xếp đơn vào ô kq.Ngay; kq.Ngay ∉ S ⇒ vào hangDoi

ThuocO(đơn, D):                                      // chỉ dùng cho ngày do bao đóng kéo thêm
    D ∈ ngayCu ⇒ đúng;  đơn huỷ ⇒ sai
    kq = XepNgayGhiNhan.Tinh(...);  đúng ⇔ kq là BiKyChotChan hoặc kq.Ngay = D       // bị chặn vẫn nhận, để XepDon ném 0011

S = {}
lượt tự động:           yeuCau = {};  XepDon mọi đơn của NapDon(OrderId của GetPageAsync(cửa sổ §5.3, mọi trang))
có tu/den hoặc rebuild: yeuCau = các ngày yêu cầu;  hangDoi = yeuCau
lặp khi còn ngày D trong hangDoi (nhỏ trước), D ∉ S:
    S += D
    ungVien = NapDon(OrderId của GetPageAsync([D, D+1) UTC+7, mọi trang) ∪ OrderId của fact DonHang đang ở ô D)
    D ∈ yeuCau ⇒ XepDon mọi ungVien;  D ∉ yeuCau ⇒ chỉ XepDon ungVien có ThuocO(đơn, D)
mỗi ô của S: ChanNeuDaChot                                               // hàng rào cuối
tính DongTongHopNgay + giá vốn + phí từng ô
ô nào giống hệt bản đang lưu ⇒ bỏ qua, không xoá không chèn
xoá fact + ô gộp của các ô còn lại, ngày tăng dần;  chèn, ngày tăng dần
```

- **Nhặt đơn mầm không lọc đơn huỷ:** đơn huỷ không có ô đích, nhưng ô mở đang chứa fact của nó phải vào S để dòng đó rời doanh thu (TC-44 ③). Đơn huỷ không qua `XepNgayGhiNhan` nên không bao giờ gây `0011`; fact của nó ở ngày `DaChot` thì giữ nguyên.
- **`GetPageAsync` chỉ cho biết đơn nào liên quan;** mốc giao luôn lấy từ `NapDon`. Một đơn có hai vận đơn đã giao ở hai ngày mà chọn theo từng trang thì mỗi ô chọn một vận đơn khác nhau, đơn rơi vào hai ô và lượt vỡ `23505`.
- Mỗi đơn chỉ xếp một lần trong một lượt; gặp lại ở ô khác thì bỏ qua (nhớ theo `OrderId`). Đơn bị `ThuocO` loại ở một ngày **chưa** tính là đã xếp.
- **Tách hai nguồn:** mọi `DELETE` có `&& x.Nguon == nguon` (`TongHopBaoCaoService.cs:510-511`). Thiếu vế này thì tính lại ô `DonHang` sẽ xoá mất doanh thu `BanLe` của ngày đó (TC-82). Test `TC16` (`RepBatBienTests.cs:302`) đòi lệnh xoá nằm trong `TongHopBaoCaoService.cs` và cùng dòng với `BusinessDate ==`.
- **S chỉ lan theo đơn thật sự đổi ô** (`BaoDongNgay.cs:113-154`, từ `b5abffda`; [review lát A](../../reviews/REP-002-a-review.md) #1):
  - Ngày **được yêu cầu** nhận mọi ứng viên. Lượt gọi tay đẩy được mốc, nên đơn bị bỏ lại ở đó có thể không còn lượt nào nhặt làm đơn mầm.
  - Ngày **do bao đóng kéo thêm** chỉ nhận đơn đang có fact ở ngày đó, có ngày ghi nhận = ngày đó, hoặc bị kỳ chốt chặn (để ném `0011`). Trước đây ngày này nhận cả đơn chỉ được *xác nhận* trong ngày mà giao từ hôm trước; đơn ấy kéo tiếp ngày giao của nó, nên S lùi qua hết khoảng mở, có thể vượt 366 ngày và chặn cả `BanLe`.
  - **Hệ quả:** một ứng viên chưa có fact ở ngày được yêu cầu vẫn có thể kéo thêm ngày đích của nó, nhưng đúng **một bước**: ngày đích đó là ngày kéo thêm nên không nhận tiếp ứng viên kiểu này. Vì vậy ô ngoài khoảng yêu cầu vẫn có thể bị ghi (§10 K6). Đi xa hơn một bước chỉ khi ngày kéo thêm có đơn đang giữ fact ở đó mà ngày ghi nhận đã đổi.
  - S hội tụ vì mỗi ngày và mỗi đơn chỉ xét một lần. Quá 366 ngày ⇒ `Reports:0003`, chia khoảng nhỏ hơn.
- Ngày fact của một đơn: mọi dòng của đơn ở cùng ngày. Gặp hai ngày khác nhau (dữ liệu hỏng) ⇒ cả hai vào S; nếu một ngày `DaChot` thì áp dòng 1 của bảng §5.1.
- "Ô giống hệt" so tập dòng fact (kể cả giá vốn) + dòng gộp + các cột phí; ô phí `NULL` luôn coi là khác. Nhờ vậy lookback không ghi lại 3 ngày dữ liệu mỗi 5 phút và `RepRunLog` chỉ có dòng khi số thật sự đổi (`D-271`).
- `ChungTuBanHangNguon.NgayKinhDoanh`/`XayRaLucUtc` của đơn nhận từ ngoài, qua hai tham số bắt buộc `ngayKinhDoanh`, `xayRaLucUtc` của `AnhXaNguonBanHang.TuDonHang` (`AnhXaNguonBanHang.cs:70-74`); không suy lại từ `CreationTime`.

**Kết quả của lượt và dòng `RepRunLog`** (lát `2c2`, `NhatKyAggregate.cs`). Khoảng của lượt và khoảng đã ghi là hai thứ khác nhau, không dùng chung trường:

```csharp
// eCommerce.Reporting.Application — nội bộ, không ra HTTP
public sealed record KetQuaLuotTongHop(KetQuaTongHopDto Dto, DateOnly? NgayGhiDau, DateOnly? NgayGhiCuoi, int SoOGhi, int SoDongGhi);

public Task<KetQuaLuotTongHop> ChayLuotAsync(DateOnly? tu, DateOnly? den, bool ghiAnhTonKho);              // worker gọi
public async Task<KetQuaTongHopDto> ChayAsync(...) => (await ChayLuotAsync(...)).Dto;                       // chữ ký cũ, ReportAppService gọi
```

| Trường | Nghĩa |
|---|---|
| `Dto.TuNgay`, `DenNgay`, `SoNgay`, `Rong` | Khoảng **của lượt**, như as-built. Lượt tự động = cửa sổ §5.3 (thường 3 ngày). Gọi tay một ngày ⇒ `SoNgay = 1` kể cả khi ô giống hệt (`apps/admin-web/e2e/tests/08-xuat-csv.spec.ts:31`) |
| `Dto.SoDongSuKien`, `SoDongTongHop` | Tổng dòng của mọi ô lượt đã **tính**, kể cả ô giống hệt không ghi lại. `LastRowCount` của mốc dùng số này |
| `NgayGhiDau`, `NgayGhiCuoi` | Ngày nhỏ nhất, lớn nhất trong các ô thật sự xoá–chèn, cả ô ngoài khoảng; không ô nào ⇒ cả hai trống |
| `SoOGhi`, `SoDongGhi` | Số ô và số dòng fact đã xoá–chèn |

- `NhatKyAggregate.QuyetDinh` nhận `KetQuaLuotTongHop`. `SoOGhi = 0` ⇒ **không** có dòng `BanHang`. `SoOGhi > 0` ⇒ một dòng: `FromDate = NgayGhiDau`, `ToDate = NgayGhiCuoi`, `WindowsTotal = NgayGhiCuoi − NgayGhiDau + 1`, `RowsWritten = SoDongGhi` (được phép bằng `0`: ô vừa bị làm rỗng vẫn là thay đổi). Luật `TonKho` không đổi.
- Vòng `GhiCuaSo` từng ngày trong worker (`ReportingAggregationWorker.cs:194-197`) luôn khớp `WindowsTotal`: chỉ hôm nay đổi ⇒ 1 cửa sổ; ghi 30/11 và 05/12 ⇒ 6 cửa sổ, bốn ngày giữa có 0 dòng. Không đặt `WindowsTotal` theo `SoNgay` hay theo số ô: cả hai làm `RepRunLog` ném `0015` (`RepRunLog.cs:185-188`, `:203-206`) và cả lượt lùi, lặp lại mỗi nhịp.
- Ô nào đã ghi thì liệt kê trong log `Information` cuối lượt.
- Rebuild: `ChayKhoangAsync` trả `SoDongGhi` của UoW ngày đó, kể cả ô ngoài ngày; `GhiCuaSo(ngay, …)` vẫn dùng ngày yêu cầu.

**Đối chiếu và chốt kỳ** (lát 2d2). `TinhNgayNguonAsync(D, kyChot)` (`TongHopBaoCaoService.cs:288-295`) dùng **cùng** `NapDon` và `BaoDongNgay.Xep` (gọi `XepNgayGhiNhan.Tinh`), chỉ đọc, không có vòng lặp S:

```text
kyChot  = DocKyDaChotAsync()                                             // §4.3, một lần cho cả lượt
ungVien = NapDon(OrderId của GetPageAsync([D, D+1) UTC+7, mọi trang) ∪ OrderId của fact DonHang đang ở ô D)
nguồn DonHang của D = đơn trong ungVien có  !IsCancelled  VÀ  Xep(đơn, kyChot, gioLech).Ngay == D
```

| Đơn | Tính vào ngày nào | Kết quả đối chiếu |
|---|---|---|
| Có fact ở ngày `DaChot`, **không có vận đơn** (fact `WP-08`, K1) | ngày fact (`GiuNguyen`) | khớp, 0 lệch giả |
| Có fact ở ngày `DaChot`, có vận đơn | ngày fact | khớp |
| Có fact ở ngày mở, không có vận đơn (cờ bật) | không ngày nào | lệch, đúng: chưa rebuild sau khi cờ bật (§7.4) |
| **Đã huỷ** sau khi chốt, fact ở ngày `DaChot` | không ngày nào | lệch ở kỳ đã chốt, như as-built. Kỳ đã chốt không sửa; muốn đổi số thì mở lại kỳ → rebuild → chốt lại, dòng lệch tự đóng (§4.4) |
| Giao và xác nhận đều ở kỳ `DaChot`, chưa có fact hoặc fact đang ở ô mở (`BiKyChotChan`) | ngày giao, **không** ném `0011` | lệch ở kỳ đã chốt. Fact đang ở ô mở thì ô đó cũng lệch, kỳ mở chưa chốt được; xử lý như `0011` của job: mở lại một trong hai kỳ |

Viết hai cài đặt riêng cho job và đối chiếu ⇒ mọi kỳ cũ báo lệch giả và không chốt được (`0014`, có hiệu lực từ lát `2b2`).

**Cờ `Reporting:DonHangTheoMocGiao`** (`D-700`, lát 2d2): `ReportingOptions.DonHangTheoMocGiao`, `bool`, mặc định `true` (không cấu hình ⇒ bật), chung cho mọi tenant. Phần tổng hợp đọc cờ ở **một** chỗ, `TongHopBaoCaoService.TaoBoNap` (`:456-458`), dùng cho cả đường ghi lẫn đối chiếu. Khác nhau ở bốn điểm:

| Điểm | Cờ bật | Cờ tắt |
|---|---|---|
| Ứng viên của ô D (hợp với đơn có fact đang ở ô D, cả hai trạng thái) | `GetPageAsync([D, D+1))` | đơn có `CreationTime` trong `[D, D+1)` UTC+7 |
| `NapDon` lấy mốc | `GetByOrderIdsAsync` | `MocVanDon.TuNgayTao(CreationTime)` = `(CreationTime, CreationTime)`, không gọi cổng ⇒ không bao giờ `KhongCoVanDon` |
| `hangDoi` đầu lượt tự động | rỗng, xếp từ đơn mầm | các ngày của cửa sổ sau khi bỏ ngày đọc lại `DaChot`, như lát `2c2`; **không** dùng đơn mầm, nên đơn **chưa có fact** tạo trong ngày đã chốt không làm lượt ném `0011` (TC-99 ①: số bằng bản cũ). Đơn đã có fact: hàng dưới |
| Ngày tạo thuộc kỳ `DaChot`, fact đang ở ngày **mở** (`D-707`) | cả hai ngày đích `DaChot` ⇒ `0011` (`D-683`) | giữ đơn ở ô đang chứa fact: `GiuOMo`, `Ngay = ngayCu`; ô đó vẫn tính lại. Không ném |

**Nhánh `GiuOMo`** (`D-707`, `XepNgayGhiNhan.cs:62-66`, gỡ cùng cờ). Ca gặp: đơn tạo 28/11, giao 05/12, fact ở 05/12, chốt tháng 11, rồi tắt cờ. Thiếu nhánh này thì cả lượt ném `0011`, doanh thu `BanLe` cũng đứng.

```csharp
public enum LoaiXepNgay { …, KhongCoVanDon = 4, GiuOMo = 5 }                                               // thêm ở cuối, không lưu DB
public readonly record struct MocVanDon(DateTime MocGiaoUtc, DateTime XacNhanUtc)
{
    public bool TheoNgayTao { get; init; }                                                                 // chỉ TuNgayTao đặt true
    public static MocVanDon TuNgayTao(DateTime creationTimeUtc) => new(creationTimeUtc, creationTimeUtc) { TheoNgayTao = true };
}
```

- Bảng năm dòng ở §5.1 không đổi. Tới dòng 5 (`BiKyChotChan`), nếu `ngayFactHienCo` có giá trị và `vanDon.TheoNgayTao` thì `Tinh` trả `(GiuOMo, ngayFactHienCo)`. Ngày đó chắc chắn mở, vì fact ở ngày `DaChot` đã dừng ở dòng 1.
- "Cờ tắt" đi theo dữ liệu (`TheoNgayTao`), không thêm tham số cho `Tinh` và `TinhAsync`. Đường ghi và đối chiếu cùng lấy mốc từ `NapDon` nên không thể một bên có nhánh này, một bên không.
- `XepDon` xử như nhánh "còn lại" (xếp vào ô `kq.Ngay`), **không** như `GiuNguyen`: `GiuNguyen` không ghi, ô mở sẽ mất đơn.
- `KetQuaBaoDong.SoDonGiuOMo` đếm theo ngày. Lượt ghi có đơn như vậy ⇒ **một** `Warning` gồm `SoDon` và `NgayGiuOMo` (danh sách ngày); không có thì không log. Đối chiếu không log.
- Người gọi yêu cầu đích danh một ngày `DaChot` vẫn nhận `0011` ở cả hai trạng thái cờ.

Cờ tắt vẫn qua `XepDon`, bao đóng S, hai khoá giao dịch, xoá đúng nguồn, giữ fact ở kỳ `DaChot`: thiếu một trong các phần đó thì tắt cờ rồi rebuild vấp `23505` (TC-99 ⑤). Ngoài phần tổng hợp, cờ còn đổi ba chỗ:

- **Chốt kỳ (`D-705`):** cờ tắt ⇒ `ClosePeriodAsync` ném `ChotKyKhiCoMocGiaoTat` = `eCommerce:Reports:0021`, map `409`. Chỗ ném: `ReportAdminAppService.cs:231-237`, ngay sau nhánh `alreadyClosed: true`, trước khi tạo kỳ (`:261-265`) và đối chiếu. Chỉ xét giá trị cờ, không xét tên môi trường, không miễn kỳ chỉ có bán lẻ. `ReopenPeriodAsync`, rebuild, `RunReconciliationAsync` không bị chặn.
- **Câu `DinhNghiaTien` (`D-706`; nguyên văn hai câu nối theo `D-708`):** `ReportingConsts` có `DinhNghiaDoanhThu` làm phần chung, hai hằng câu nối và **một** hàm chọn theo cờ, `DinhNghiaTien(bool)`. `ReportAppService` gọi hàm này ở một thuộc tính (`:59`), ba chỗ trả DTO (`:83`, `:114`, `:260`) đọc thuộc tính đó; không chỗ nào đọc hằng trực tiếp. Nguyên văn ở SRS §11. `ReportingConsts` nằm ở `Application.Contracts` nên hàm nhận `bool`, không nhận `ReportingOptions`.
- **Hai `Warning`** ở §5.2.

**Lùi:** đặt cờ `false` rồi rebuild `DoanhThu` khoảng mở. Không bắt buộc mở kỳ đã chốt (`D-707`): số của kỳ đó giữ nguyên, đơn `GiuOMo` ở lại ô đang chứa fact. Chỉ mở kỳ khi muốn đưa đơn về đúng ngày tạo. Các bước: runbook §7.4.

**Nằm ở đâu trong code** (2d2a `a95052f1`, 2d2b `a68a277e`):

| Chỗ | Việc |
|---|---|
| `BoNapDon.cs:19-31` | `vanDonDaGiao` kiểu `IDeliveredShipmentReader?`, `null` = theo ngày tạo. `TaoBoNap` lấy cổng khi cờ bật (thiếu cổng ⇒ ném, không rơi về ngày tạo) và truyền `null` khi tắt |
| `NapDonAsync` (`BoNapDon.cs:89-114`) | Đọc `Order` trước rồi mới lấy mốc. Không có cổng ⇒ `MocVanDon.TuNgayTao(CreationTime)` cho mọi đơn |
| `NapUngVienAsync` (`BoNapDon.cs:37-48`) | Ứng viên của ô D, dùng cho cả đường ghi lẫn đối chiếu: `NapDonAsync` trên hợp của **hai nguồn**: (1) đơn có mốc trong `[D, D+1)` UTC+7 theo bảng cờ, **không** lọc `IsCancelled`; (2) `DocumentId` của fact `DonHang` có `BusinessDate = D`. Thiếu (2) thì đơn có fact ở ô D nhưng mốc ở ngày khác bị xoá mất |
| `BaoDongNgay.Xep` (`BaoDongNgay.cs:167-179`) | Chọn ngày fact rồi gọi `XepNgayGhiNhan.Tinh`. `XepDon` và đối chiếu cùng gọi, nên đơn có hai ngày fact cho cùng kết quả |
| `TinhVaGhiAsync` (`TongHopBaoCaoService.cs:384-450`), bên gọi: `ChayLuotAsync`, `ChayKhoangAsync` | Gọi `BaoDongNgay.TinhAsync`. Lượt tự động khi cờ bật: ngày yêu cầu rỗng, xếp từ đơn mầm (`NapDonMamAsync` trên cả cửa sổ, gồm ngày đã chốt). Còn lại: ngày yêu cầu = kết quả `ChonNgayDuocGhi` hoặc `[ngay]`, không đơn mầm |
| Cùng hàm, phần tính ô | `BanLe` tính cho các ngày yêu cầu; `DonHang` tính cho **mọi ngày của S**. Duyệt theo ngày, **không** duyệt khoá của `DonTheoNgay`: ngày vắng mặt ở đó là ô rỗng, vẫn phải xoá fact cũ, không thì `23505` hoặc đếm hai lần. Bản đang lưu đọc từ ngày đầu tới ngày cuối của hợp hai tập ngày đó |
| `ChupGiaVonAsync` (`:537`) | Giá vốn giữ theo `(nguồn, dòng, ngày)`; đơn `GiuOMo` ở nguyên ngày nên giữ giá vốn đã chụp, đơn đổi ngày thì tra lại |
| `AnhXaNguonBanHang.TuDonHang`, gọi ở `TongHopBaoCaoService.cs:687` | `ngayKinhDoanh` = ngày của ô, `xayRaLucUtc` = `VanDon.MocGiaoUtc`. Suy lại từ `CreationTime` thì đơn `GiuOMo` rơi về ngày đã chốt. Trống vận đơn (chỉ gặp khi đối chiếu fact cũ ở kỳ đã chốt) ⇒ dùng `CreationTime` |
| `TinhNgayNguonAsync` (`:288-295`) | `kyChot` do bên gọi đọc bằng `DocKyDaChotAsync`, một lần mỗi lượt đối chiếu (`ReportAdminAppService.cs:457`) |

### 5.5 Chụp giá vốn (`D-566`)

- Gọi `GetApprovedCostManyAsync` một lần cho cả lượt, đầu vào là các cặp `(Sku, BusinessDate)` phân biệt; ghép kết quả theo **thứ tự** đầu vào.
- Chép nguyên `AmountValue` khi `CurrencyCode` bằng VND (không phân biệt hoa thường). Khác VND hoặc trống ⇒ `NULL` + `CostMissing`, một `Warning` gom theo ngày.
- **Giữ số đã chụp:** fact cũ của cùng `SourceLineId` có `CostMissing = false` và cùng `BusinessDate` ⇒ dùng lại `CostUnitAmount` cũ, không tra lại. Thiếu bước này, xoá–chèn ở lookback sẽ thay giá vốn cũ bằng giá mới và làm TC-25/TC-36 đỏ. Dòng đang `CostMissing` thì tra lại, nhưng **chỉ khi ô của ngày đó được tính lại**: ngày còn trong khoảng đọc lại (§5.3), hoặc có rebuild / gọi tay khoảng đó. Giá vốn duyệt muộn hơn thì ngày cũ không tự cập nhật (`D-717` (3)); trước khi chốt kỳ phải rebuild theo runbook §7.4.
- Áp cho cả `BanLe` và `DonHang`.

### 5.6 Phí (`D-570` (3), `D-691`, `D-692`)

Năm cột của ô, tính trong hàm thuần `TongHopDoanhThu` trên **đúng** tập chứng từ của `DocumentCount` (`ctCoDong`, `TongHopDoanhThu.cs:178-180`: đơn không có dòng thì không đếm ở đâu cả):

| Cột | Cách tính |
|---|---|
| `ChannelFeeAmount` | Σ `Order.ChannelFeeAmount` (`Order.cs:173`) của đơn có giá trị |
| `ShippingFeeActualAmount` | Σ `Order.ShippingFeeActual` (`Order.cs:133`) của đơn có giá trị |
| `SettlementPendingCount` | số đơn có `ChannelFeeAmount` khác `NULL`; đếm theo phí ở đơn, không theo số sau làm tròn |
| `ShippingFeeMissingCount` | số đơn có `ShippingFeeActual` trống. Phí bằng `0` là đã biết, không đếm |
| `ChannelFeeMissingCount` | số đơn có `ChannelShopId` mà `ChannelFeeAmount` trống. Đơn không phải đơn sàn không đếm; phí bằng `0` không đếm |

- **Làm tròn hai cột tiền:** nguồn là `numeric(18,4)`, cột gộp `numeric(18,2)` ⇒ `Math.Round(Σ, 2, AwayFromZero)` **một lần** ở tổng ô (khuôn `TongHopDoanhThu.cs:182-197`), không để PostgreSQL tự ép kiểu, không dùng `IRoundingPolicy` (`D-691`). Tầng đọc không làm tròn lại.
- Ô `BanLe` ghi `0` cho cả năm cột. Job mới không bao giờ ghi `NULL`.
- Hai số `…MissingCount` **không** đổi lãi gộp, cầu nối hay cờ nào, và không phải `CostMissing` (`D-692` (4)).
- `ChungTuBanHangNguon` (`TongHopDoanhThu.cs:12-21`) thêm phí sàn, phí ship và "có `ChannelShopId`"; `AnhXaNguonBanHang.TuDonHang` điền.

**Hôm nay cả hai trường phí trên đơn chưa có code sản xuất nào ghi** ⇒ mọi tổng phí bằng 0 và mọi đơn đều nằm trong số đếm thiếu phí ship: §10 K7, §13.2.

### 5.7 Lặp tenant của `ReportingAggregationWorker` (lát 2g, `D-686` (3))

Đã làm ở `4218e79e` (`ReportingAggregationWorker.cs:54-171`): mỗi nhịp chạy host rồi lần lượt từng tenant có dữ liệu. Trước lát 2g worker chỉ chạy một lượt ở host, nên đơn sàn mang `TenantId` của shop (`MarketplaceOrderFactory.cs:85`) không vào báo cáo.
Trong `src/**` chưa có `AbpMultiTenancyOptions` hay `UseMultiTenancy`, tức là HTTP luôn ở host; vòng lặp chỉ đổi số người dùng nhìn thấy khi bật đa tenant. Vẫn cần ngay vì Setting theo tenant không có nghĩa nếu thiếu nó.

| Điểm | Chốt |
|---|---|
| Danh sách tenant | `TongHopBaoCaoService.LietKeTenantAsync()` (`:227-245`): UoW đọc riêng, `IDataFilter.Disable<IMultiTenant>()`, `SELECT DISTINCT "TenantId"` trên `RptWatermarks`, hoá đơn bán lẻ, đơn hàng, tồn kho; hợp lại, **luôn** thêm host (`null`). Khuôn `LoyaltyJobGate.LietKeTenantAsync`. Repo không có danh mục tenant (0 tham chiếu `ITenantRepository`). UoW này đóng trước khi đổi tenant. |
| Thứ tự | Host trước, rồi `TenantId` tăng dần; tuần tự, không song song |
| Một tenant | Scope DI mới → `ICurrentTenant.Change(id)` **trước** khi mở UoW (khuôn `ReportRebuildWorker.cs:100`) → UoW transactional → `ChayLuotAsync` → ghi `RepRunLog` → commit |
| Lỗi | Bắt theo từng tenant: khoá bận ⇒ `Warning`; lỗi khác ⇒ `Error` + một dòng `RepRunLog` `Failed` trong ngữ cảnh **của tenant đó**; tenant kế tiếp vẫn chạy. Lỗi khi liệt kê ⇒ `Error`, bỏ nhịp |
| Khoá Redis | `ReportingLockKeys.TongHopTheoTenant(Guid? tenantId)`: host giữ nguyên chuỗi `report:tong-hop` (hằng `TongHop`), tenant là `report:tong-hop:{tenantId}`. Một khoá chung cho mọi tenant (như trước 2g) thì `POST /aggregate` của tenant A nhận `409` chỉ vì job đang chạy cho tenant B. Hai phiên bản Host chạy lẫn lúc triển khai vẫn an toàn nhờ khoá DB §4 |
| Setting theo tenant | `Reporting.LookbackNgay`, `Reporting.StaleSeconds`: bốn provider như `ShippingHubSettingDefinitionProvider.cs:15-21`, đọc sau `Change` |
| Setting toàn hệ thống | `Reporting.NhipJobPhut`: một timer cho mọi tenant ⇒ khai **không** có `TenantSettingValueProvider`; đọc ở ngữ cảnh host cuối mỗi nhịp rồi gán `Timer.Period` (khuôn `CodReconcileWorker`). Hợp lệ là số nguyên 1–1440 (phút); trống, sai hoặc ngoài khoảng ⇒ 5. Có trần vì số quá lớn làm tràn `Timer.Period` (mili giây, `int`). Không đọc được Setting ⇒ `Warning`, giữ nhịp đang dùng. `ReportingOptions.NhipJobPhut` đã bỏ |
| Tenant chạy lần đầu | Không có mốc ⇒ 30 ngày gần nhất (`KhoangTongHop.SoNgayLanDau`); cũ hơn thì backfill/rebuild |
| Mốc trống, gọi tay một khoảng rất cũ | `D-709`, đã làm ở `4218e79e` (`AggDailySales.cs:187-190`): khi mốc trống, khoảng chỉ được coi là liền nếu có thêm `denNgay ≥ hôm nay − 30` (hằng `KhoangTongHop.SoNgayLanDau`). Không đủ thì giữ cả ba trường, vẫn ghi ô và trả `200`, lượt tự động chạy 30 ngày gần nhất như hàng trên. Thiếu luật này thì mốc nhảy về ngày cũ và mọi lượt tự động sau ném `Reports:0003`; đáng chặn vì mỗi tenant mới bắt đầu với mốc trống. Câu log "giữ nguyên mốc" (`TongHopBaoCaoService.cs:358-365`) nói cả hai lý do. Nguồn đã có mốc: luật của `D-711` (§5.3). Backfill, và cách gỡ khi mốc đã quá xa: runbook §7.4 |
| Không đổi | `POST /aggregate` chỉ chạy tenant hiện tại; `ReportRebuildWorker` đã đổi tenant đúng |
| Test | Hai tenant + host: mỗi bên chỉ có fact của mình (TC-12); tenant đầu ném ⇒ tenant sau vẫn `Succeeded`, dòng `Failed` mang đúng `TenantId`; `LookbackNgay` khác nhau theo tenant; khoá của tenant A bận không chặn tenant B |
| Lùi | `LietKeTenantAsync` chỉ trả host; 0 dữ liệu, 0 migration |

Bốn câu `DISTINCT` quét index mỗi 5 phút; đo cùng TC-66, vượt 1 s thì giữ danh sách trong bộ nhớ và làm mới mỗi giờ.

---

## 6. Hợp đồng

### 6.1 Danh sách

| Hợp đồng | Chủ → bên gọi | Loại | Phá vỡ? |
|---|---|---|---|
| `IDeliveredShipmentReader` + 3 DTO | ShippingHub → Reporting | mới | không |
| `ICostPriceLookup` | Pricing → Reporting | dùng nguyên | không |
| `ICongKyChot` | nội bộ Reporting (`REP-002`, `REP-003`) | mới | không |
| `IReportAppService.GetGrossMarginAsync`, `GetDataQualityAsync` | Reporting → Web Admin qua `ReportsController` | thêm method | không |
| `BaoCaoDoanhThuDto.AsOfUtc` (`DateTime?`), `.IsStale` (`bool?`) | Reporting → Web Admin | thêm hai trường nullable (`D-686`) | không |
| `KetQuaDoiChieuDto.SoDongDaDong` (`int`) | Reporting → người vận hành, qua `POST /api/v1/reports/reconciliation` | thêm một trường (`D-696` (5), §4.4) | không |

### 6.2 Hàm thuần lãi gộp

`eCommerce.Reporting.Domain/BaoCao/TinhLaiGop.cs`, không DI, không DB, không số hạng thuế:

```csharp
public readonly record struct NhomGiaVon(decimal SoLuong, decimal? DonGiaVon, int SoDong);   // SoDong = số dòng fact giống hệt

public static class TinhLaiGop
{
    public static Money GiaVonDong(decimal soLuong, decimal donGiaVon, IRoundingPolicy lamTron);      // làm tròn MỘT lần
    public static Money? GiaVon(IEnumerable<NhomGiaVon> nhom, IRoundingPolicy lamTron);                // null khi có dòng thiếu
    public static Money? LaiGop(Money doanhThu, Money? giaVon, Money? phiSan, Money? phiShip);         // chỉ phép trừ
    public static decimal? DonGiaVonKy(IReadOnlyList<DongGiaVonKy> dong, out bool tongSoLuongBangKhong); // D-569; KHÔNG làm ở WP-32 (D-699)
}
```

Chính sách làm tròn: `RoundHalfAwayFromZeroPolicy` (`shared/eCommerce.Kernel/Money/RoundingPolicy.cs:25`), tham số hoá để test. Không đọc setting làm tròn của Pricing vì nằm ở `Pricing.Domain`.

### 6.3 Lỗi DI của adapter giá vốn — **đúng là lỗi**

ABP chỉ tự gắn interface khi tên lớp **kết thúc** bằng tên interface bỏ chữ `I`. `CostPriceLookupAdapter` không kết thúc bằng `CostPriceLookup` (`modules/Pricing/eCommerce.Pricing.Application/CostPriceLookupAdapter.cs:15`),
`CostFeedLookupAdapter` cũng vậy (`modules/Inventory/eCommerce.Inventory.Application/CostFeedLookupAdapter.cs:26`). Không lớp nào có `[ExposeServices]`, không có đăng ký tay (`Grep` toàn repo).
Cùng bẫy đã đo được `HTTP 500` ở `XuLyKetQuaCongService.cs:38-54`. Phiên này **không** dựng Host để đo lại, kết luận từ code + tiền lệ đó.

Hệ quả nếu không sửa: `TongHopBaoCaoService` không dựng được ⇒ mọi job và **mọi** endpoint báo cáo `500`, kể cả doanh thu đang chạy.

Sửa: thêm `[ExposeServices(typeof(ICostPriceLookup))]` và `[ExposeServices(typeof(ICostFeedLookup))]`, không đổi tên lớp.
Test: resolve `ICostPriceLookup`, `ICostFeedLookup`, `ICongKyChot`, `TongHopBaoCaoService` (lát 2b) và `IDeliveredShipmentReader` (lát 2a, nơi tạo ra nó) từ container Host thật (fixture `LoyaltyHostFixture` đang dùng ở `test/eCommerce.IntegrationTests/ShippingHubD532HostTests.cs:36`).
Đã chốt (`D-688`): commit riêng ở đầu lát 2b, chạy test resolve **trước** khi thêm attribute để thấy nó đỏ (TC-85). `Pricing:GiaVonDongCo` vẫn tắt. Câu "ABP tự đăng ký" ở `docs/features/pricing/PRC-001-arch.md:239-242` đã sửa (N314).

### 6.4 API đọc

| Endpoint | Method app service | Quyền |
|---|---|---|
| `GET /api/v1/reports/gross-margin` | `GetGrossMarginAsync(GrossMarginInput)` → `GrossMarginReportDto` | `Reports` + `Reports.GrossMargin` |
| `GET /api/v1/reports/data-quality` | `GetDataQualityAsync(DataQualityInput)` → `DataQualityReportDto { CostMissingCount, TaxSnapshotMissingCount, SettlementPendingCount, ShippingFeeMissingCount, ChannelFeeMissingCount }`, cả năm là `int` | `Reports` |

```csharp
public class GrossMarginInput
{
    public DateOnly? TuNgay { get; set; }  public DateOnly? DenNgay { get; set; }   // luật khoảng = GetDoanhThuAsync (0002/0003)
    public NguonBaoCao? Nguon { get; set; }  public bool TheoThang { get; set; }
    public string? Sku { get; set; }                                                // chỉ thu hẹp HangSku + TongSoSku (D-714)
    public bool BatBuocCoGiaVon { get; set; }                                       // mặc định false; true + phạm vi thiếu giá vốn ⇒ Reports:0018
    public int SkipCount { get; set; }  public int MaxResultCount { get; set; } = 100;   // 1..500, chỉ cho HangSku
}
```

Đã làm ở `7d64970c`, OpenAPI `957f3d94`: `ReportAppService.cs:268-352`, hàm thuần `TongHopLaiGop.cs`.

- DTO theo SRS §6.1. `HangSku` xếp `LineAmountTotal` giảm dần rồi `Sku`; tổng kỳ, điểm, cờ và `CauNoi` tính trên **toàn bộ** SKU, không phải trang đang xem (TC-87). `SkipCount` < 0 hoặc `MaxResultCount` ngoài 1..500 ⇒ `400`.
- **Phạm vi khi lọc `Sku` (`D-714` (1)):** tổng kỳ, điểm và mọi cờ, gồm cả `CostAmount` và `CostMissing`, vẫn tính trên mọi SKU của phạm vi ngày × nguồn. Chỉ `HangSku` và `TongSoSku` (số SKU khớp bộ lọc) thu hẹp; số của riêng SKU nằm ở hàng của nó. `GrossProfitAmount`, `GrossMarginPercent`, `CauNoi` trống, `OrderLevelFeesNotAllocated = true`. Vì vậy phải lọc **sau** `TongHopLaiGop.TinhPhamVi`: lọc trước thì doanh thu của mọi SKU đứng cạnh giá vốn của một SKU, người đọc trừ ra lãi sai (TC-100 ①).
- **`TuNgay`, `DenNgay`, `DaTongHop` (`D-714` (6)):** khoảng đã đọc, và `false` ⇔ phạm vi không có ô nào, gồm cả khoảng đã chạy mà không có chứng từ. `NgayTongHopMoiNhat`, `AsOfUtc`, `IsStale`, `DinhNghiaTien` không lặp ở đây; FE lấy từ `/revenue` mà cùng trang đã gọi.
- **Cầu nối phải khớp 0 đồng (`D-714` (4)(5)),** không dung sai, không làm tròn lại ở tầng đọc. `GrossProfitAmount` trong `CauNoi` là số của kỳ, không tính lại từ các số hạng, để chỗ lệch lộ ra. Lệch thì sửa ở đầu vào (`AnhXaNguonBanHang.TuHoaDonBanLe`), không sửa cầu nối (TC-100 ②).
- `BatBuocCoGiaVon = true` chỉ ném `0018` khi `CostMissing` **của phạm vi**: lọc SKU A mà SKU B thiếu giá vốn vẫn `0018` (`D-714` (2)); phạm vi chỉ có `FeesNotAggregated` hoặc `ReadModelBeforeGrossMargin` vẫn trả `200` (`D-689`, TC-86).
- **Đơn chưa có số phí (`D-692` (3)):** tổng kỳ và từng điểm ngày/tháng của `GrossMarginReportDto` có thêm ba trường, hàng SKU thì không:

  | Trường | Kiểu | Giá trị |
  |---|---|---|
  | `ShippingFeeMissingCount`, `ChannelFeeMissingCount` | `int?` | Σ hai cột đếm của các ô trong phạm vi; có ô phí `NULL` ⇒ cả hai `null` |
  | `OrderDocumentCount` | `int` | Σ `DocumentCount` của các ô `DonHang` trong phạm vi, gồm cả ô phí `NULL`; là mẫu số *m* của nhãn "n/m đơn" |

  Phép cộng có lan truyền `null` nằm trong hàm thuần `TongHopLaiGop`, không viết trong app service (TC-91 ⑥). `data-quality` khác ở một điểm: chỉ cộng ô phí khác `NULL` nên luôn có số.
- `GetDoanhThuAsync` (lát 2g): `AsOfUtc` = `LastRunAtUtc` nhỏ nhất của hai mốc `BanLe`/`DonHang`; `IsStale` = tuổi **>** `Reporting.StaleSeconds` (900). Một trong hai nguồn chưa có lượt nào ⇒ `asOfUtc`, `isStale` cả hai `null`; không lấy giờ của nguồn kia, vì sẽ báo số tươi hơn thật. Server tính, FE không chép số 900.
- Đọc fact bằng `GROUP BY BusinessDate, Nguon, Sku, Quantity, CostUnitAmount, CostMissing` + `COUNT(*)`, `SUM(LineAmount)`. Các dòng cùng `(Quantity, CostUnitAmount)` làm tròn ra cùng số, nên `COUNT × GiaVonDong(...)` bằng Σ từng dòng mà không kéo cả triệu dòng về app.
- Năm cờ tính theo `D-570`/`D-571` từ ô `RptAggDailySales` + kỳ `DaChot`. Đường đọc không giành khoá §4.
- **Đọc trên một ảnh dữ liệu:** `gross-margin` và `data-quality` chạy mọi câu đọc của mình (ô, dòng fact, kỳ chốt) trong **một** UoW chỉ đọc, `requiresNew`, mức cô lập `RepeatableRead` (`DocChungAnhAsync`, `ReportAppService.cs:373-380`, từ `b5abffda`). Ở `READ COMMITTED` mỗi câu một ảnh, lượt tổng hợp commit xen giữa sẽ cho doanh thu và giá vốn của hai lượt khác nhau. Không giành khoá §4 trong UoW này (§4.2).
- `TaxSnapshotMissingCount` = số fact `DonHang` có `VatPercent` trống.
- Không đọc `Order` ở cả hai method (BR-001). `TC02` canh việc này (`RepBatBienTests.cs:57`, `:113`).
- Mã lỗi: `ThieuGiaVon = eCommerce:Reports:0018` (`ReportingErrorCodes.cs:69`), map `409` (`eCommerceHttpApiHostModule.cs:459`). `0019`/`0020` không cấp ở WP này vì chưa có đường ném; `0021` do lát 2d2 thêm (`D-705`, §5.4).
- Hai test ghim danh sách route: `RepBatBienTests.cs:227` (11 `GET`) và `Wp08BaoCaoTests.cs` (17 route). Thêm route thì sửa cả hai.

---

## 7. Schema & migration

Một chủ migration cho cả WP: `be`. Migration mới nhất hiện tại: `20261223233950_Added_Sales_ReturnRefunds`. EF sinh, expand-only, `pg_dump` DB dev trước khi áp, áp bằng `DbMigrator` (cấm `dotnet ef database update`).

### 7.1 Migration 1 — `ShippingHub` (lát 2a, sau khi `SHP-002` ký lại)

Tên gợi ý `Added_ShippingHub_ProviderDeliveredAt`. Bảng `ShpShipments`, chủ `ShippingHub`.

| Thành phần | Định nghĩa |
|---|---|
| Cột | `ProviderDeliveredAtUtc timestamptz NULL` |
| CHECK `CK_ShpShipments_ProviderDeliveredAt` | `"ProviderDeliveredAtUtc" IS NULL OR ("Status" = 7 AND "ProviderDeliveredAtUtc" <= "ConfirmedAtUtc")`; số 7 dựng từ enum. `ConfirmedAtUtc` khác `NULL` do `CK_ShpShipments_BR004`. |
| INDEX `IX_ShpShipments_TenantId_ConfirmedAt_Delivered` | `(TenantId, ConfirmedAtUtc, Id) WHERE "Status" = 7` |
| INDEX `IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered` | `(TenantId, ProviderDeliveredAtUtc) WHERE "Status" = 7 AND "ProviderDeliveredAtUtc" IS NOT NULL` |

Index COD sẵn có dẫn đầu bằng `ProviderCode` (`ShippingHubDbContextModelCreatingExtensions.cs:193-195`) nên không phục vụ được câu đọc không lọc hãng. Không backfill.
**Lùi:** đổi biểu thức trong reader về `ConfirmedAtUtc`, để cột trống. Chưa merge thì `migrations remove`.

### 7.2 Migration 2 — `Reporting` (lát 2c)

Tên gợi ý `Wp32_BaoCao_LaiGop`.

| Bảng | Thay đổi |
|---|---|
| `RptFactSalesLines` | `CostUnitAmount numeric(18,4) NULL`; `CostMissing boolean NOT NULL DEFAULT true`; rồi CHECK `CK_RptFactSalesLines_GiaVon_CoCo`: `"CostMissing" = ("CostUnitAmount" IS NULL)`; CHECK `CK_RptFactSalesLines_GiaVon_KhongAm`: `"CostUnitAmount" IS NULL OR "CostUnitAmount" >= 0` |
| `RptAggDailySales` | `ChannelFeeAmount numeric(18,2) NULL`, `ShippingFeeActualAmount numeric(18,2) NULL`, `SettlementPendingCount integer NULL`, `ShippingFeeMissingCount integer NULL`, `ChannelFeeMissingCount integer NULL` (hai cột cuối: `D-692`); CHECK `CK_RptAggDailySales_Phi_CungCo`: `num_nulls(<năm cột>) IN (0, 5)`, tức cùng `NULL` hoặc cùng có (TC-92) |

- EF sinh `defaultValue: false` cho `CostMissing`; `be` sửa thành `true` **trong migration** và giữ thứ tự `AddColumn` trước `AddCheckConstraint` (SRS §5.2.2, TC-78). Không đặt `HasDefaultValue(true)` trơn ở model.
- CHECK mới ghi lý do vào `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`, không thì `RangBuocDbChuaAnhXaTests` đỏ.
- Tổng cột mới: 2 trên `RptFactSalesLines`, 5 trên `RptAggDailySales`, tất cả trong **một** migration ở lát 2c. `NULL` ở năm cột phí chỉ có một nghĩa: ô được tổng hợp trước khi có cột phí.
- 0 index mới: tra fact theo `(TenantId, Nguon, SourceLineId)` và `(TenantId, BusinessDate, Nguon)` đã có.
- **Lùi:** triển khai lại code cũ; cờ đã từng bật thì theo §10 "Đường lùi chung" trước. Code cũ không ghi hai cột mới của fact ⇒ DB điền `CostMissing = true`, cả năm cột phí `NULL` (thoả CHECK): đúng nghĩa "tổng hợp trước khi có lãi gộp". Vì vậy **giữ `DEFAULT true` ở DB**.

### 7.3 `RptGrossMarginSnapshot` — hoãn khỏi `WP-32` (`D-699`)

`WP-32` **không** có migration 3; `W33-1`, `W34-1` kiểm lại nhu cầu. Phần dưới chỉ để WP dựng bảng dùng lại. SRS không nêu ai ghi, ghi lúc nào, `PeriodFrom/PeriodTo` là kỳ nào, và không endpoint nào đọc bảng. Thiết kế đủ để bảng có nghĩa:

| Điểm | Chốt nếu giữ |
|---|---|
| Kỳ | Đúng khoảng của `RepPeriodCloses` |
| Ghi | `ClosePeriodAsync`, sau băm, cùng UoW; xoá–chèn theo kỳ |
| Xoá | `ReopenPeriodAsync` xoá dòng của kỳ. Không xoá thì chốt lại một khoảng giao nhau sẽ đụng `EXCLUDE`. |
| Kỳ có ô phí `NULL` | Không ghi dòng nào, tránh lưu `CostMissing` giả cho dữ liệu trước `WP-32` |
| UNIQUE `NULLS NOT DISTINCT` | như SRS §5.2.4, viết tay |
| `EXCLUDE` | SRS thiếu hai vế: `TenantId` trống không bao giờ bằng nhau, và `CostingMethod` khác nhau vẫn chặn. Đúng: `(COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid)) WITH =, "Sku" WITH =, "CostingMethod" WITH =, daterange("PeriodFrom", "PeriodTo", '[]') WITH &&` (khuôn `20261126181842_Wp26_VanHanh_BaoCao.cs:170-179`) |
| Kèm | `DbSet` thứ 9, sửa danh sách 8 entity ở `RepBatBienTests.cs:287-293`, cho phép lệnh xoá ngoài `TongHopBaoCaoService.cs` ở `TC16` |

**Lùi:** migration mới xoá bảng; read-model dựng lại được từ fact.

### 7.4 Thứ tự triển khai

1. Migration 1 → migration 2 (`SHP-002` đã ký 26/12/2026).
2. Production: ghi rõ `Reporting:DonHangTheoMocGiao = false` **trước** khi triển khai Host. Thiếu cấu hình thì cờ bật và cổng `0021` không chặn (`D-700`, `D-705` (5)).
3. `DbMigrator` bản mới chạy trước Host: áp schema và cấp `Reports.GrossMargin` cho role `admin`. Chạy lúc ít giao dịch và đo số dòng `ShpShipments`, `RptFactSalesLines`, `RptAggDailySales` trước: hai migration tạo index thường và thêm CHECK có kiểm ngay, nên khoá các bảng này suốt lúc quét; webhook giao vận và job báo cáo phải chờ.
4. Triển khai Host. Cờ bật ⇒ lượt job đầu ghi lại các ô `DonHang` bị chạm; cờ tắt ⇒ đơn hàng vẫn theo ngày tạo.
5. Bật cờ khi đủ điều kiện (§10 K1), rồi rebuild và chốt kỳ theo runbook dưới đây.

**Runbook (`W32-5`)**

| Việc | Luật |
|---|---|
| Cờ đang tắt | Không chốt được kỳ nào: `ClosePeriodAsync` ném `0021` (`D-705`) |
| Sau khi cờ bật, trước khi chốt kỳ kế tiếp | Môi trường không cấu hình cờ: tính từ lúc triển khai. Chạy **một** lượt rebuild `DoanhThu` cho khoảng mở có fact `DonHang` cũ. Quên thì chốt kỳ bị `0014`: đối chiếu trong chốt kỳ thấy lệch và đếm được nó (`D-695`; chỉ đúng khi lát `2b2` đã triển khai) |
| Đã lỡ đối chiếu trước khi rebuild | Không sao: rebuild rồi chốt kỳ, hoặc rebuild rồi đối chiếu lại; dòng lệch đã khớp tự đóng (`D-696`). Chỉ rebuild thì dòng vẫn mở |
| Gọi `POST /api/v1/reports/reconciliation` | **Luôn** gửi `"projection": 0` (`BanHang`). Bỏ trống thì so cả tồn kho hôm nay; dòng lệch tồn kho để qua ngày không so lại được nên chặn chốt kỳ mãi. Nợ có sẵn, `D-578` (5), chặn release, không thuộc `WP-32` |
| Mở lại một kỳ đã chốt từ `WP-08` | Cờ bật ⇒ rebuild kỳ đó sẽ đưa đơn không có vận đơn ra khỏi doanh thu (`D-694` (2)). Báo kế toán trước khi mở |
| Tắt cờ sau khi đã chốt kỳ lúc cờ bật (`D-707`) | (1) Đặt cờ `false`, khởi động lại Host. (2) Rebuild `DoanhThu` khoảng mở. (3) Đối chiếu (`"projection": 0`) từng kỳ đã chốt trong thời gian cờ bật. Dòng lệch là đơn tạo trong kỳ mà chưa có fact: không vào doanh thu ngày nào tới khi mở lại kỳ rồi rebuild (kỳ đó không chốt lại được tới khi bật cờ, `0021`), hoặc bật lại cờ. Không bắt buộc mở kỳ |
| Backfill nguồn chưa có mốc (`D-709`, từ lát 2g) | Ngày cũ hơn 30 ngày không tự chạy. Gọi tay các khoảng nối nhau, **khoảng sau bắt đầu ở ngày cuối của khoảng trước** (`D-711`), mỗi lượt ≤ 366 ngày, tới ít nhất `hôm nay − 30`; dừng sớm hơn thì mốc vẫn trống và lượt tự động chỉ chạy 30 ngày gần nhất |
| Mốc cũ từ 366 ngày trở lên (`D-711`) | Dấu hiệu: job ghi `Failed` với `0003` mỗi nhịp. **Xem mốc:** gọi `POST /aggregate` với `tuNgay` = `denNgay` = hôm nay, đọc `mocBanLe`, `mocDonHang` trong phản hồi và lấy mốc **nhỏ hơn**. Lời gọi này là khoảng hở nên không đẩy mốc nào còn trước hôm nay. Không dùng thân `{}` (cũng ném `0003`), không dùng `ngayTongHopMoiNhat` (lấy nguồn mới nhất). **Gỡ:** gọi tay `POST /aggregate` có đủ `tuNgay` và `denNgay`, khoảng đầu bắt đầu từ **ngày của mốc nhỏ hơn đó** (không phải `mốc + 1`), khoảng sau gối ngày cuối của khoảng trước, mỗi lượt ≤ 366 ngày; khi mốc còn cách hôm nay dưới 366 ngày thì lượt tự động chạy tiếp được. Bắt đầu từ `mốc + 1` hoặc chỉ gửi `denNgay` ⇒ ô vẫn ghi nhưng mốc đứng yên. Khoảng gọi tay chạm kỳ đã chốt, kể cả chỉ ở ngày của mốc ⇒ `0011`: mở lại kỳ đó, **rebuild `DoanhThu` từ ngày đầu của kỳ tới hôm nay** (`D-711` (5); mỗi lượt rebuild cũng ≤ 366 ngày), rồi mới gọi tay như trên, và chốt lại sau khi job chạy thành công một lượt. Cờ tắt thì chưa chốt lại được (`0021`). Mốc gần hơn thì không cần gọi tay |
| Chưa có mốc mà đã chốt kỳ trong 30 ngày gần nhất (`D-710`) | Dấu hiệu: job ghi `Failed` với `0011` lặp lại mỗi nhịp. Gỡ: mở lại kỳ, **rebuild `DoanhThu` từ ngày đầu của kỳ đó tới hôm nay** (`D-711` (5)), chờ một lượt job thành công, chốt lại. Cờ tắt thì mở kỳ rồi không chốt lại được cho tới khi bật cờ (`0021`). Gọi tay `POST /aggregate` không gỡ được: mốc dừng ngay trước kỳ chốt thì lượt sau lại vướng. Phòng: hàng `D-713`. Hiện chỉ host chạy qua HTTP và host có mốc ngay lượt đầu, nên ca này chủ yếu gặp khi bật đa tenant; WP bật đa tenant phải xét lại trước khi bật |
| Lượt rebuild không về `status` = `2` (mọi hàng có rebuild) | Tra bảng "Rebuild không về `2`" ngay dưới runbook. Chưa về `2` thì chưa đối chiếu, chưa chốt kỳ |
| Duyệt xong giá vốn cho một kỳ, trước khi chốt kỳ đó (`D-717`) | (1) `POST /api/v1/reports/rebuild` (quyền `eCommerce.Reports.Rebuild`) với đủ thân `{ "fromDate": "<ngày đầu kỳ>", "toDate": "<ngày cuối kỳ>", "projection": 0, "reason": "<≥ 10 ký tự>" }`; `0` là doanh thu, mỗi lượt ≤ 366 ngày. Tên trường ở đây là `fromDate`/`toDate`, **không** phải `tuNgay`/`denNgay` như bước (2): gửi nhầm tên thì hai ngày thành `0001-01-01`, lời gọi vẫn được nhận nhưng không tính lại kỳ cần làm (suy từ code, chưa gọi thật). Phản hồi của `POST` phải có `alreadyRequested = false`. Nhận `true` nghĩa là không có lượt mới: đã có lượt cùng khoảng và cùng `reason`, hoặc một lượt rebuild doanh thu khác đang chờ hay đang chạy (`ReportAdminAppService.cs:103-124`); chờ lượt đó xong rồi gọi lại với `reason` **khác**. Theo dõi bằng `GET /api/v1/reports/rebuild/{id}` tới khi `status` = `2` (`Succeeded`), trạng thái khác thì theo hàng ngay trên; `alreadyRequested` ở lời gọi này luôn là `false`, không dùng để kiểm. Rebuild chỉ điền dòng đang thiếu, dòng đã chụp giữ giá cũ. (2) `GET /api/v1/reports/data-quality` có đủ `tuNgay`, `denNgay` của kỳ, đọc `costMissingCount`. Lớn hơn 0 thì kế toán chọn: duyệt nốt rồi làm lại (1) với `reason` khác lần trước (trùng thì không chạy gì), hoặc chốt khi còn thiếu và ghi số dòng thiếu vào lý do chốt kỳ. (3) Làm hàng `D-713` ngay dưới, rồi chốt. Code không chặn chốt kỳ khi thiếu giá vốn: doanh thu vẫn đúng, lãi gộp để trống kèm cờ. **Đã lỡ chốt:** mặc định để kỳ đó trống lãi gộp; mở lại là việc kế toán quyết, không phải đường thường. Cách gỡ: mở lại kỳ (quyền `PeriodReopen`, lý do ≥ 20 ký tự), rebuild từ ngày đầu của kỳ tới hôm nay (`D-711` (5)), làm lại từ (1) với `reason` mới, chốt lại. Phải biết trước: doanh thu của kỳ có thể đổi theo nguồn hiện tại (`D-571`), mã băm cũ bị thay khi chốt lại, và cờ mốc giao tắt thì không chốt lại được (`0021`) |
| Ngay trước khi chốt bất kỳ kỳ nào (`D-713`) | Gọi `POST /api/v1/reports/aggregate` với thân `{}` (lượt tự động). Chỉ chốt khi trả `200` **và** `mocBanLe`, `mocDonHang` trong phản hồi đều ≥ ngày cuối kỳ. `409` `Lock:0001` ⇒ chờ rồi gọi lại; lỗi khác ⇒ sửa lỗi đó trước, chưa chốt. **Không** xem mốc qua `ngayTongHopMoiNhat`: trường đó lấy nguồn mới nhất nên che nguồn đang chậm (`ReportAppService.cs:626-641`). Vì sao: chốt khi mốc còn trước ngày cuối kỳ thì trong các ngày bắt buộc của lượt sau có ngày đã chốt ⇒ job ném `0011` mỗi nhịp. Không cần ai rebuild cũng gặp: các ngày sau mốc không có chứng từ thì đối chiếu 0 = 0 và vẫn chốt được. Code không chặn ca này; đã lỡ chốt thì gỡ như hàng `D-710` |
| Chốt kỳ có ngày cuối ở tương lai hoặc là hôm nay (`D-712`) | **Bị chặn:** `ClosePeriodAsync` trả `Reports:0002` (`400`), 0 dòng kỳ. Ngày cuối hợp lệ muộn nhất là hôm qua, giờ VN. Cách chặn: §4.4, từ `1274be22`; production phải chạy bản này trước khi bật cờ |
| Gỡ kỳ đã lỡ chốt như vậy **trước** khi có bản sửa `D-712` | Hậu quả: ngày `mốc + 1` rơi vào kỳ đã chốt ⇒ job ném `0011` mỗi nhịp, chậm nhất từ ngày kế tiếp, và cả hai nguồn ngừng cập nhật; hết kỳ cũng không tự khỏi. Nếu chỉ chốt nhầm tới hôm nay, sau khi job đã chạy: không lỗi, nhưng ô hôm nay bị bỏ qua nên số đứng; trừ khi chưa có dòng tồn kho nào, lúc đó mỗi nhịp chụp lại ảnh tồn và vẫn ném `0011` (`TongHopBaoCaoService.cs:168-186`, `:702`). Gỡ: mở lại kỳ (không bị chặn), rebuild `DoanhThu` từ ngày đầu của kỳ tới hôm nay, chờ một lượt job thành công, chốt lại sau khi kỳ kết thúc. **Không** bỏ bước rebuild: mốc có thể đã qua ngày chốt nhầm, khi đó lượt tự động không đọc lại ngày ấy và doanh thu thiếu mà không báo lỗi (`D-711` (5)). Cờ tắt thì chưa chốt lại được (`0021`). Suy từ code, chưa đo |
| Trước khi lát `2b2` lên production | Tổng hợp lại vài ngày cuối kỳ rồi mới chốt, vì code hôm nay không chặn lệch vừa thấy |

**Rebuild không về `2`** (suy từ code, chưa gọi thật qua HTTP)

Đọc `status`, `lastErrorCode`, `checkpointDate` bằng `GET /api/v1/reports/rebuild/{id}` (quyền `eCommerce.Reports`). Hai lời gọi `POST` dưới đây cần thêm quyền `eCommerce.Reports.Rebuild`.

| `status` | Nghĩa là | Làm gì |
|---|---|---|
| `3` (`PartiallySucceeded`) | Các ngày tới hết `checkpointDate` đã ghi lại; ngày kế tiếp lỗi nên lượt dừng, các ngày sau chưa chạy | Sửa lỗi trước (xem dưới bảng), rồi `POST /api/v1/reports/rebuild/{id}/resume`, không có thân. Lượt về `0`, worker chạy tiếp từ `checkpointDate + 1`; theo dõi cùng `id`. Còn lỗi thì lại về `3`. Các ngày đã xong **không** được tính lại: nếu giá vốn hoặc đơn của những ngày đó đã đổi từ lúc chạy thì gọi `POST /rebuild` cả khoảng với `reason` khác, thay cho `resume` |
| `4` (`Failed`) | Ngày đầu tiên đã lỗi, chưa ghi ngày nào, `checkpointDate` trống | Sửa lỗi, rồi gọi lại `POST /rebuild` cùng khoảng với `reason` **khác**. Trùng `reason` thì chỉ nhận lại lượt cũ (`alreadyRequested = true`, `status` vẫn `4`). `resume` không dùng được: `409` `Reports:0017` vì không có ngày nào để chạy tiếp |
| `0` (`Queued`) hoặc `1` (`Running`) mãi không đổi | `0`: worker chưa nhận; nó quét mỗi 60 giây và để nguyên `0` khi khoá rebuild bận. `1` mà `checkpointDate` đứng yên qua nhiều lần đọc: có thể Host đã dừng giữa lượt | `0`: kiểm Host có chạy không và log `JOB ReportRebuildWorker`. `1`: **không API nào gỡ được** (nợ `D-719`, sửa ở `WP-33`, chặn release). Worker chỉ nhận lượt `0` nên khởi động lại Host không giúp; `resume` trả `409` `Reports:0015`; `POST /rebuild` với bất kỳ `reason` nào cũng chỉ trả lại đúng lượt kẹt, nên mọi rebuild cùng `projection` bị chặn. Chuyển `ops` rồi `be` theo [`REP-001-deploy`](../../ops/REP-001-deploy.md) §6; không tự sửa DB |
| `5` (`Skipped`) | Giá trị dự trữ, không chỗ nào trong code ghi | Không gặp; nếu thấy thì báo `be` |

- **Tìm lỗi:** `lastErrorCode` là mã nghiệp vụ hoặc tên lớp lỗi. Chi tiết và ngày bị lỗi nằm trong log Host, dòng `JOB ReportRebuildWorker: lượt {id} lỗi ở cửa sổ {ngày}`. Mã `0011` nghĩa là ngày đó thuộc kỳ đã chốt (kỳ được chốt sau khi xếp lượt): phải mở lại kỳ trước, `resume` ngay thì lại dừng ở đúng ngày đó.
- **`resume` khi đang có lượt khác** cùng `projection` ở `0` hoặc `1`: DB từ chối (`UX_RepRunLogs_TenantId_Job_Projection_DangChay`), dự kiến `403` `eCommerce:Db:0001`. Chờ lượt kia xong rồi gọi lại.
- **Chỉ tin `status`:** lượt đã `resume` thành công vẫn giữ `lastErrorCode` cũ.
- Nguồn: `ReportRebuildWorker.cs:50-56`, `:105-190`; `RepRunLog.cs:213-259`; `ReportAdminAppService.cs:103-124`, `:147-154`. Luật chuyển trạng thái đã có ca unit (`RepVanHanhTests.cs:377-404`); lời gọi HTTP `resume` chưa có ca nào chạy.

Backfill SQL: không có. Contract: không có.

---

## 8. Phân quyền (`D-568`)

| Việc | Chỗ |
|---|---|
| Hằng `Reports.GrossMargin = Default + ".GrossMargin"` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:368` |
| `reports.AddChild(...)` | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:223` |
| `[Authorize(...GrossMargin)]` ở method | `ReportAppService.GetGrossMarginAsync` **và** action của `ReportsController` (class đã có `Reports.Default`, ABP cộng cả hai) |
| Cấp mặc định | Chỉ role `admin` tenant, qua `DbMigrator` như bốn quyền `D-270` |
| Không lộ giá vốn | DTO của method chỉ cần `Reports` không có trường `Cost*Amount`/`CostUnitAmount`/`GrossMargin*` (TC-54); `DataQualityReportDto` chỉ mang số đếm |

`IDeliveredShipmentReader` và `ICostPriceLookup` không có quyền riêng: gọi trong tiến trình, không thành endpoint.

---

## 9. Lát thi công

Mỗi lát dừng ở điểm xanh: `dotnet build eCommerce.slnx --no-incremental`, `dotnet test test/eCommerce.Tests`, `pwsh -File tools/kiem-tat-ca.ps1`. Lát có migration chạy thêm **toàn bộ** `test/eCommerce.IntegrationTests`. Mã `TC-` là của SRS v0.18; ca của `SHP-002` ghi rõ tên tài liệu.

Số dòng là ước lượng, chưa kể migration. Lát đã xong ghi số thật (`git show --numstat`, dòng thêm, code + test, không kể `Migrations/` và tệp OpenAPI sinh ra): mọi lát của bảng đã xong nên cột "~Dòng" là số thật. Năm lát đầu vượt ước lượng cũ 1,4–3 lần, 2e vượt 3,3 lần (590 → 1.970), phần lớn do test.

### 9.1 `W32-2` — BE

| Lát | Nội dung | Test bắt buộc | ~Dòng | Trạng thái |
|---|---|---|---|---|
| **2a** ShippingHub | §3 toàn bộ, migration 1, `Warning` ở `ShipmentReconciler`; ba chỗ kèm theo ghi dưới bảng | `SHP-002` TC-58 (gồm (h), (i) và ca Integration của log), TC-59; TC-42 ①②③④⑧ phần domain; tên 2 index đích danh; Host resolve được `IDeliveredShipmentReader` | 218 + 475 | xong `0a2663c7` |
| **2b** DI + cổng kỳ | Commit đầu: `[ExposeServices]` cho hai adapter (`D-688`). Rồi §4.1–§4.3 (ba khoá đầu); hai `ProjectReference` + test R2/R3 | TC-85 (đỏ trước khi thêm attribute), kèm resolve `ICongKyChot`; TC-80, 81, 32; mở kỳ đọc lại dưới khoá; hạn lệnh: chuỗi kết nối `Command Timeout=1`, hạn khoá 2 s, khoá bận ⇒ vẫn `Lock:0001` | 282 + 873 | xong `69dcaaf1`, `a089304a` |
| **2b2** Đối chiếu + chốt kỳ | §4.4 toàn bộ (`D-695`, `D-696`), gồm `GiuDeDoiChieuAsync`; `pnpm gen:api`, `tools/kiem-openapi-drift.ps1` | TC-95 (vế đầu phải đỏ trên code hiện tại), TC-96 (i)–(vi) ((i) phải đỏ trên code hiện tại); hai mã này cũng là TC-27, TC-28 của `rep-001`; hàm thuần `ChonDongDong` đủ ba trạng thái; sửa dữ liệu `TC19` (§4.4). Negative control: bỏ bước lưu ⇒ TC-95 đỏ; bỏ lời gọi đóng ⇒ TC-96 (i) đỏ; coi "không so được" là khớp ⇒ TC-96 (iv) đỏ | 188 + 693 | xong `c7424fb4` |
| **2c** Schema + giá vốn + phí | Migration 2, entity, §5.5, §5.6, `TinhLaiGop` phần giá vốn; nguồn `DonHang` **vẫn** theo `CreationTime` | TC-16 (phần fact), 25, 36, 45, 46 (nửa bảng fact), 47, 48, 49, 63, 72, 75, 77 (phần phí của ô), 78, 84, 90, 91 ①–④ và ca đơn không có dòng của ⑧ (hàm thuần của job), 92 | 282 + 863 | xong `86b86578` |
| **2c2** Đọc lại 3 ngày | Ngay sau 2c, **trên bộ nạp cũ**: §5.3 (tập ngày, Setting `Reporting.LookbackNgay`, `GhiNhanKhoang`), tách nguồn khi xoá, ô giống hệt và `KetQuaLuotTongHop` + `NhatKyAggregate` (§5.4) cho cả hai nguồn | TC-88 (code hiện tại phải đỏ), 89, 82, 44 ①②, 30; TC-35 phần `LookbackNgay`; TC-94 (a) phần mốc, (b), (c) (code hiện tại phải đỏ cả ba). Chạy **qua worker**: chỉ hôm nay trong ba ngày có số đổi ⇒ lượt commit, `RepRunLog` có `WindowsTotal = 1`; chỉ ngày đầu và ngày cuối cửa sổ đổi ⇒ `WindowsTotal = 3`; không ô nào đổi ⇒ 0 dòng log, lượt vẫn commit | 445 + 1080 | xong `6c8d56a8` |
| **2d1** Hàm thuần xếp ngày + bộ nạp | §5.1, vòng lặp S dưới dạng hàm nhận bộ nạp | TC-83 (a)–(d) phần unit; đủ năm dòng của bảng §5.1, gồm fact ở ngày `DaChot` mà không có vận đơn; hội tụ; ca A, ca B của TC-42 ⑪ trên bộ nạp giả; `NapDon`: rỗng ⇒ 0 lời gọi cổng, 1001 đơn ⇒ hai lô, đơn hai vận đơn đã giao ở hai ngày ⇒ một ô | 289 + 539 | xong `9324e55e` |
| **2d2a** Nối khung, số không đổi | Nối vòng lặp S, `NapDon`, `XepDon` của 2d1 vào `ChayLuotAsync`/`ChayKhoangAsync`/`TinhNgayNguonAsync`, tính ô theo từng nguồn; `DocKyDaChotAsync` (§4.1). Chỉ dùng nhánh "cờ tắt" của bảng cờ ở §5.4: đơn vẫn theo `CreationTime`, gồm `GiuOMo` và `Warning` của nó (`D-707`). Từng chỗ nối: bảng cuối §5.4. **Chưa** có cờ, chưa gọi `IDeliveredShipmentReader` | Mọi test as-built xanh, **không** sửa khẳng định. PostgreSQL thật: đơn tạo 28/11 có fact gieo ở 30/11 ⇒ 0 `23505`, còn một bản ở 28/11, cả hai ô tính lại; tiêm lỗi ở bước chèn ô cuối ⇒ cả S lùi; fact ở ngày `DaChot` giữ nguyên; đơn tạo trong ngày `DaChot`, chưa có fact ⇒ lượt tự động không ném `0011`; chạy lại TC-81, 82, 44 ①②, 88, 89. **Qua worker:** S gồm 30/11 và 05/12 ⇒ lượt commit, `WindowsTotal = 6`. **TC-99 ⑫ ⑬ ⑭** (`D-707`) trên fact gieo sẵn. Negative control: bỏ bước lan S ⇒ `23505`; bỏ nhánh `GiuOMo` ⇒ ⑫ ⑬ đỏ; đối chiếu không dùng nhánh ⇒ ⑭ đỏ | 164 + 491 | xong `a95052f1` |
| **2d2b** Bật nguồn mới | Cờ `D-700` và nhánh "cờ bật" (§5.4); hai `Warning`, kể cả `SoDon = 0` (§5.2); cổng `0021` (`D-705`); câu `DinhNghiaTien` theo cờ, một hàm cho ba chỗ (`D-706`, `D-708`); ghim cờ `false` cho các ca của 2d2a và TC-82, 88, 89, giữ nguyên dữ liệu của chúng (K5); sửa dữ liệu các test as-built còn lại theo `CreationTime` (K5) và probe `tools/probe-bao-cao-wp08.ps1` (dưới bảng) | TC-42 đủ 11 ca trên PostgreSQL thật; TC-74; TC-44 ③; TC-83 phần Integration, gồm (b) qua **lượt tự động** và (d); **TC-97, TC-98, TC-99 đủ ①–⑭** (⑫ ⑬ ⑭ chạy lại bằng cờ thật), gồm hàng `0021` ⇒ `Conflict` ở `RepBatBienTests`; TC-82, 88, 89 có **thêm** bản chạy ở chế độ mặc định (không cấu hình ⇒ cờ bật), không thay bản ghim `false`; chốt kỳ sau rebuild ⇒ 0 lệch. Đối chiếu kỳ `DaChot` có fact `WP-08`: đơn **0 vận đơn** ⇒ 0 lệch (**không** dựng vận đơn giả cho ca này, nó sẽ che lỗi); đơn huỷ sau khi chốt ⇒ có lệch, không ném. Negative control: bỏ điều kiện ném `0021` ⇒ TC-99 ⑥ ⑦ đỏ; hàm chọn câu bỏ qua cờ ⇒ TC-99 ① hoặc ② đỏ; chỉ log khi `SoDon > 0` ⇒ TC-98 ② đỏ | 242 + 1263 | xong `a68a277e` |
| **2e** API đọc + quyền | §6.4, §8, `pnpm gen:api`, `tools/kiem-openapi-drift.ps1` | TC-02, 16 (phần DTO), 22 (phần DTO kỳ/điểm), 33, 38, 39, 40, 50–55, 68–71, 73, 76, 77 (phần `GrossProfitAmount`), 79, 86, 87, 91 ⑤⑥, phần `OrderDocumentCount` của ⑧, ⑨; `COUNT × làm tròn` = Σ từng dòng; **TC-100** (`D-714` ⑥) | 646 + 1324 | xong `7d64970c`, `957f3d94` (OpenAPI) |
| ~~2f~~ Bảng kỳ | **Bỏ khỏi `WP-32`** (`D-699`, §7.3) | TC-37, 56–62, 64, 65 và phần snapshot kỳ của TC-16, 22, 46 chuyển sang WP dựng bảng | 0 | bỏ |
| **2g** Nhịp + độ tươi + tenant | Setting `Reporting.NhipJobPhut` (5), `Reporting.StaleSeconds` (900), `AsOfUtc` + `IsStale`, §5.7, gồm chặn mốc nhảy về ngày cũ khi mốc trống (hàng "Mốc trống", §10 K9); `pnpm gen:api`, `tools/kiem-openapi-drift.ps1` | TC-35 phần `NhipJobPhut`, 43, 07, 10, 11, 12, 93 (bốn ca ở hàng "Test" của §5.7; code hiện tại phải đỏ); TC-94 (a) phần `asOfUtc`; mốc trống + gọi tay khoảng kết thúc 400 ngày trước ⇒ mốc vẫn trống, lượt tự động sau đó chạy 30 ngày, không `0003` (code hiện tại phải đỏ; TC-94 (d), `D-709`) | 257 + 589 | xong `4218e79e`, `b27fcc39` (OpenAPI) |
| **`D-711` + `D-712`** Ngày của mốc, chặn chốt kỳ chưa kết thúc | Trước 2e. `KhoangTongHop.XacDinhTuDong` và `RptWatermark.GhiNhanKhoang` trong cùng commit (§5.3); `KhoangChot.KiemDaKetThuc` và lời gọi trong `ClosePeriodAsync` (§4.4). Sửa chú thích `ChayTongHopInput.TuNgay` (`ReportingDtos.cs:218-221`, `D-713` (5)). 0 migration, 0 đổi trường DTO, 0 mã lỗi mới | Danh sách đủ ở `D-711` ⑥, `D-712` ⑥, `D-713` ⑥: TC-88 (job chạy ngày D, bán thêm trong D, lượt sau ở D+3 ⇒ hoá đơn vào ô D), hàm khoảng, TC-94 (`mốc + 1 .. hôm nay` ⇒ không liền; (e) chỉ gửi `denNgay`), TC-89 (kỳ chốt chứa ngày của mốc ⇒ một log bỏ ô, 0 `0011`); TC-29 của `rep-001` (chốt kỳ tới hôm nay trở đi ⇒ `0002`, 0 dòng kỳ) | 50 + 370 | xong `1274be22` |

**Ca cũ đã đổi kỳ vọng ở `1274be22`**, theo luật mới chứ không phải nới test: các ca `D-711` ⑥, `D-712` ⑥ nêu tên, và năm ca docreview vòng 13 #1 tìm thêm. Ba ca đổi đầu khoảng từ `mốc + 1` sang ngày của mốc: `D709_da_co_moc_thi_luat_khong_doi`, `Moc_xet_lien_rieng_tung_nguon__…`, `ChayAsync_doc_moc_SAU_khi_co_khoa_ghi_DonHang__…`. Hai ca `TC19_chot_ky_…` dời dữ liệu và kỳ sang hôm qua, giữ nguyên khẳng định.

**Vì sao tách 2d2.** Tính theo số thật của năm lát trước, cả lát cỡ 1.500 dòng. Chỗ khác trong tệp này, SRS và `decisions.md` ghi "lát 2d2" là chỉ cả hai.

- Dừng sau **2d2a**: số trên báo cáo bằng `2c2`, không cờ, không mã lỗi mới, chưa đụng ShippingHub. Thay đổi rủi ro nhất (thứ tự xoá–chèn nhiều ô) được đo riêng trên bộ test cũ.
- **2d2b** ước lượng 900 dòng, số thật 1.505 (code 242, gồm probe), ngang `2c2` (1.525). Không cắt nhỏ hơn: có cờ mà chưa có `0021` thì chốt được kỳ theo ngày tạo đơn, có nguồn mới mà câu `DinhNghiaTien` còn cũ thì báo cáo nói sai cách tính. Cả hai không phải điểm dừng an toàn (`D-705` ①).

**Ba chỗ kèm theo của lát 2a**, thiếu thì test đỏ hoặc chú thích sai:

| Chỗ | Sửa |
|---|---|
| `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt` | Thêm một dòng cho `CK_ShpShipments_ProviderDeliveredAt` kèm lý do (nhóm `CK_ShpShipments_*` ở `:331-338`) |
| `test/eCommerce.Tests/ShippingHub/ShippingHubModelTests.cs` | 34 → 36 index ở `:108`, `:159`, `:267-268`; 14 → 16 index thường: thêm hai tên đích danh vào `SauIndexThuong` và vào `ShippingHubConsts.IndexNames.Plain` (`ShippingHubConsts.cs:165`); đổi số trong tên hai ca `M8_*` |
| `modules/ShippingHub/eCommerce.ShippingHub.Application.Contracts/Cod/ICodLedgerReader.cs:6` | Chú thích "cửa đọc DUY NHẤT … vào `ShpShipments`/`ShpCodRecords`" ⇒ duy nhất cho **sổ COD**; mốc giao đọc qua `IDeliveredShipmentReader` |

**Probe `tools/probe-bao-cao-wp08.ps1`** (lát 2d2b): câu SQL độc lập lấy đơn theo `CreationTime` (`:362-373`) và ngưỡng 425.000 (`:385`) đòi đơn 225.000 không có vận đơn nằm trong doanh thu, sai ngay sau khi chuyển nguồn. Sửa: gieo cho đơn đó một vận đơn `Delivered` đã đối soát trong ngày, và câu SQL nối `ShpShipments` theo mốc giao; đơn không vận đơn phải **vắng mặt**.

Thứ tự: 2a và 2b độc lập; `2b2` ngay sau 2b (cùng sửa `ClosePeriodAsync`); 2c sau `2b2`; `2c2` ngay sau 2c; 2d1 → 2d2a → 2d2b sau 2a + `2c2`; 2g sau `2c2`; `D-711` + `D-712` sau 2g; 2e cuối cùng.
Ba lát đổi DTO (`2b2`, 2e, 2g) chạy `pnpm gen:api` lần lượt, không song song: cùng ghi `packages/api-client/src/schema.d.ts`.
Không câu chờ người nào còn chặn lát code: `SHP-002`, tệp này, SRS, `rep-001` đã ký 26/12/2026 (`D-610` đã thoả). Còn chặn **ngoài** code: kế toán chưa chọn mốc cho đơn không có vận đơn (`D-698`) và `D-703` còn là đề xuất, cả hai chặn bật cờ ở production; đường ghi phí ship chặn nối hãng đầu tiên (`D-701`).

Mọi ca mới TC-80…TC-100 có lát nhận: 2b (80, 81, 85) · `2b2` (95, 96) · 2c (84, 90, 91 ①–④ và ca đơn không có dòng của ⑧, 92) · `2c2` (82, 88, 89, 94 (a) phần mốc, (b), (c)) · 2d1 (83 unit) · 2d2a (99 ⑫ ⑬ ⑭ trên fact gieo sẵn; 81, 82, 88, 89 chạy lại) · 2d2b (83 Integration, 97, 98, 99 đủ; 82, 88, 89 thêm bản cờ bật) · 2e (86, 87, 91 ⑤⑥, ⑧ còn lại, ⑨, 100) · 2g (93, 94 (a) phần `asOfUtc`, (d)) · `D-711` (88, 89, 94: ca thêm) · `W32-3` (91 ⑦). TC-44: ①② ở `2c2`, ③ ở 2d2b.
Ca ⬜ không thuộc lát BE nào: TC-17 và phần FE của TC-07, 43, 79, 91 ở `W32-3`; TC-04, 13, 19, 23, 26–29, 31, 34, 66, 67 ở `W32-4` (`qa`); TC-08, 18, 20 thuộc `ACC-001`; TC-41 chờ `REC-002`.

### 9.2 `W32-3` — FE

| Việc | Chi tiết |
|---|---|
| Trang | Thêm vùng lãi gộp vào `apps/admin-web/app/[business]/report/revenue/page.tsx`, không thêm route |
| Tải dữ liệu | Gọi `gross-margin` **chỉ** khi người dùng có quyền; lỗi của vùng này không làm hỏng vùng doanh thu |
| Hiển thị | Tổng kỳ, điểm, bảng SKU có phân trang kèm *"đang hiện n / `tongSoSku` SKU"*, cầu nối. `null` ⇒ `—`, không bao giờ `0`. `isStale = true` ⇒ cảnh báo *số cũ*. `daTongHop = false` của `gross-margin` ⇒ *chưa tổng hợp*, không hiện `0`. `asOfUtc`, `isStale`, `ngayTongHopMoiNhat`, `dinhNghiaTien` lấy từ `/revenue`, `gross-margin` không có (`D-714` (6)) |
| Nhãn | Bốn nhãn của SRS §10 theo cờ; hàng SKU ghi rõ *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*; kỳ `DaChot` không có nút tổng hợp lại. Cạnh lãi gộp kỳ, khi số đếm > 0 (`D-692` (5)): *"n/m đơn chưa có số phí ship"* (m = `orderDocumentCount`), *"n đơn sàn chưa có số phí sàn"*, kèm *"lãi gộp đang cao hơn thật nếu các đơn này có phí"*; `0` hoặc `null` ⇒ không hiện. Khi đang lọc SKU, tổng kỳ phải kèm *"tổng của mọi SKU trong kỳ, không riêng SKU đang lọc"* (`D-714` (7)); ô lãi gộp kỳ và cầu nối lúc đó trống |
| CSV | Bỏ cột lãi gộp khi `costMissing` (TC-17) |
| Hợp đồng | Kiểu từ `schema.d.ts` do 2e (lãi gộp, chất lượng dữ liệu) và 2g (`asOfUtc`, `isStale`) sinh; không khai tay |
| Test | Có/không quyền; đủ năm cờ; `null` không thành `0`; ca kỳ chốt của TC-79; nhãn thiếu phí (TC-91 ⑦); lọc SKU ⇒ có nhãn tổng của mọi SKU; `daTongHop = false` ⇒ không có `0`; ảnh so sánh không phụ thuộc ngày hiện tại. Riêng phần ảnh (`#19`, `19-report-revenue.png`: xem ảnh, thêm mask, sinh lại) làm ở `W32-4`, vai `qa` (`D-716` (4)(5)) |

---

## 10. Rủi ro

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| K1 | **Doanh thu `DonHang` về 0 ở mọi môi trường.** Không đơn thật nào đi tới "vận đơn đã đối soát `Delivered`": tạo vận đơn vướng ba lớp chặn `0107` → `0109` → `0110`, và sau đó chưa hãng nào có phần đọc trạng thái (bảng dưới). Nối hãng hoặc chỉ ghi `CodAmount` đều chưa đủ | Cờ `Reporting:DonHangTheoMocGiao` tắt ở production (`D-700`), điều kiện bật dưới bảng; `D-698`; log `Warning` ở §5.2; ghi vào hướng dẫn phát hành |
| K2 | `BanLe` hôm nay đứng ở lượt chạy đầu tiên của ngày: mốc ghi = hôm nay, lượt sau `mốc + 1` > hôm nay ⇒ khoảng rỗng. Hoá đơn phát sinh sau đó không vào báo cáo cho tới khi chạy tay | Lỗi có sẵn từ `WP-08`, đã sửa ở `2c2` (`D-686`); phần còn sót khi job nghỉ dài: K10. Môi trường chưa có `2c2` thì gọi tay `POST /api/v1/reports/aggregate` với `tuNgay` = ngày cũ nhất cần tính lại, không muộn hơn **ngày của mốc**, và `denNgay` = hôm nay. Không gọi riêng một ngày khi job đã dừng: bản cũ đẩy mốc qua các ngày chưa chạy (§5.3) |
| K3 | Lỗi DI làm hỏng cả báo cáo doanh thu | §6.3, test resolve ở 2b, trước mọi lát tiêm port |
| K4 | Một fact hỏng chặn cả lượt (một UoW) | Giữ fail-closed; `RepRunLog` `Failed` + log lỗi đã có |
| K5 | Test as-built dựng đơn không vận đơn sẽ đỏ ở 2d2 | Sửa dữ liệu dựng (thêm vận đơn giả), không nới khẳng định. Trừ ca đối chiếu kỳ `DaChot` với đơn 0 vận đơn (§9.1, 2d2). Các ca của 2d2a và TC-82, 88, 89 **ghim cờ `false`**, giữ nguyên dữ liệu: thêm vận đơn giả cho chúng thì nhánh tắt, là chế độ production, gần như hết test. Chế độ mặc định (cờ bật) phải được chạy lại bằng ca thêm |
| K6 | Ô ngoài khoảng rebuild cũng bị ghi | Log danh sách ô; `RowsWritten` đếm đủ |
| K7 | **"Lãi gộp sau phí" bằng lãi gộp trước phí, không có cảnh báo.** Hai cột phí trên đơn chưa có nguồn ghi (bảng dưới). Theo luật đã ký, phí `NULL` không cấn trừ ⇒ tổng phí = 0, `SettlementPendingCount` = 0, 0 cờ. TC-40, TC-68, TC-72 vẫn xanh vì dữ liệu dựng tự đặt phí | Hai số đếm + nhãn cảnh báo (`D-692`, §5.6, §6.4); người đã chọn phát hành kèm cảnh báo; đường ghi phí ship phải có trước khi nối hãng đầu tiên (`D-701`) |
| K8 | Hoá đơn bán lẻ commit **sau** lúc chốt kỳ mà thuộc ngày của kỳ đó: đọc lại bỏ ô `DaChot` ⇒ không vào kỳ nào. `2b2` chỉ chặn được phần đã commit trước lúc đối chiếu | Đối chiếu lại kỳ đã chốt vẫn thấy lệch. Ngày cuối phải đã qua: code chặn từ `D-712` (§4.4). Runbook: chốt khi quầy đã ngừng bán |
| K9 | Nguồn chưa có mốc mà gọi tay một khoảng kết thúc hơn 366 ngày trước ⇒ mốc nhảy về ngày cũ, mọi lượt tự động sau ném `Reports:0003` (`qa` nêu ở `2c2`) | Đã sửa ở lát 2g (`D-709`), có ca TC-94 (d): mốc trống chỉ nhận mốc khi `denNgay ≥ hôm nay − 30` (§5.7, hàng "Mốc trống"). Backfill và cách gỡ khi đã vướng: §7.4 |
| K10 | **Job nghỉ từ `LookbackNgay` ngày trở lên thì ngày của mốc thiếu doanh thu, không có lỗi.** Mốc = D chỉ nói job đã chạy *trong* ngày D; trước `1274be22`, khoảng tự động bắt đầu từ D+1 (docreview vòng 12 của SRS). `LookbackNgay = 1` thì mỗi ngày đều sót phần sau lượt cuối | Đã sửa ở `1274be22` (`D-711`): khoảng luôn gồm ngày của mốc, mốc chỉ tiến khi khoảng phủ ngày đó (§5.3); TC-88. Môi trường còn chạy bản cũ: sau mỗi lần job nghỉ dài thì gọi tay riêng ngày cuối cùng job còn chạy trước khi nghỉ |

**K1, các lớp chặn theo thứ tự ném trong `CreateShipmentAsync`** (`D-694`):

| Thứ tự | Chặn ở | Vì sao đơn thật luôn vướng | Nguồn |
|---|---|---|---|
| 1 | `0107` chưa có địa chỉ giao | `OrderShippingDirectory` luôn trả `Delivery: null`, vì đơn chưa lưu địa chỉ giao (`D-514` (5)) | `ShipmentAppService.cs:98-105`, `OrderShippingDirectory.cs:55` |
| 2 | `0109` chưa chốt COD | `Order.CodAmount` chỉ được ghi lần đầu ở `DatVanChuyen`, hàm này chỉ test gọi | `ShipmentAppService.cs:107`, `Order.cs:336` |
| 3 | `0110` thiếu cân nặng | `Order.WeightGram` cùng cửa ghi đó; `UnitWeightGram` của dòng luôn `null` | `ShipmentAppService.cs:109-111`, `ShipmentWeight.cs:33-34`, `Order.cs:339`, `OrderShippingDirectory.cs:44` |
| Sau khi tạo được | Không có đối soát | Ngoài lớp giả trong test, chưa lớp nào cài `IShippingCarrierStatusReader` | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Carriers/IShippingCarrierStatusReader.cs` |

**Điều kiện bật cờ ở production** (`D-700`): một đơn thật do checkout tạo đi hết tới `Delivered` đã đối soát, **và** kế toán đã chọn mốc ở `D-698`. Để đơn đi hết được cần đủ sáu việc (`D-694`): đơn lưu địa chỉ giao · có COD lúc chốt (trả trước ⇒ `0`) · có cân nặng · hãng thật tạo được vận đơn · có lớp thật đọc trạng thái · phí ship được chép về đơn.
**Phải xét lại trước khi bật** (`D-713` (3)): có chặn bằng code việc chốt kỳ khi mốc chưa tới ngày cuối kỳ không, một cổng cho cả mốc trống (`D-710`) lẫn mốc chậm. Cờ tắt thì `0021` đã chặn mọi lần chốt; bật cờ rồi thì chỉ còn runbook §7.4 giữ. Bản triển khai ở production cũng phải gồm `1274be22` (`D-712`).
Bằng chứng: một đơn do checkout tạo đi hết tạo vận đơn → đối soát → `Delivered` → vào ô doanh thu đúng ngày giao, không gieo tay trường nào. Bước cuối kiểm ở đâu khi cờ production còn tắt: `D-703`, đề xuất, chờ người. Không đổi trống thành `0` hay bỏ kiểm để đi tiếp. Việc này nằm ngoài `WP-32`: người đã đồng ý mở một WP riêng ở GĐ3 (`D-702`), số WP và thứ tự chưa có.

**K7, kết quả kiểm code** (`codegraph_explore` 3 truy vấn + `Grep` `ChannelFeeAmount`, `ShippingFeeActual`, `.DatVanChuyen(` trên `modules/**`, `src/**`, `test/**`):

| Đường | Thấy gì |
|---|---|
| `Order.ChannelFeeAmount` | Khai ở `Order.cs:173`, ánh xạ ở `SalesDbContextModelCreatingExtensions.cs:38`; **0** lệnh gán ở mọi nơi, kể cả test |
| Đơn sàn | `MarketplaceOrderFactory.TaoOrder` (`:85-114`) không gán phí; `ChannelOrderPulledEto` (`ChannelEvents.cs:17-30`) không có trường phí sàn. `CHN-*` và `REC-002` ở GĐ5 |
| `Order.ShippingFeeActual` | Chỉ gán ở `Order.DatVanChuyen` (`Order.cs:338`); hàm này **chỉ** test gọi. Checkout (`DonHangAppService`) và đơn sàn không gọi |
| Hãng vận chuyển thật | Phí hãng báo **có** ở `Shipment.ShippingFee` (`Shipment.cs:193`, từ `GhnCarrierProvider.cs:162`) và trong `ShipmentCreatedEto.ShippingFee`, nhưng bên nhận duy nhất là sổ COD (`ShipmentCodRecordHandlers.cs:18`). `shp-001` §7.1 (:868) giao việc chép sang đơn cho một consumer của Sales; chưa WP nào nhận |
| Đối soát COD (`WP-28`, `WP-29`) | `WP-28` chỉ đổi `CodAmount`. `rec-003` không có trường phí ship; module `Reconciliation` 0 kiểu về phí |
| Báo cáo khác | `REP-003` (`GrossMargin2Amount`) và `ACC-001` (`ShippingFee`, `ChannelFee`) dùng cùng nguồn nên dính cùng lỗi: báo cho `W33-1`, `W34-1` |

**Đường lùi chung** (suy từ code của bản trước tại `2d064d97`, chưa chạy). Cột và index mới để nguyên, vô hại. Thủ tục và câu SQL: [`REP-002-deploy`](../../ops/REP-002-deploy.md) §4.1.

| Cờ mốc giao | Cách lùi |
|---|---|
| Chưa từng bật | Triển khai lại bản trước. Fact đã nằm ở ngày tạo đơn nên không cần rebuild cả khoảng mở; rebuild ở bản trước còn làm mất giá vốn đã chụp (§7.2) |
| Đã từng bật, kể cả do quên cấu hình (thiếu khoá là **bật**) | **Trên bản mới:** đặt cờ `false`, khởi động lại, rebuild `DoanhThu` mọi khoảng mở tới `status` = `2`, kiểm các fact `DonHang` còn nằm khác ngày tạo đơn theo gạch "Kỳ đã chốt" dưới đây. Xong mới triển khai bản trước |

- **Vì sao không để bản trước tự rebuild:** nó xoá fact theo ngày rồi chèn đơn theo ngày tạo, mỗi ngày một giao dịch, từ ngày cũ tới ngày mới. Đơn tạo ngày 1, giao ngày 5: tới ngày 1 thì dòng ở ngày 5 vẫn còn nên chèn vấp `23505` (`IX_RptFactSalesLines_TenantId_Nguon_DongNguon`) và lượt dừng. Nếu khoảng rebuild chỉ có ngày 5 thì dòng bị xoá mà không được chèn lại, không có lỗi. Bản mới tính lại cả hai ngày trong một giao dịch (§5.4) nên không vấp.
- **Kỳ đã chốt:** sau bước rebuild ở bản mới, fact chỉ còn nằm khác ngày tạo khi ngày fact hoặc ngày tạo thuộc kỳ đã chốt.
  - **Cả hai ngày đã chốt** (cùng kỳ hay hai kỳ khác nhau): để nguyên, không chặn việc lùi. Rebuild và lượt tổng hợp của bản trước đều ném `0011` ở từng ngày đã chốt trước khi xoá, nên không chạm tới dòng này. Không mở lại các kỳ đó khi còn chạy bản trước.
  - **Chỉ một ngày đã chốt:** dừng, hỏi kế toán. Ngày tạo còn mở thì bản trước vấp `23505` khi rebuild ngày tạo; ngày fact còn mở (`GiuOMo`) thì bản trước xoá mất dòng khi rebuild ngày fact. Không bắt buộc mở kỳ (`D-707` (5)): có thể lùi và **cấm rebuild đúng ngày còn mở đó** trên bản trước. Nếu chọn mở kỳ thì rebuild lại trên bản mới rồi kiểm lại từ đầu: mở một kỳ có thể biến dòng "cả hai đã chốt" thành dòng "chỉ một", kéo theo mở dần các kỳ trước. Kỳ đã mở không chốt lại được trên bản mới khi cờ tắt (`0021`), và số đã chốt có thể đổi.
- **Sau khi lùi:** lượt tự động của bản trước chạy từ `mốc + 1`, không đọc lại ngày của mốc. Chứng từ phát sinh sau lượt cuối trong ngày chỉ vào báo cáo khi rebuild ngày đó sau khi ngày kết thúc, như trước `WP-32`.

---

## 11. Thay đổi cần sửa ở `SHP-002`

Sửa tài liệu đã duyệt nên **người ký lại** (`D-610`), `W32-2` không bắt đầu trước đó.
**Đã áp:** BA đưa S1–S10 vào [`shp-002`](../shipping/shp-002-webhook-trang-thai-van-don.md) v0.4.20 (26/12/2026); v0.4.21 đến v0.4.23 sửa tiếp theo docreview. Bản đem ký là **v0.4.23**. Từ đây bản `shp-002` thắng; S1–S10 dưới đây là bản nháp gốc, giữ làm dấu vết.

**v0.4.23 khác bản nháp ở:**

- S2 — mốc giao kẹp tiếp với `nowUtc`; `ConfirmFromReconciliation` ghi bằng `ConfirmedAtUtc`.
- S4 — §7.4 thêm ba hàng: lọc SQL, một đơn nhiều vận đơn đã giao (kèm câu "chọn trên kết quả `GetByOrderIdsAsync`"), đầu vào sai (§3.2 tệp này đã khớp).
- S7 — §11 thêm hai chỗ test ghim schema (§9.1, lát 2a).
- S9 — `TC-58` thêm ca (h), (i); `TC-59` thêm đơn có hai vận đơn đã giao, danh sách đơn rỗng / trùng / 1001.

**S1 — Header:** phiên bản `v0.4.20 — <ngày>`: "áp `D-567` (4)(5), `D-610`: cột `ShpShipments.ProviderDeliveredAtUtc`, cổng đọc `IDeliveredShipmentReader`".

**S2 — §5.2 bảng `ShpShipments`, chèn ngay sau dòng `ConfirmedAtUtc` (dòng 356):**

> | `ProviderDeliveredAtUtc` | `timestamptz` | ✔ | **mốc giao**: thời điểm sự kiện `Delivered` của hãng, đã kẹp `min(ProviderOccurredAtUtc ?? ReceivedAtUtc, ReceivedAtUtc)`, của **lần đối soát xác nhận** (`D-567`) | chỉ ghi khi đích `Delivered` + `Source = Reconciliation`, cùng cửa với `ConfirmedAtUtc`; luôn ≤ `ConfirmedAtUtc`; mốc < `CreatedAtUtc` ⇒ ghi `NULL` + log `Warning`. `NULL` ⇒ bên đọc dùng `ConfirmedAtUtc`. `Returned`/webhook/sửa tay **không** ghi. **Khác** `ShipmentDeliveredEto.DeliveredAtUtc` (= `ConfirmedAtUtc`, không đổi) |

**S3 — §5.2 bảng index & ràng buộc, thêm ba dòng nhóm `ShpShipments`:**

> | `ShpShipments` | CHECK `CK_ShpShipments_ProviderDeliveredAt` | `"ProviderDeliveredAtUtc" IS NULL OR ("Status" = 7 AND "ProviderDeliveredAtUtc" <= "ConfirmedAtUtc")` | mốc giao chỉ có ở vận đơn `Delivered` và không sau lúc xác nhận (`D-567` (1)) |
> | `ShpShipments` | INDEX `IX_ShpShipments_TenantId_ConfirmedAt_Delivered` | `(TenantId, ConfirmedAtUtc, Id) WHERE "Status" = 7` | cổng đọc §7.4 theo ngày xác nhận |
> | `ShpShipments` | INDEX `IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered` | `(TenantId, ProviderDeliveredAtUtc) WHERE "Status" = 7 AND "ProviderDeliveredAtUtc" IS NOT NULL` | cổng đọc §7.4 theo mốc giao |

**S4 — mục mới §7.4 "Cổng đọc mốc giao cho báo cáo" (sau §7.3):** chép khối mã và ba dòng đầu của bảng ở §3.2 tệp này, kèm câu: "Không `IApplicationService`, không `[Authorize]`, 0 endpoint; tenant theo data filter; bên gọi: `REP-002`, `REP-003`."

**S5 — bảng đường bắt kịp §7.1, dòng `REP-001` (dòng 766), thêm vào cuối cột cơ chế:** "nguồn đọc lại = `IDeliveredShipmentReader` (§7.4)".

**S6 — §8.1, thêm bất biến 13:**

> | 13 | **Mốc giao ≤ thời điểm xác nhận**; chỉ vận đơn `Delivered` có mốc giao | một cửa ghi `Shipment.XacNhanDoiSoat` + CHECK `CK_ShpShipments_ProviderDeliveredAt` (§5.2) |

**S7 — §11, thêm dòng:**

> | Migration `v0.4.20` | một migration EF: cột `ProviderDeliveredAtUtc` nullable + 1 CHECK + 2 INDEX trên `ShpShipments`; expand-only, **không** backfill (dòng cũ `NULL` ⇒ dùng `ConfirmedAtUtc`). Lùi: bên đọc trả `ConfirmedAtUtc`, để nguyên cột |

**S8 — §12, thêm dòng:**

> | **Đối soát `Delivered` có mốc hãng trước lúc tạo vận đơn** | đồng hồ hoặc múi giờ của hãng sai | vẫn xác nhận; `ProviderDeliveredAtUtc = NULL`; log `Warning` (`ShipmentId`, `RunId`, hãng), không log payload |

**S9 — §14.1, hai ca `TC-58` (ghi mốc giao) và `TC-59` (cổng đọc + CHECK):** nội dung ở `shp-002` §14.1. BA đã sửa so với bản nháp ở đây: ca (e)(f) của `TC-58` phát **0** `ShipmentDeliveredEto` (bản nháp viết sai là "mọi ca `DeliveredAtUtc = ConfirmedAtUtc`"); log của reconciler kiểm bằng Integration; `TC-59` thêm `GetByOrderIdsAsync`, đầu vào sai ⇒ `ArgumentException`, và mốc trên vận đơn không `Delivered` ⇒ `23514`.

**S10 — §15.4:** một dòng lịch sử `v0.4.20`.

**[`SHP-002-arch.md`](../shipping/SHP-002-arch.md)** (ARCH đã sửa, không đổi thiết kế cũ): §4 ghi `WP-32` thêm cột `ProviderDeliveredAtUtc`; §5.6 ghi giá trị `min(mocSuKien, nowUtc)`; vòng 9 gắn `shp-002` v0.4.23 và đổi nhãn `D-550`…`D-553` sang đã có code.

---

## 12. docDeviation — SRS `rep-002` lệch code hoặc thiếu

Bảng gốc soi SRS v0.11. Cột cuối là trạng thái sau SRS v0.18, riêng V24 sau v0.19 (người ký v0.15 ngày 26/12/2026; v0.16–v0.20 chép `D-697`…`D-702`, `D-705`…`D-710`). V25 đóng ở v0.21, V26 ở v0.22. Không còn dòng nào mở.

| # | Chỗ SRS | Lệch | Sau v0.18 |
|---|---|---|---|
| V1 | BR-017 (§8.1), §4.2 | Đòi `FulfillmentStatus = Delivered`, nhưng Sales chưa có consumer `ShipmentDeliveredEto`; trục này chỉ đổi bằng tay (`OrderStatusAppService.cs:59-88`). `shp-002` §7.1 từng mô tả consumer đó như đã có | Đóng: `D-697`, SRS bỏ điều kiện này (TC-97). Câu ở `shp-002` đã sửa (v0.4.21) |
| V2 | §4.2, BR-017, TC-42 | `D-577` (3)(7) giao BA ghi luật so `ClosedAtUtc`; SRS chưa ghi | Đóng: không áp cho `REP-002` (`D-683`) |
| V3 | §4.2, §8.2, §12 | Chưa trỏ `D-572` (3): khoá shared trước cổng, exclusive trước băm, khoá ghi `DonHang` | Đóng: TC-80, TC-81 (thay cho "ca ⑫" từng đề nghị) |
| V4 | §4.2 | Chưa nói phải tách xoá theo nguồn; as-built xoá cả ngày | Đóng: TC-82 |
| V5 | §4.2 | Chưa xử lý "ô đích `DaChot`" của fact cũ (DOCREV P3 #2) | Đóng: ném `0011`, giữ fact cũ, TC-83 |
| V6 | §7.2, §14.4 | Ghi port giá vốn "đã có"; trong Host nó chưa resolve được (§6.3) | Đóng: TC-85 |
| V7 | §6.1 `BatBuocCoGiaVon = true` | Trái §12, TC-73, TC-79 (xem thì `200` + `null`) | Đóng: `D-689`, TC-86 |
| V8 | §6.1, §6.2 | `GetDataQualityAsync` không có route; `HangSku` không phân trang; tổng route thành 17 | Đóng: `D-689`, TC-87 |
| V9 | §5.2.4 | Bảng kỳ không có bên ghi, bên đọc, định nghĩa kỳ; `EXCLUDE` thiếu `COALESCE` và `CostingMethod`; "ca đối chứng `Status`" không áp được vì bảng không có cột đó | Đóng với `WP-32`: bảng hoãn (`D-699`); WP dựng bảng phải sửa, dùng §7.3 |
| V10 | §5.2.2 | Chưa nói ghi lại ô có giữ giá đã chụp không | Đóng: giữ, TC-84 |
| V11 | BR-018, TC-44 | "Lượt kế tiếp không sửa D" chỉ còn đúng khi D cũ hơn lookback | Đóng |
| V12 | §0, §4.2 | Job chỉ chạy `mốc + 1` nên số trong ngày đứng yên (K2) | Đóng: TC-88, TC-89 |
| V13 | §6.3, §12, §15.2 | DOCREV P3 #4 và #5 chưa sửa | Đóng |
| V14 | BR-002 (§8.1), §12 | `warnings[]` không có trong DTO: FE dựng nhãn từ cờ. (v0.1 của tệp này ghi nhầm chỗ là §9, §13) | Đóng: BR-002 ghi rõ không có trường này, §12 đổi sang cờ |
| V15 | Số dòng trích | `Order.cs`, `eCommerceDbContext.cs`, `Shipment.cs` lệch vài dòng | Đóng |
| V16 | §5.2.1, §6.3, §14.1 | Chưa có luật làm tròn hai cột phí và bốn ca của `D-691` ⑥ | Đóng: `D-691`, TC-90 |
| V17 | §6.1/§10, §14.1 | Chưa nói job lặp tenant và lượt backfill ngày cũ không đổi `asOfUtc` (§5.3, §5.7); chưa có ca cho hai việc này | Đóng: §4.2, TC-93, TC-94 |
| V18 | §5.2.1, §6.1, §10 | Không nói hai cột phí trên đơn chưa có nguồn ghi (§10 K7) | Đóng: `D-692`, TC-91, TC-92 |
| V19 | §4.2, §12 (v0.13) | Docreview vòng 9 #1, #3, #4: luật bỏ ngày `DaChot` đọc được là bỏ cả đơn; thiếu ngoại lệ "đã có fact"; chưa nói nhặt mầm không lọc đơn huỷ | Đóng: §5.3, §5.4; TC-83 (b)(d), TC-44 ③ |
| V20 | §4.2, §5.2.3 (v0.13) | Docreview vòng 9 #2: tổng hợp tay một ngày làm mốc nhảy qua các ngày chưa chạy | Đóng: `GhiNhanKhoang` (§5.3); TC-94 (b)(c) |
| V21 | §11 (v0.14) | Docreview tệp này #1, #2, #5: nói chưa rebuild thì chốt kỳ bị `0014`, trong khi code không đếm lệch vừa thấy; không nói dòng lệch đóng thế nào | Đóng: `D-695`, `D-696`, §4.4; TC-95, TC-96; `rep-001` BR-012 |
| V22 | §14.1 TC-89 (v0.14) | Docreview tệp này #11: "đúng 1 log" lẫn với log giữ nguyên dòng của 2d2 | Đóng: TC-89 chỉ đếm log bỏ ô; §5.3 |
| V23 | §8.2, bảng khoá giao dịch PostgreSQL; `rep-001` §8.2, bảng khoá | Chưa có khoá đối chiếu của lát `2b2` (§4.2); SRS ghi "hai hằng không gian", nay là ba | Đóng: hai bảng khoá đã có hàng đối chiếu, `rep-002` §8.2 ghi "ba hằng không gian" |
| V24 | §4.2, §14.1 TC-94 (v0.18) | Chưa nói mốc trống + gọi tay một khoảng rất cũ thì mốc xử lý thế nào (§10 K9); chưa có ca | Đóng: SRS v0.19 §4.2 có câu của `D-709`, §14.1 có ca TC-94 (d); code ở lát 2g |
| V25 | `rep-002` v0.20 §4.2, TC-88, TC-94; `rep-001` v0.8 §3.2, §3.3, bảng lỗi, §12, §14 | Khoảng tự động và luật liền còn tính từ `mốc + 1` (`D-711`); chốt kỳ chưa kết thúc chưa bị chặn (`D-712`) | Đóng: `rep-002` v0.21, `rep-001` v0.9; chờ người ký ở `W32-n` |
| V26 | `rep-002` v0.21 §6.1, BR-013, §10 | Không nói tổng kỳ và `0018` tính trên SKU nào khi lọc `Sku`; lãi gộp thiếu `DaTongHop` (`D-714`) | Đóng: `rep-002` v0.22, TC-100; chờ người ký ở `W32-n` |

---

## 13. Câu hỏi mở

### 13.1 Trạng thái chín câu đầu

| Mã | Câu hỏi | Trạng thái | Kết quả hoặc khuyến nghị | Lát bị chặn |
|---|---|---|---|---|
| AQ1 | Luật xếp ngày khi ngày giao thuộc kỳ `DaChot` | Chốt `D-683` | Theo SRS: tra fact hiện có, dời sang ngày xác nhận, cả hai chốt ⇒ `0011`. Nợ `W33-1`: `REP-003` lấy ngày từ `RptFactSalesLines` | — |
| AQ2 | Có đòi `Order.FulfillmentStatus = Delivered` không | Người chốt `D-697` | (a) Không đòi, kèm log đếm | — |
| AQ3 | Đơn không có vận đơn ghi doanh thu thế nào | Người chốt `D-698` | (a) Chưa ghi, có đếm và báo. Kế toán còn phải chọn mốc ghi nhận | không lát nào; chặn bật cờ ở production |
| AQ4 | Đưa `D-172` vào `WP-32` | Chốt `D-686` | Có. Đọc lại làm sớm ở `2c2`; nhịp, độ tươi, lặp tenant ở 2g (§5.7) | — |
| AQ5 | Dựng `RptGrossMarginSnapshot` ở `WP-32` | Người chốt `D-699` | (a) Hoãn; bỏ lát 2f, lãi gộp tính lúc đọc | — |
| AQ6 | Sửa DI hai adapter giá vốn ở đâu | Chốt `D-688` | Commit đầu của 2b | — |
| AQ7 | `BatBuocCoGiaVon` và phân trang `HangSku` | Chốt `D-689` | Mặc định `false`; phân trang 100/500 | — |
| AQ8 | Bật nguồn `DonHang` mới ở production lúc nào | Người chốt `D-700` | (b) Cờ `Reporting:DonHangTheoMocGiao`, không cấu hình ⇒ bật; production tắt tới khi một đơn thật đi hết tới `Delivered` đã đối soát; **không chốt kỳ** khi cờ tắt (`0021`, `D-705`). Câu `DinhNghiaTien` theo cờ: `D-706`. Cách làm: §5.4, lát 2d2b | không lát nào; `D-703` (đề xuất) chặn bật cờ ở production |
| AQ9 | Làm tròn hai cột phí | Chốt `D-691` | Một lần ở tổng ô, 2 chữ số, `AwayFromZero` | — |

### 13.2 `REP-002-AQ10` — phí sàn và phí ship trên đơn chưa có nguồn ghi (K7)

**Đã hỏi:** cho tới khi có code ghi hai trường phí, báo cáo hiện lãi gộp thế nào để người đọc không tưởng đã trừ phí? DEC tách thành ba dòng; các phương án đã loại nằm ở `D-692` ①.

| Dòng | Trạng thái | Kết quả hoặc khuyến nghị | Chặn |
|---|---|---|---|
| `D-692` | **Chốt** (DEC tạm chốt) | Giữ công thức lãi gộp. Thêm hai cột đếm ngay ở migration 2, CHECK năm cột, ba trường DTO, nhãn FE: §5.6, §6.4, §7.2, §9.2 | — |
| `D-693` | Người chốt `D-701` | (A) Phát hành lãi gộp kèm cảnh báo. Đường ghi phí ship phải có trước khi nối hãng đầu tiên, phí sàn trước khi nối sàn đầu tiên (GĐ5) | nối hãng đầu tiên; không lát nào |
| `D-694` | Người chốt `D-700` (lúc bật cờ), `D-702` (mở WP) | (a) Mở một WP nối "đơn → vận đơn" ở GĐ3, chủ `SAL-002`/`SAL-003`, viết SRS trước; thứ tự do người chọn sau. Ba lớp chặn và sáu việc cần có: §10 K1 | bật cờ ở production; không lát nào |

**Ràng buộc cho WP nối đơn → vận đơn** (ngoài `WP-32`): consumer `ShipmentCreatedEto` ở Sales chép `ShippingFee` sang `Order.ShippingFeeActual` bằng **hàm ghi hẹp**; `DatVanChuyen` ghi đè cả sáu trường, gồm `CodAmount` (`Order.cs:334-339`).
**Nợ:** `W33-1` (`GrossMargin2Amount`) và `W34-1` (bản xuất `ACC-001`) phải mang cùng lời cảnh báo (`D-692` (7)).
**Lùi:** bỏ các trường ở DTO và nhãn FE rồi `pnpm gen:api`; cột để nguyên. `D-701`: thu quyền `Reports.GrossMargin` ở production, 0 code.

### 13.3 `REP-002-AQ11`, `REP-002-AQ12` — chốt kỳ và dòng lệch (docreview tệp này #1, #2)

| Mã | Câu hỏi | Trạng thái | Kết quả | Lát bị chặn |
|---|---|---|---|---|
| AQ11 | Lưu trước khi đếm dòng lệch lúc chốt kỳ: làm ở `WP-32` hay chờ `WP-33` | Chốt `D-695` | Làm ở `WP-32`, lát `2b2` (§4.4) | — |
| AQ12 | Cửa đóng dòng lệch của `D-578`: làm ở `WP-32` hay chờ `WP-33` | Chốt `D-696` | Làm ở `WP-32`, cùng lát, cho `BanHang` và `TonKho`; rebuild không đóng | — |

Phần `D-696` (4) để `arch` chọn: đối chiếu và chốt kỳ dùng chung một khoá, đặt ở tầng DB và giữ tới commit (§4.4).
**Còn lại cho `W33-1`:** bộ so và danh sách phép chiếu của `REP-003`, dùng lại `KetQuaSoNgay`, `ChonDongDong`, `GiuDeDoiChieuAsync`; việc "lưu trước khi đếm" ở `rep-003` §12 đã làm ở `WP-32`.

### 13.4 `REP-002-AQ13`…`REP-002-AQ17` — mốc tổng hợp, chốt kỳ, rebuild kẹt

| Mã | Câu hỏi | Trạng thái | Kết quả | Lát bị chặn |
|---|---|---|---|---|
| AQ13 | Mốc trống mà gọi tay một khoảng rất cũ | Chốt `D-709` | Chỉ nhận mốc khi khoảng kết thúc từ `hôm nay − 30` (§5.3, §5.7); đã làm ở 2g | — |
| AQ14 | Có chặn chốt kỳ có ngày cuối từ hôm nay trở đi không | Chốt `D-712` | Chặn, `Reports:0002` (§4.4), đã làm ở `1274be22` | — |
| AQ15 | Có chặn bằng code việc chốt kỳ khi mốc chưa tới ngày cuối kỳ không | Chốt `D-713` | Không thêm code; runbook bắt chạy một lượt tổng hợp và đọc hai mốc ngay trước khi chốt (§7.4) | không lát nào; xét lại trước khi bật cờ ở production hoặc bật đa tenant (§10 K1) |
| AQ16 | `POST /aggregate` chỉ gửi `denNgay`: đầu khoảng giữ `mốc + 1` hay đổi thành ngày của mốc | Chốt `D-713` | Giữ `KhoangTongHop.XacDinh`: ô vẫn ghi, trả `200`, mốc không tiến, lượt tự động sau tính đủ (§5.3). Đổi đầu khoảng thì ngày của mốc thành bắt buộc, ném `0011` khi ngày đó đã chốt | không lát nào; xét lại trước release |
| AQ17 | Lượt rebuild kẹt ở `Running` sau khi Host dừng giữa lượt, không API nào gỡ (§7.4): xử lý khi nào | Tạm chốt `D-719` | Ghi nợ, `W32-5` không sửa code. `WP-33` làm một cơ chế dọn lượt chết dùng chung cho rebuild và job của nó: thiết kế ở `W33-1`, code ở `W33-2` | không lát nào của `WP-32`; chặn release |

---

## 14. Tự kiểm

- [x] Mỗi bảng có module chủ; mỗi hợp đồng có bên gọi thật; không module nguồn nào tham chiếu Reporting.
- [x] Mỗi thay đổi schema có migration expand-only và đường lùi; index unique mới chỉ ở §7.3, có `NULLS NOT DISTINCT`.
- [x] Mỗi lát có test và điểm xanh. Mốc ≤ 600 dòng **không** đạt ở lát đã xong nào nếu tính cả test (§9.1).
- [x] Đã đo: `lock_timeout` áp cho advisory lock trên PostgreSQL 17.12.
- [x] Mọi ca TC-80…TC-100 của SRS v0.23, kể cả từng ca con thêm ở v0.14, có lát nhận; mọi ca ⬜ còn lại có hàng nhận (§9.1).
- [x] Đã có ca đo trong code từ lát 2b, `2b2` (ARCH không tự chạy lại): lưu trước câu đếm (TC-95), hạn lệnh so với hạn khoá (§4.2), resolve port trong Host (TC-85).
- [ ] Chưa đo: kỳ chốt trong khi chưa có mốc hoặc mốc chưa tới cuối kỳ, gỡ kỳ đã lỡ chốt có ngày cuối ở tương lai (§7.4), kế hoạch truy vấn của hai index mới, thời gian job với 100.000 dòng (TC-66), bốn câu `DISTINCT` tenant (§5.7).

## 15. Lịch sử

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| v0.1 | 26/12/2026 | ARCH N311 (`W32-1`): bản đầu, 8 câu mở, 15 `docDeviation`, 8 lát BE |
| v0.2 | 26/12/2026 | ARCH N311: áp `D-683`…`D-691`; lát `2c2` (§5.3, §9.1); lặp tenant (§5.7); `IsStale`, `LastRunAtUtc` không tiến khi backfill ngày cũ; khớp SRS v0.12 và `shp-002` v0.4.20; §12 thêm trạng thái, V16–V18, sửa V14; K1 thêm chặn `0109`; K7 + `REP-002-AQ10` (phí trên đơn chưa có nguồn ghi) |
| v0.3 | 26/12/2026 | ARCH N311: áp `D-692`…`D-694`. Năm cột phí + CHECK (§5.6, §7.2), ba trường DTO (§6.4), lát nhận TC-90…TC-94 (§9.1), K1 viết lại theo ba lớp chặn `0107`/`0109`/`0110`, §12 đóng V16–V18, §13.2 đổi từ câu hỏi sang trạng thái; khớp SRS v0.13 và `shp-002` v0.4.21 |
| v0.4 | 26/12/2026 | ARCH N311: khớp SRS v0.14 và `shp-002` v0.4.22. §5.3: bỏ ô không bỏ đơn; `GhiNhanKhoang`, mốc chỉ tiến khi khoảng liền. §5.4: viết lại vòng lặp với `NapDon`/`XepDon` (không lọc đơn huỷ khi nhặt mầm, bỏ trùng + chia lô + bỏ qua khi rỗng, chọn vận đơn trên đủ các vận đơn của đơn); đối chiếu không ném `0011`. §3.2: luật đầu vào sai. §9.1: gán lát cho ca con của TC-16, 22, 44, 77, 83, 89, 91, 94; ba chỗ kèm theo của 2a. §12: V19, V20 |
| v0.5 | 26/12/2026 | ARCH N311: sửa docreview tệp này vòng 1 (#1–#4, #6–#11, #14; #5, #12, #13 BA đã sửa) và áp `D-695`, `D-696`; khớp SRS v0.15, `shp-002` v0.4.23, `rep-001` v0.7. §4.4 mới: ba trạng thái đối chiếu, đóng dòng lệch, lưu trước khi đếm; khoá đối chiếu ở tầng DB. §4.1–§4.3: hai method mới, hạn lệnh dài hơn hạn khoá, nơi lấy danh sách kỳ chốt. §5.1: xét fact ở kỳ chốt trước khi hỏi vận đơn. §5.4: tách khoảng của lượt khỏi khoảng đã ghi (`KetQuaLuotTongHop`), viết riêng cách đối chiếu. §7.4: runbook. §9.1: thêm lát `2b2` (mười lát), ca qua worker, probe `WP-08`. §10 K8, §12 V21–V23, §13.3 |
| v0.6 | 27/12/2026 | ARCH N314, trước lát 2d1/2d2: chép câu trả lời của người `D-697`…`D-702` (§5.2, §7.3, §9.1, §10, §12, §13); bỏ lát 2f. §5.4: cờ `Reporting:DonHangTheoMocGiao` đổi đúng những chỗ nào, cổng `0021` (`D-705`), câu `DinhNghiaTien` (`D-706`). §5.2: `SoDon = 0` vẫn log. §7.4: rebuild tính từ lúc cờ bật. §9.1: tách 2d2 thành 2d2a, 2d2b; nhận TC-97…TC-99; ghi số dòng thật. §5.7, §10 K9, §12 V24: mốc trống + gọi tay khoảng rất cũ |
| v0.7 | 27/12/2026 | ARCH N314, trước lát 2d2a: `D-707` — nhánh `GiuOMo` khi cờ tắt, đường lùi không bắt buộc mở kỳ (§5.4, §7.4, §9.1); bảng những chỗ 2d2a phải nối, đối chiếu code 2d1 (§5.4). `D-709` — mốc trống (§5.3, §5.7, §7.4, §10 K9, §12 V24). Docreview vòng 11 #2 — ghim cờ `false` cho ca của 2d2a (§9.1, K5). Dẫn `D-708` ở câu `DinhNghiaTien`; ghi số thật của 2d1 |
| v0.8 | 27/12/2026 | ARCH N315, sau lát 2d2b và 2g, không đổi thiết kế: §7.4 thêm hai hàng runbook (`D-710`; chốt kỳ chưa kết thúc, nợ chưa quyết); khớp code ở §5.3 (đơn mầm), §5.7 (tên method khoá, khoảng 1–1440 của `NhipJobPhut`), §6.4 (`asOfUtc`, `isStale` `null`); trạng thái và số dòng thật của 2d2a, 2d2b, 2g (§9.1); §10 K9 đã sửa, §12 đóng V24 |
| v0.9 | 27/12/2026 | ARCH N316, trước code: `D-711` — khoảng tự động gồm ngày của mốc, mốc chỉ tiến khi khoảng phủ ngày đó (§5.3, §5.7, §7.4, §10 K2, K10); `D-712` — chặn chốt kỳ chưa kết thúc bằng `KhoangChot.KiemDaKetThuc` (§4.3, §4.4, §7.4, §13.4); `D-713` — chạy một lượt tổng hợp và đọc hai mốc ngay trước khi chốt kỳ (§7.4), xét lại trước khi bật cờ (§10 K1), đóng AQ15, AQ16 (§13.4); thêm hàng việc ở §9.1, V25 ở §12. Docreview vòng 12 #3, #7: §5.4, §5.7 tả code sau 2d2b, 2g và cập nhật số dòng; ngoại lệ tồn kho rỗng ở §7.4. Docreview vòng 13 #1–#4: năm ca cũ phải đổi (§9.1), cách xem mốc và gỡ khi mốc quá xa (§7.4), đóng V25 (§12) |
| v0.10 | 28/12/2026 | ARCH N316, sau `1274be22`, `7d64970c`, `957f3d94`: chép `D-714` — phạm vi khi lọc `Sku`, `0018` xét cả phạm vi, cầu nối khớp 0 đồng, ba trường mới (§6.4), nhãn và `daTongHop` ở FE (§9.2), V26 (§12). Bỏ các câu "code chưa có" của `D-711`, `D-712`; số dòng và trạng thái thật của hai lát cuối (§9.1), K10; cập nhật số dòng code trích ở §4–§8 |
| v0.11 | 28/12/2026 | ARCH N318 (`W32-4`), sau `b5abffda`: ngày do bao đóng kéo thêm chỉ nhận đơn thuộc ô của nó, S không lan ngược (§5.4); lệnh cấm `REPEATABLE READ` chỉ áp cho UoW giành khoá, `gross-margin` và `data-quality` đọc trong một UoW `RepeatableRead` (§4.2, §6.4). `D-717`: giá vốn duyệt muộn chỉ vào khi ô được tính lại (§5.5), hàng runbook trước khi chốt kỳ (§7.4). §7.4: chạy hai migration lúc ít giao dịch. §9.2: phần ảnh `#19` làm ở `W32-4` (`D-716`). Cập nhật số dòng code bị dời ở §5.4, §6.4, §7.4 |
| v0.12 | 28/12/2026 | ARCH N320 (`W32-5`), không đổi thiết kế: §7.4 thêm cách xử lý khi lượt rebuild dừng ở `3`, `4` hoặc kẹt ở `0`, `1` (review `REP-002` vòng 2, P3 #11). §10: sửa đường lùi chung — cờ đã từng bật thì phải tắt cờ và rebuild trên bản mới trước khi triển khai bản trước; dòng có cả hai ngày đã chốt thì để nguyên (docreview vòng 16 #1); §7.2 trỏ tới đó. Khớp SRS v0.24 (docreview vòng 16 #8) |

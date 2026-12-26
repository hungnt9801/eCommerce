# `REP-002` — Kiến trúc liên module: doanh thu theo mốc giao + lãi gộp (`WP-32`)

> Vai **ARCH**, phiên **N311**, chuỗi `gd3-3`, hàng `W32-1`, nhánh `feat/gd3-wp32-bao-cao-lai-gop`.
> Thiết kế phần **chưa có code** của [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) (gọi là **SRS**, v0.11, người + kế toán ký 22/12/2026,
> [biên bản](../../bien-ban-duyet-gd3-3-2026-12-22.md)). Không code, không sinh migration, không sửa SRS.
>
> **Quyết định nền:** `D-566`…`D-572`, `D-577`, `D-581`, `D-183`, `D-610`, `D-622`/`D-623`, `D-631`, `D-172`/`D-273`, `D-171`.
> **Chữ ký:** `REP-002` đỏ cứng ⇒ G2 của tệp này là chữ ký **người**, DEC không tạm duyệt (tiền lệ `D-631`). Nên ký cùng lượt với `SHP-002` (hàng `W32-n`).
>
> **Dò code:** `codegraph_explore` (5 truy vấn đầu báo bận, chạy lại được) rồi `Read`/`Grep` để lấy số dòng. Chỉ mục `gitnexus` không có `ICostPriceLookup`/`ApplyProviderEvent` (cũ) nên không dùng.
> Tệp `-arch` là tài liệu bổ trợ, ngoài mẫu 16 mục của SRS (khuôn [`REP-001-arch.md`](./REP-001-arch.md)).

---

## 1. Bối cảnh & phạm vi

### 1.1 Cái đang có

| Việc | Hiện trạng | Nguồn |
|---|---|---|
| Nguồn `DonHang` | Lấy `Order` `!IsCancelled` theo `CreationTime`, chưa đọc `ShippingHub` | `modules/Reporting/eCommerce.Reporting.Application/TongHopBaoCaoService.cs:341-345` |
| Khoảng job tự chạy | `mốc + 1 → hôm nay`; mốc ghi = hôm nay | `KhoangTongHop.cs:62-72`, `TongHopBaoCaoService.cs:232-241` |
| Xoá–chèn một ngày | Xoá **cả hai nguồn** của ngày, rồi chèn | `TongHopBaoCaoService.cs:165-177`, `:277-290` |
| Cổng `0011` | Một lệnh đọc thường, không khoá | `TongHopBaoCaoService.cs:464-478` |
| Chốt kỳ | Khoá Redis `report:period-close` 2 s, đối chiếu, băm, ghi `DaChot` | `ReportAdminAppService.cs:190-263` |
| Rebuild | Mỗi ngày một UoW, khoá Redis `report:rebuild`, **không** giành `report:tong-hop` | `ReportRebuildWorker.cs:102-143` |
| Đối chiếu | Tính lại nguồn bằng `TinhNgayNguonAsync` rồi so với read-model | `ReportAdminAppService.cs:471-492` |
| Mốc `Delivered` của hãng | Có biến `mocSuKien` đã kẹp, **không** lưu riêng | `modules/ShippingHub/eCommerce.ShippingHub.Domain/Shipments/Shipment.cs:302`, `:353`, `:486-492` |
| Giá vốn | Port `ICostPriceLookup` có trong Contracts, nhưng Host **không** resolve được (§6.3) | `CostPriceContracts.cs:108-115`, `CostPriceLookupAdapter.cs:15` |

### 1.2 Trong phạm vi

1. Mốc giao ở `ShippingHub` + cổng đọc (§3).
2. Cổng kỳ chốt dùng chung `REP-002`/`REP-003` (§4).
3. Chuyển nguồn `DonHang` sang mốc giao đã đối soát, ghi theo bao đóng ô (§5).
4. Chụp giá vốn vào fact, gộp phí vào ô ngày (§5.5, §5.6).
5. API đọc lãi gộp + chất lượng dữ liệu + quyền `Reports.GrossMargin` (§6.4, §8).
6. Sửa đăng ký DI của hai adapter giá vốn (§6.3).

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
| R3 | Chiều ngược giữ nguyên: mở rộng `TC15_module_nguon_KHONG_tham_chieu_assembly_Reporting` (`test/eCommerce.Tests/Reporting/RepBatBienTests.cs:184`) thêm assembly `ShippingHub.Application`, `Pricing.Application`. |
| R4 | Đọc `Order`/`OrderLine` qua `Sales.Domain` là ngoại lệ as-built của `WP-08` (SRS §7.2). `WP-32` dùng tiếp trong **đúng** `TongHopBaoCaoService`, không thêm repository module khác. |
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
| Giá trị từ `ApplyProviderEvent` | `mocSuKien` (đã kẹp theo `ReceivedAtUtc`, `Shipment.cs:302`), kẹp thêm một lần với `nowUtc`. |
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

    /// Cùng bộ lọc Delivered + Reconciliation, theo tập đơn (1..1000, không trùng). Đơn không có vận đơn đã giao ⇒ vắng mặt.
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
| Một đơn nhiều vận đơn đã giao | DB chỉ duy nhất theo `(TenantId, OrderId, Generation)` nên không loại trừ được. Reporting lấy vận đơn có `(ConfirmedAtUtc, ShipmentId)` nhỏ nhất, log `Warning`, đơn chỉ tính **một** lần. |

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

- Trình tự mỗi lần: `SET LOCAL lock_timeout = '<n>s'` → lệnh khoá → `SET LOCAL lock_timeout TO DEFAULT`.
- **Đã đo** trên PostgreSQL 17.12 (container `ecommerce-postgres`, hai phiên, đều `ROLLBACK`): một phiên giữ shared, phiên kia xin exclusive với `lock_timeout = 1s` nhận `canceling statement due to lock timeout`; xin shared thì được ngay. Điểm "chưa xác minh" của `D-572` (3) coi như đóng, TC-42 vẫn giữ ca đo.
- `SqlState = 55P03` (đọc qua `DbException.SqlState`) ⇒ `BusinessException(LockErrorCodes.KhongGianhDuocKhoa)` = `eCommerce:Lock:0001`. Giao dịch đã hỏng, bên gọi để rollback.
- `khoaTenant`: gộp XOR bốn `int` của 16 byte `Guid`, host = 0. Không dùng `GetHashCode()`. Trùng băm chỉ gây chờ thừa.
- Hai hằng không gian đặt trong `ReportingLockKeys`. Repo hôm nay chưa dùng `pg_advisory*` ở đâu nên không đụng số.
- **Fail-closed:** không có UoW hoặc UoW không transactional ⇒ `InvalidOperationException`. Khoá `xact` ngoài transaction nhả ngay, tức là không bảo vệ gì.
- Cần mức cô lập `READ COMMITTED` (mặc định, repo không đặt khác): lệnh đọc kỳ sau khi có khoá mới thấy bản vừa commit. Cấm chuyển các UoW này sang `REPEATABLE READ`.

### 4.3 Chỗ chạm và thứ tự khoá

| Đường | Thứ tự |
|---|---|
| Job / `POST /aggregate` (`ChayAsync`) | Redis `report:tong-hop` (giữ nguyên) → `GiuDeGhiAsync` → `GiuDeGhiDonHangAsync` → lập S → cổng → ghi |
| Rebuild `DoanhThu` (`ChayKhoangAsync`) | Redis `report:rebuild` → như trên, trong UoW của cửa sổ ngày |
| Ảnh tồn kho (`ChupAnhTonKhoAsync`, `:420`) | `GiuDeGhiAsync` → cổng → ghi |
| `ClosePeriodAsync` | Redis `PeriodClose` (`ReportAdminAppService.cs:201-209`) → **`GiuDeChotAsync` chèn ngay sau dòng 209**, trước `RepIdempotency.PeriodClose` (`:211`) và lệnh đọc kỳ (`:213`) → đối chiếu (`:245`) → băm (`:254`) → `Chot` |
| `ReopenPeriodAsync` | Redis `PeriodClose` (`:278-285`) → `GiuDeChotAsync` → **đọc lại** kỳ → `MoLai`. Hôm nay kỳ được đọc trước khoá (`:272`), phải chuyển xuống. |
| Cổng fail-sớm lúc xếp hàng (`ReportAdminAppService.cs:570-584`) | Giữ nguyên, chỉ là thông báo sớm |

- Bỏ `ChanNeuGiaoKyDaChotAsync` riêng tư của `TongHopBaoCaoService`; mọi nơi dùng `LuatKyChot.ChanNeuDaChot` với danh sách đã đọc dưới khoá. Mã lỗi vẫn `0011`.
- Không khoá chéo: chốt kỳ chỉ xin `KhongGianKyChot`; đường ghi luôn xin `KhongGianKyChot` rồi mới `KhongGianGhiDonHang`. Không đường nào nâng shared lên exclusive trong một giao dịch.
- Chốt kỳ khi có lượt ghi dài hơn 2 s ⇒ `409 Lock:0001`, người dùng thử lại. Đúng `D-572` (3).
- `BamKyChot`/`SnapshotHash` không đổi (`D-572` (4)).

**Đường lùi:** bỏ ba lời gọi khoá, cổng trở về đọc thường; 0 dữ liệu, 0 migration.

---

## 5. Job tổng hợp

### 5.1 Xếp ngày — một hàm thuần

`eCommerce.Reporting.Domain/BaoCao/XepNgayGhiNhan.cs`:

```csharp
public enum LoaiXepNgay { GiuNguyen = 0, NgayGiao = 1, NgayXacNhan = 2, BiKyChotChan = 3 }
public readonly record struct KetQuaXepNgay(LoaiXepNgay Loai, DateOnly Ngay);

public static class XepNgayGhiNhan
{
    public static KetQuaXepNgay Tinh(DateTime mocGiaoUtc, DateTime xacNhanUtc, DateOnly? ngayFactHienCo,
                                     IReadOnlyList<KyDaChot> kyDaChot, int gioLech);
}
```

| Thứ tự | Điều kiện | Kết quả |
|---|---|---|
| 1 | `ngayFactHienCo` thuộc kỳ `DaChot` | `GiuNguyen` tại ngày đó (nhánh i, SRS §4.2) |
| 2 | Ngày UTC+7 của mốc giao thuộc kỳ mở | `NgayGiao` |
| 3 | Ngày UTC+7 của `ConfirmedAtUtc` thuộc kỳ mở | `NgayXacNhan`; `OccurredAtUtc` của fact vẫn là mốc giao |
| 4 | Cả hai đều `DaChot` | `BiKyChotChan` ⇒ bên gọi ném `0011`. **Cấm** xoá fact cũ rồi không chèn (DOCREV vòng 8 P3 #2). |

`D-577` (3)(4) đề nghị thay bằng luật so với `ClosedAtUtc`; bản này theo SRS đã ký. Khác biệt và khuyến nghị ở `REP-002-AQ1`.

### 5.2 Đơn đủ điều kiện

Đơn vào nguồn `DonHang` khi `IDeliveredShipmentReader` trả vận đơn của nó **và** `!Order.IsCancelled`.
Bản này **không** lọc thêm `Order.FulfillmentStatus = Delivered` như chữ của BR-017: `REP-002-AQ2`. Nếu người chọn giữ điều kiện, §5.3 phải có thêm cửa sổ theo `OrderStatusHistory` và mốc "đủ điều kiện" mới.

Đơn không có vận đơn (khách lấy tại quầy, tự giao) không sinh doanh thu: `REP-002-AQ3`.

### 5.3 Tập ngày của một lượt

| Nguồn | Lượt tự động (`tu`, `den` trống) | Có `tu`/`den` hoặc rebuild |
|---|---|---|
| `BanLe` | `[mốc + 1, hôm nay]` hợp với `[hôm nay − (LookbackNgay − 1), hôm nay]` | đúng khoảng yêu cầu |
| `DonHang` | Mầm = ngày đích (§5.1) của vận đơn trong cửa sổ từ `min(ngày đầu lookback, mốc + 1)` tới bây giờ | mầm = từng ngày của khoảng |

- Ngày của `BanLe` chỉ nằm trong tập nhờ lookback mà thuộc kỳ `DaChot` ⇒ bỏ khỏi tập, log `Information` gom. Ngày từ `mốc + 1` hoặc do người yêu cầu mà `DaChot` ⇒ `0011` như as-built. Không làm vậy thì mỗi lần chốt tháng job sẽ đỏ 3 ngày liền (`D-577` T3).
- `LookbackNgay`: ABP Setting `Reporting.LookbackNgay`, mặc định 3 (`D-172`). Lookback cho `BanLe` là `REP-002-AQ4`; cho `DonHang` là bắt buộc (`D-577` (2): mốc gán trước commit).
- `UoW` của lượt phải transactional (§4.2).

### 5.4 Bao đóng S và ghi

```text
kyChot = GiuDeGhiAsync();  GiuDeGhiDonHangAsync()
S = {}, hangDoi = mầm
lặp khi còn ngày D trong hangDoi (nhỏ trước), D ∉ S:
    S += D
    vanDon  = GetPageAsync([D, D+1) UTC+7) ∪ GetByOrderIdsAsync(OrderId của fact DonHang đang ở ô D)
    don     = Order !IsCancelled theo OrderId, kèm OrderLine
    ngayCu  = ngày fact hiện có, tra theo (Nguon, SourceLineId)          // UNIQUE sẵn có
    mỗi đơn: kq = XepNgayGhiNhan.Tinh(...)
        GiuNguyen    ⇒ không ghi, đếm để log Information theo ô
        BiKyChotChan ⇒ ném 0011
        còn lại      ⇒ xếp đơn vào ô kq.Ngay; kq.Ngay ∉ S ⇒ vào hangDoi
        ngayCu mở và ngayCu ∉ S ⇒ vào hangDoi
mỗi ô của S: ChanNeuDaChot                                               // hàng rào cuối
tính DongTongHopNgay + giá vốn + phí từng ô
ô nào giống hệt bản đang lưu ⇒ bỏ qua, không xoá không chèn
xoá fact + ô gộp của các ô còn lại, ngày tăng dần;  chèn, ngày tăng dần
```

- **Tách hai nguồn:** mọi `DELETE` thêm `&& x.Nguon == nguon`. As-built xoá cả ngày; giữ nguyên thì tính lại ô `DonHang` sẽ xoá mất doanh thu `BanLe` của ngày đó. Test `TC16` (`RepBatBienTests.cs:226-269`) đòi lệnh xoá nằm trong `TongHopBaoCaoService.cs` và cùng dòng với `BusinessDate ==`.
- S hội tụ vì chỉ lan trong tập ngày của fact hiện có và ngày mốc giao/xác nhận. Quá 366 ô ⇒ `Reports:0003`, chia khoảng nhỏ hơn.
- Ngày fact của một đơn: mọi dòng của đơn ở cùng ngày. Gặp hai ngày khác nhau (dữ liệu hỏng) ⇒ cả hai vào S; nếu một ngày `DaChot` thì nhánh 1.
- "Ô giống hệt" so tập dòng fact (kể cả giá vốn) + dòng gộp + ba cột phí; ô phí `NULL` luôn coi là khác. Nhờ vậy lookback không ghi lại 3 ngày dữ liệu mỗi 15 phút và `RepRunLog` chỉ có dòng khi số thật sự đổi (`D-271`).
- `ChungTuBanHangNguon.NgayKinhDoanh`/`XayRaLucUtc` của đơn nhận từ ngoài: `AnhXaNguonBanHang.TuDonHang` (`AnhXaNguonBanHang.cs:68-85`) thêm hai tham số bắt buộc thay cho `CreationTime`.
- `KetQuaTongHopDto.TuNgay/DenNgay` = ngày nhỏ nhất/lớn nhất đã ghi, để `RepRunLog` phủ đủ ô ngoài khoảng.
- **Đối chiếu và chốt kỳ:** `TinhNgayNguonAsync(D)` phải dùng **cùng** bộ nạp trên, đơn `GiuNguyen` tại D được tính vào D. Hai cài đặt khác nhau ⇒ mọi kỳ cũ báo lệch giả và không chốt được (`0014`).

### 5.5 Chụp giá vốn (`D-566`)

- Gọi `GetApprovedCostManyAsync` một lần cho cả lượt, đầu vào là các cặp `(Sku, BusinessDate)` phân biệt; ghép kết quả theo **thứ tự** đầu vào.
- Chép nguyên `AmountValue` khi `CurrencyCode` bằng VND (không phân biệt hoa thường). Khác VND hoặc trống ⇒ `NULL` + `CostMissing`, một `Warning` gom theo ngày.
- **Giữ số đã chụp:** fact cũ của cùng `SourceLineId` có `CostMissing = false` và cùng `BusinessDate` ⇒ dùng lại `CostUnitAmount` cũ, không tra lại. Thiếu bước này, xoá–chèn ở lookback sẽ thay giá vốn cũ bằng giá mới và làm TC-25/TC-36 đỏ. Dòng đang `CostMissing` thì tra lại, nên giá vốn duyệt muộn vẫn vào được khi kỳ còn mở.
- Áp cho cả `BanLe` và `DonHang`.

### 5.6 Phí (`D-570` (3))

`ChannelFeeAmount` = Σ `Order.ChannelFeeAmount` (`Order.cs:173`), `ShippingFeeActualAmount` = Σ `Order.ShippingFeeActual` (`Order.cs:133`), chỉ cộng đơn có giá trị; `SettlementPendingCount` = số đơn có `ChannelFeeAmount`.
Nguồn là `numeric(18,4)`, cột gộp `numeric(18,2)`: làm tròn một lần ở tổng ô, `AwayFromZero`, cùng khuôn `TongHopDoanhThu.cs:182-197`. Ô `BanLe` ghi `0/0/0`. Job mới không bao giờ ghi `NULL`.

---

## 6. Hợp đồng

### 6.1 Danh sách

| Hợp đồng | Chủ → bên gọi | Loại | Phá vỡ? |
|---|---|---|---|
| `IDeliveredShipmentReader` + 3 DTO | ShippingHub → Reporting | mới | không |
| `ICostPriceLookup` | Pricing → Reporting | dùng nguyên | không |
| `ICongKyChot` | nội bộ Reporting (`REP-002`, `REP-003`) | mới | không |
| `IReportAppService.GetGrossMarginAsync`, `GetDataQualityAsync` | Reporting → Web Admin qua `ReportsController` | thêm method | không |
| `BaoCaoDoanhThuDto.AsOfUtc` (`DateTime?`) | Reporting → Web Admin | thêm trường nullable | không |

### 6.2 Hàm thuần lãi gộp

`eCommerce.Reporting.Domain/BaoCao/TinhLaiGop.cs`, không DI, không DB, không số hạng thuế:

```csharp
public readonly record struct NhomGiaVon(decimal SoLuong, decimal? DonGiaVon, int SoDong);   // SoDong = số dòng fact giống hệt

public static class TinhLaiGop
{
    public static Money GiaVonDong(decimal soLuong, decimal donGiaVon, IRoundingPolicy lamTron);      // làm tròn MỘT lần
    public static Money? GiaVon(IEnumerable<NhomGiaVon> nhom, IRoundingPolicy lamTron);                // null khi có dòng thiếu
    public static Money? LaiGop(Money doanhThu, Money? giaVon, Money? phiSan, Money? phiShip);         // chỉ phép trừ
    public static decimal? DonGiaVonKy(IReadOnlyList<DongGiaVonKy> dong, out bool tongSoLuongBangKhong); // D-569, chỉ khi AQ5 = giữ bảng
}
```

Chính sách làm tròn: `RoundHalfAwayFromZeroPolicy` (`shared/eCommerce.Kernel/Money/RoundingPolicy.cs:25`), tham số hoá để test. Không đọc setting làm tròn của Pricing vì nằm ở `Pricing.Domain`.

### 6.3 Lỗi DI của adapter giá vốn — **đúng là lỗi**

ABP chỉ tự gắn interface khi tên lớp **kết thúc** bằng tên interface bỏ chữ `I`. `CostPriceLookupAdapter` không kết thúc bằng `CostPriceLookup` (`modules/Pricing/eCommerce.Pricing.Application/CostPriceLookupAdapter.cs:15`),
`CostFeedLookupAdapter` cũng vậy (`modules/Inventory/eCommerce.Inventory.Application/CostFeedLookupAdapter.cs:26`). Không lớp nào có `[ExposeServices]`, không có đăng ký tay (`Grep` toàn repo).
Cùng bẫy đã đo được `HTTP 500` ở `XuLyKetQuaCongService.cs:38-54`. Phiên này **không** dựng Host để đo lại, kết luận từ code + tiền lệ đó.

Hệ quả nếu không sửa: `TongHopBaoCaoService` không dựng được ⇒ mọi job và **mọi** endpoint báo cáo `500`, kể cả doanh thu đang chạy.

Sửa: thêm `[ExposeServices(typeof(ICostPriceLookup))]` và `[ExposeServices(typeof(ICostFeedLookup))]`, không đổi tên lớp.
Test: resolve `ICostPriceLookup`, `ICostFeedLookup`, `IDeliveredShipmentReader`, `ICongKyChot`, `TongHopBaoCaoService` từ container Host thật (fixture `LoyaltyHostFixture` đang dùng ở `test/eCommerce.IntegrationTests/ShippingHubD532HostTests.cs:36`).
Sửa kèm câu "ABP tự đăng ký" ở `docs/features/pricing/PRC-001-arch.md:239-241`. Sửa trong `WP-32` hay PR riêng: `REP-002-AQ6`.

### 6.4 API đọc

| Endpoint | Method app service | Quyền |
|---|---|---|
| `GET /api/v1/reports/gross-margin` | `GetGrossMarginAsync(GrossMarginInput)` → `GrossMarginReportDto` | `Reports` + `Reports.GrossMargin` |
| `GET /api/v1/reports/data-quality` | `GetDataQualityAsync(DataQualityInput)` → `DataQualityReportDto { CostMissingCount, TaxSnapshotMissingCount, SettlementPendingCount }` | `Reports` |

```csharp
public class GrossMarginInput
{
    public DateOnly? TuNgay { get; set; }  public DateOnly? DenNgay { get; set; }   // luật khoảng = GetDoanhThuAsync (0002/0003)
    public NguonBaoCao? Nguon { get; set; }  public bool TheoThang { get; set; }
    public string? Sku { get; set; }
    public bool BatBuocCoGiaVon { get; set; }                                       // mặc định false; true + thiếu ⇒ Reports:0018
    public int SkipCount { get; set; }  public int MaxResultCount { get; set; } = 100;   // 1..500, chỉ cho HangSku
}
```

- DTO theo SRS §6.1, thêm `TongSoSku`. `HangSku` xếp `LineAmountTotal` giảm dần rồi `Sku`; `CauNoi` tính trên **toàn bộ** SKU, không phải trang đang xem. `BatBuocCoGiaVon` và phân trang: `REP-002-AQ7`.
- Đọc fact bằng `GROUP BY BusinessDate, Nguon, Sku, Quantity, CostUnitAmount, CostMissing` + `COUNT(*)`, `SUM(LineAmount)`. Các dòng cùng `(Quantity, CostUnitAmount)` làm tròn ra cùng số, nên `COUNT × GiaVonDong(...)` bằng Σ từng dòng mà không kéo cả triệu dòng về app.
- Năm cờ tính theo `D-570`/`D-571` từ ô `RptAggDailySales` + kỳ `DaChot`. Đường đọc không giành khoá §4.
- `TaxSnapshotMissingCount` = số fact `DonHang` có `VatPercent` trống.
- Không đọc `Order` ở cả hai method (BR-001). `TC02` quét đúng tệp `ReportAppService.cs` (`RepBatBienTests.cs:57`).
- Mã lỗi: thêm `ThieuGiaVon = eCommerce:Reports:0018` (mã cuối hiện có là `0017`, `ReportingErrorCodes.cs:66`), map `409` cạnh khối `eCommerceHttpApiHostModule.cs:441-458`. `0019`/`0020` không cấp ở WP này vì chưa có đường ném.
- Hai test đếm route phải sửa cùng lát: `RepBatBienTests.cs:176` (9 → 11 `GET`) và danh sách route ở `Wp08BaoCaoTests.cs:430-469` (15 → 17).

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
| `RptAggDailySales` | `ChannelFeeAmount numeric(18,2) NULL`, `ShippingFeeActualAmount numeric(18,2) NULL`, `SettlementPendingCount integer NULL`; CHECK `CK_RptAggDailySales_Phi_CungCo`: ba cột cùng `NULL` hoặc cùng có |

- EF sinh `defaultValue: false` cho `CostMissing`; `be` sửa thành `true` **trong migration** và giữ thứ tự `AddColumn` trước `AddCheckConstraint` (SRS §5.2.2, TC-78). Không đặt `HasDefaultValue(true)` trơn ở model.
- CHECK mới ghi lý do vào `test/eCommerce.Tests/Data/RangBuocChuaAnhXa.txt`, không thì `RangBuocDbChuaAnhXaTests` đỏ.
- 0 index mới: tra fact theo `(TenantId, Nguon, SourceLineId)` và `(TenantId, BusinessDate, Nguon)` đã có.
- **Lùi:** triển khai lại code cũ. Code cũ không ghi hai cột mới của fact ⇒ DB điền `CostMissing = true`, cột phí `NULL`: đúng nghĩa "tổng hợp trước khi có lãi gộp". Vì vậy **giữ `DEFAULT true` ở DB**.

### 7.3 Migration 3 — `RptGrossMarginSnapshot` (lát 2f, chỉ khi `REP-002-AQ5` = giữ bảng)

SRS không nêu ai ghi, ghi lúc nào, `PeriodFrom/PeriodTo` là kỳ nào, và không endpoint nào đọc bảng. Thiết kế đủ để bảng có nghĩa:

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

1. `SHP-002` được người ký lại → migration 1 → migration 2 → (migration 3).
2. `DbMigrator` bản mới chạy trước Host: áp schema và cấp `Reports.GrossMargin` cho role `admin`.
3. Triển khai Host. Lượt job đầu ghi lại các ô `DonHang` bị chạm.
4. Runbook (`W32-5`): chạy **một** lượt rebuild `DoanhThu` cho khoảng mở có fact `DonHang` cũ, **trước** khi chốt kỳ kế tiếp. Chưa chạy thì đối chiếu báo lệch và chốt kỳ bị `0014` (fail-closed).

Backfill SQL: không có. Contract: không có.

---

## 8. Phân quyền (`D-568`)

| Việc | Chỗ |
|---|---|
| Hằng `Reports.GrossMargin = Default + ".GrossMargin"` | `src/eCommerce.Domain.Shared/eCommerceConsts.cs:344-366` |
| `reports.AddChild(...)` | `src/eCommerce.Application.Contracts/Permissions/eCommercePermissionDefinitionProvider.cs:219-222` |
| `[Authorize(...GrossMargin)]` ở method | `ReportAppService.GetGrossMarginAsync` **và** action của `ReportsController` (class đã có `Reports.Default`, ABP cộng cả hai) |
| Cấp mặc định | Chỉ role `admin` tenant, qua `DbMigrator` như bốn quyền `D-270` |
| Không lộ giá vốn | DTO của method chỉ cần `Reports` không có trường `Cost*Amount`/`CostUnitAmount`/`GrossMargin*` (TC-54); `DataQualityReportDto` chỉ mang số đếm |

`IDeliveredShipmentReader` và `ICostPriceLookup` không có quyền riêng: gọi trong tiến trình, không thành endpoint.

---

## 9. Lát thi công

Mỗi lát dừng ở điểm xanh: `dotnet build eCommerce.slnx --no-incremental`, `dotnet test test/eCommerce.Tests`, `pwsh -File tools/kiem-tat-ca.ps1`. Lát có migration chạy thêm **toàn bộ** `test/eCommerce.IntegrationTests`. Số dòng là ước lượng, chưa kể migration.

### 9.1 `W32-2` — BE

| Lát | Nội dung | Test bắt buộc | ~Dòng |
|---|---|---|---|
| **2a** ShippingHub | §3 toàn bộ, migration 1, `Warning` ở `ShipmentReconciler` | TC-42 ①②③④⑧ phần domain; reader: hai cách khớp cửa sổ, `NULL` rơi về `ConfirmedAtUtc`, keyset, 2 tenant, đơn `Returned` vắng mặt; CHECK chặn mốc > `ConfirmedAtUtc`; tên 2 index đích danh | 450 |
| **2b** Cổng kỳ + DI | §4; `[ExposeServices]` cho hai adapter; hai `ProjectReference` + test R2/R3 | Chen giữa (hai giao dịch thật, rào `TaskCompletionSource`): lượt ghi qua cổng rồi giữ mở, `ClosePeriodAsync` chờ hoặc `Lock:0001`, số kỳ = số lúc băm; chiều ngược lại ⇒ `0011`; UoW không transactional ⇒ ném; mở kỳ đọc lại dưới khoá; resolve 5 kiểu ở §6.3 từ Host | 450 |
| **2c** Schema + giá vốn + phí | Migration 2, entity, §5.5, §5.6, `TinhLaiGop` phần giá vốn; nguồn `DonHang` **vẫn** theo `CreationTime` | TC-16, 45, 46, 47, 48, 49, 63, 72, 75, 77, 78; giữ giá đã chụp khi ghi lại (TC-25/TC-36) | 550 |
| **2d1** Hàm thuần xếp ngày + bộ nạp | §5.1, vòng lặp S dưới dạng hàm nhận bộ nạp, tách nguồn khi xoá, "ô giống hệt" | Bảng 4 nhánh; hội tụ; ca A, ca B của TC-42 ⑪ trên bộ nạp giả; `BanLe` không mất khi chỉ tính lại `DonHang` | 450 |
| **2d2** Chuyển nguồn | Nối 2d1 vào `ChayAsync`/`ChayKhoangAsync`/`TinhNgayNguonAsync`; lookback; cờ của AQ8 nếu chọn (b); sửa test as-built theo `CreationTime` | TC-42 đủ 11 ca trên PostgreSQL thật; TC-44, 74; rebuild song song với job ⇒ không `23505`; chốt kỳ sau rebuild ⇒ 0 lệch; kỳ `DaChot` cũ đối chiếu ⇒ 0 lệch giả | 550 |
| **2e** API đọc + quyền | §6.4, §8, `pnpm gen:api`, `tools/kiem-openapi-drift.ps1` | TC-02, 38, 39, 50–55, 68–71, 73, 76, 79; `COUNT × làm tròn` = Σ từng dòng; phân trang không đổi `CauNoi` | 550 |
| **2f** Bảng kỳ | §7.3, **chỉ** khi AQ5 = giữ | TC-22, 37, 56–62, 64, 65; `EXCLUDE`: có mặt · chồng ⇒ `23P01` · liền kề nhận · `TenantId` trống vẫn chặn; chốt → mở → chốt lại khoảng khác | 450 |
| **2g** Nhịp + độ tươi | Setting `Reporting.NhipJobPhut` (5), `Reporting.StaleSeconds` (900), `AsOfUtc`; **chỉ** khi AQ4 = làm | TC-35, 43 | 250 |

Thứ tự: 2a và 2b độc lập; 2c sau 2b; 2d1 → 2d2 sau 2a + 2c; 2e sau 2c; 2f, 2g cuối. Các lát **không chạm `SHP-002`** là 2b, 2c, 2e, 2g, nhưng `D-610` khoá cả `W32-2` tới khi có chữ ký.

### 9.2 `W32-3` — FE

| Việc | Chi tiết |
|---|---|
| Trang | Thêm vùng lãi gộp vào `apps/admin-web/app/[business]/report/revenue/page.tsx`, không thêm route |
| Tải dữ liệu | Gọi `gross-margin` **chỉ** khi người dùng có quyền; lỗi của vùng này không làm hỏng vùng doanh thu |
| Hiển thị | Tổng kỳ, điểm, bảng SKU có phân trang, cầu nối. `null` ⇒ `—`, không bao giờ `0` |
| Nhãn | Bốn nhãn của SRS §10 theo cờ; hàng SKU ghi rõ *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*; kỳ `DaChot` không có nút tổng hợp lại |
| CSV | Bỏ cột lãi gộp khi `costMissing` (TC-17) |
| Hợp đồng | Kiểu từ `schema.d.ts` do 2e sinh; không khai tay |
| Test | Có/không quyền; đủ năm cờ; `null` không thành `0`; ca kỳ chốt của TC-79; ảnh so sánh không phụ thuộc ngày hiện tại |

---

## 10. Rủi ro

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| K1 | **Doanh thu `DonHang` về 0 ở mọi môi trường.** Ngoài lớp giả trong test, chưa lớp nào cài `IShippingCarrierStatusReader`, nên không vận đơn nào được đối soát xác nhận `Delivered` ⇒ không đơn nào đủ điều kiện | AQ8 (cờ bật); AQ3; job log `Warning` số đơn `FulfillmentStatus = Delivered` không có vận đơn đã xác nhận trong lookback; ghi vào hướng dẫn phát hành |
| K2 | `BanLe` hôm nay đứng ở lượt chạy đầu tiên của ngày: mốc ghi = hôm nay, lượt sau `tu = mốc + 1 > den` ⇒ rỗng (`KhoangTongHop.cs:64-72`). Hoá đơn phát sinh sau đó không vào báo cáo cho tới khi chạy tay | Lỗi có sẵn từ `WP-08`; AQ4 |
| K3 | Lỗi DI làm hỏng cả báo cáo doanh thu | §6.3, test resolve ở 2b, trước mọi lát tiêm port |
| K4 | Một fact hỏng chặn cả lượt (một UoW) | Giữ fail-closed; `RepRunLog` `Failed` + log lỗi đã có |
| K5 | Test as-built dựng đơn không vận đơn sẽ đỏ ở 2d2 | Sửa dữ liệu dựng (thêm vận đơn giả), không nới khẳng định |
| K6 | Ô ngoài khoảng rebuild cũng bị ghi | Log danh sách ô; `RowsWritten` đếm đủ |

**Đường lùi chung:** triển khai lại bản trước + rebuild `DoanhThu` khoảng mở. Cột và index mới để nguyên, vô hại. Kỳ `DaChot` không bị đụng ở cả hai chiều.

---

## 11. Thay đổi cần sửa ở `SHP-002`

Sửa tài liệu đã duyệt nên **người ký lại** (`D-610`), `W32-2` không bắt đầu trước đó. Phần dưới để vai BA chép nguyên văn vào [`shp-002`](../shipping/shp-002-webhook-trang-thai-van-don.md).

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

**S9 — §14.1, thêm hai ca (mã lớn nhất hiện có là `TC-57`):**

> | **TC-58** | Ghi mốc giao (`D-567`) | Unit (domain) | (a) đối soát `Delivered` mốc hãng trước lúc nhận; (b) mốc hãng trống; (c) mốc hãng ở tương lai; (d) mốc < `CreatedAtUtc`; (e) `Returned`; (f) webhook `Delivered`; (g) `ConfirmFromReconciliation(Delivered)` | (a) = mốc hãng; (b)(c)(g) = `ConfirmedAtUtc`; (d) `NULL` + 1 `Warning` ở reconciler; (e)(f) `NULL`; mọi ca `ShipmentDeliveredEto.DeliveredAtUtc = ConfirmedAtUtc` | §8.1 #13 |
> | **TC-59** | Cổng đọc mốc giao + CHECK | **Integration** | vận đơn khớp cửa sổ theo mốc giao, theo xác nhận, theo cả hai; dòng `NULL`; `Returned`; hai tenant; hai trang; SQL thô mốc > `ConfirmedAtUtc` | mỗi vận đơn đúng một lần; `NULL` trả `ConfirmedAtUtc`; `Returned` và tenant khác vắng mặt; SQL thô ⇒ `23514` | §7.4, §8.1 #13 |

**S10 — §15.4:** một dòng lịch sử `v0.4.20`.

**`SHP-002-arch.md`** (BA hoặc ARCH sửa cùng lượt, không đổi thiết kế cũ): §4 câu "`ShpShipments` 0 đổi" thêm "(đúng cho WP-21; `WP-32` thêm `ProviderDeliveredAtUtc`, xem `REP-002-arch.md` §3 và §7.1)"; §5.6 sau "`ConfirmedAtUtc = nowUtc`" thêm "`ProviderDeliveredAtUtc = mocSuKien` khi `Delivered` (`WP-32`)".

---

## 12. docDeviation — SRS `rep-002` lệch code hoặc thiếu

Không cái nào được sửa ở đây. BA sửa trước `W32-2`; dòng có dấu (ký) đổi nội dung đã ký nên cần người.

| # | Chỗ SRS | Lệch |
|---|---|---|
| V1 | BR-017 (:755), §4.2 | Đòi `FulfillmentStatus = Delivered`, nhưng Sales chưa có consumer `ShipmentDeliveredEto`; trục này chỉ đổi bằng tay (`OrderStatusAppService.cs:59-88`). `SHP-002` :752 mô tả consumer đó như đã có. (ký, AQ2) |
| V2 | §4.2, BR-017, TC-42 | `D-577` (3)(7) giao BA ghi luật so `ClosedAtUtc`; SRS chưa ghi và đã được ký sau `D-577`. (AQ1) |
| V3 | §4.2, §8.2, §12 | Chưa trỏ `D-572` (3): khoá shared trước cổng, exclusive trước băm, khoá ghi `DonHang`. Thêm ca ⑫ vào TC-42: chốt kỳ chen giữa cổng và commit. |
| V4 | §4.2 | Chưa nói phải tách xoá theo nguồn; as-built xoá cả ngày. |
| V5 | §4.2 | Chưa xử lý "ô đích `DaChot`" của fact cũ (DOCREV P3 #2) ⇒ ghi: ném `0011`, cấm xoá rồi không chèn. |
| V6 | §7.2, §14.4 | Ghi port giá vốn "đã có"; trong Host nó chưa resolve được (§6.3). |
| V7 | §6.1 `BatBuocCoGiaVon = true` | Trái §12, TC-73, TC-79 (xem thì `200` + `null`). (AQ7) |
| V8 | §6.1, §6.2 | `GetDataQualityAsync` không có route; `HangSku` không phân trang; tổng route thành 17. (AQ7) |
| V9 | §5.2.4 | Bảng kỳ không có bên ghi, bên đọc, định nghĩa kỳ; `EXCLUDE` thiếu `COALESCE` và `CostingMethod`; "ca đối chứng `Status`" không áp được vì bảng không có cột đó. (ký, AQ5) |
| V10 | §5.2.2 | Chưa nói ghi lại ô có giữ giá đã chụp không; §5.5 chọn giữ theo TC-25/TC-36. |
| V11 | BR-018, TC-44 | "Lượt kế tiếp không sửa D" chỉ còn đúng khi D cũ hơn lookback. |
| V12 | §0, §4.2 | Job chỉ chạy `mốc + 1` nên số `BanLe` trong ngày đứng yên (K2); SRS không nêu. (AQ4) |
| V13 | §6.3 (:659) · §12 (:866), §15.2 (:1093) | DOCREV P3 #4 và #5 chưa sửa. |
| V14 | §9, §13 | `warnings[]` không có trong DTO: FE dựng nhãn từ cờ. |
| V15 | Số dòng trích | `Order.cs:167` nay là `:173`, `:127` nay là `:133`; `eCommerceDbContext.cs:307-328` nay là `:313-334`; `Shipment.cs:298` nay là `:302`. |

---

## 13. Câu hỏi mở

| Mã | Câu hỏi | Phương án | Khuyến nghị | Ai |
|---|---|---|---|---|
| **REP-002-AQ1** | Luật xếp ngày khi ngày giao thuộc kỳ `DaChot`: theo SRS đã ký hay `D-577` (3)(4)? | (a) SRS: tra fact hiện có, không có thì dời sang ngày xác nhận, cả hai chốt ⇒ `0011` · (b) `D-577`: so `ConfirmedAtUtc` với `ClosedAtUtc`, sớm hơn thì bỏ qua + log | **(a)**. `D-577` cần luật đó vì `REP-003` không có fact từng dòng; `REP-002` có nên đã tất định. (b) bỏ hẳn doanh thu khi vận đơn xác nhận trước lúc chốt mà chưa vào fact. `REP-003` nên lấy ngày từ `RptFactSalesLines` để hai báo cáo cùng ngày. | DEC (làm rõ `D-577` (7)) |
| **REP-002-AQ2** | Có đòi `Order.FulfillmentStatus = Delivered` không? | (a) chỉ vận đơn `Delivered` đã đối soát + đơn chưa huỷ · (b) đòi cả hai | **(a)**. Trục đơn đổi bằng tay: nhân viên bấm muộn thì doanh thu dời kỳ hoặc gặp `0011`, quên bấm thì mất doanh thu mà không báo lỗi. `D-114` P4 và `D-567` đều nói theo sự kiện giao của hãng. | người + kế toán (đổi chữ BR-017) |
| **REP-002-AQ3** | Đơn không có vận đơn (lấy tại quầy, tự giao) ghi doanh thu thế nào? | (a) không ghi, đúng BR-017, log số đơn bị bỏ · (b) ghi theo ngày chuyển `Delivered` bằng tay | **(a)** cho `WP-32`, **quyết lại trước release**: `D-114` P4 chỉ nói đơn giao vận, còn as-built đang tính các đơn này. (b) là nguồn ghi nhận mới, cần kế toán định mốc. | người + kế toán |
| **REP-002-AQ4** | Đưa `D-172` (lookback cho `BanLe`, nhịp 5 phút, `AsOfUtc`) vào `WP-32`? | (a) cả ba, lát 2g · (b) chỉ lookback `BanLe` trong 2d2 · (c) không | **(a)**. `D-273` ⑤ đặt hạn đúng là "WP kế tiếp chạm Reporting"; SRS đã có TC-35, TC-43. Tối thiểu phải (b): không có nó thì số bán lẻ trong ngày sai. | DEC |
| **REP-002-AQ5** | Có dựng `RptGrossMarginSnapshot` ở `WP-32`? | (a) hoãn tới khi có bên đọc · (b) dựng, ghi lúc chốt kỳ (§7.3) | **(a)**. Không endpoint nào đọc; fact của kỳ chốt đã bất biến nên tính lại ra cùng số; thêm sau là additive. Hoãn thì TC-22, 37, 56–62, 64, 65 chuyển sang WP có bên đọc. | người (bỏ bảng khỏi phạm vi đã ký) |
| **REP-002-AQ6** | Sửa DI hai adapter giá vốn ở đâu? | (a) lát 2b của `WP-32` · (b) PR riêng từ `main` (`handover-n310.md` §5 #1) | **(a)** nếu PR riêng chưa có lúc 2b bắt đầu; đã có thì 2b chỉ thêm test resolve. Không được để sau 2c. | người (đã hỏi ở N310) |
| **REP-002-AQ7** | `BatBuocCoGiaVon` mặc định và phân trang `HangSku`? | (a) mặc định `false`, `true` ⇒ `0018`; phân trang 100/500 · (b) bỏ tham số, để `ACC-001` lo · (c) giữ `true` như §6.1 | **(a)**. (c) làm màn hình `409` mỗi khi thiếu một giá vốn, trái §12. | DEC |
| **REP-002-AQ8** | Bật nguồn `DonHang` mới lúc nào, khi chưa hãng nào có bộ đọc trạng thái thật (K1)? | (a) bật ngay khi triển khai, doanh thu đơn = 0 tới khi nối hãng · (b) cờ triển khai `Reporting:DonHangTheoMocGiao` (toàn hệ thống, không theo tenant): tắt ⇒ bộ nạp cũ theo `CreationTime`, bật ⇒ §5; đổi cờ kèm một lượt rebuild khoảng mở | **(b)**, bật ở dev/test, mặc định tắt ở production tới khi nối hãng đầu tiên. Không phải cấu hình nghiệp vụ mà `D-567` ② (e) đã loại, vì cờ gỡ bỏ sau khi bật. Cờ cũng là đường lùi nhanh của 2d2. | người + kế toán |

Phần không phụ thuộc câu nào: 2a (chờ chữ ký `SHP-002`), 2b, 2c. AQ1 và AQ2 phải có trước 2d1; AQ8 trước 2d2; AQ7 trước 2e.

---

## 14. Tự kiểm

- [x] Mỗi bảng có module chủ; mỗi hợp đồng có bên gọi thật; không module nguồn nào tham chiếu Reporting.
- [x] Mỗi thay đổi schema có migration expand-only và đường lùi; index unique mới chỉ ở §7.3, có `NULLS NOT DISTINCT`.
- [x] Mỗi lát có test và điểm xanh; lát ≤ 600 dòng.
- [x] Đã đo: `lock_timeout` áp cho advisory lock trên PostgreSQL 17.12.
- [ ] Chưa đo: resolve port trong Host (§6.3), kế hoạch truy vấn của hai index mới, thời gian job với 100.000 dòng (TC-66).

## 15. Lịch sử

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| v0.1 | 26/12/2026 | ARCH N311 (`W32-1`): bản đầu, 8 câu mở, 15 `docDeviation`, 8 lát BE |

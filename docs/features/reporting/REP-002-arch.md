# `REP-002` — Kiến trúc liên module: doanh thu theo mốc giao + lãi gộp (`WP-32`)

> **v0.2**, vai **ARCH**, phiên **N311**, chuỗi `gd3-3`, hàng `W32-1`, nhánh `feat/gd3-wp32-bao-cao-lai-gop`.
> Thiết kế phần **chưa có code** của [`rep-002`](./rep-002-bao-cao-doanh-thu-lai-gop.md) (gọi là **SRS**, v0.12 chờ ký lại; bản người + kế toán ký 22/12/2026 là v0.11,
> [biên bản](../../bien-ban-duyet-gd3-3-2026-12-22.md)). Không code, không sinh migration, không sửa SRS.
>
> **Quyết định nền:** `D-566`…`D-572`, `D-577`, `D-581`, `D-183`, `D-610`, `D-622`/`D-623`, `D-631`, `D-172`/`D-273`, `D-171`.
> **Trả lời câu mở của v0.1:** đã chốt `D-683`, `D-686`, `D-688`, `D-689`, `D-691`; còn chờ người `D-684`, `D-685`, `D-687`, `D-690` ([bản hỏi](../../inbox/REP-002-cho-nguoi-ky.md)). Trạng thái từng câu: §13.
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
7. Đọc lại 3 ngày, nhịp 5 phút, độ tươi và lặp tenant của job (§5.3, §5.7, `D-686`).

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
| R4 | Đọc `Order`/`OrderLine` qua `Sales.Domain` là ngoại lệ as-built của `WP-08` (SRS §7.2). `WP-32` dùng tiếp trong **đúng** `TongHopBaoCaoService` (gồm cả câu liệt kê tenant ở §5.7), không thêm repository module khác. |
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
| Job / `POST /aggregate` (`ChayAsync`) | Redis `report:tong-hop` (theo tenant từ lát 2g, §5.7) → `GiuDeGhiAsync` → `GiuDeGhiDonHangAsync` → lập S → cổng → ghi |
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

Đã chốt (`D-683`): `REP-002` **không** dùng luật so `ClosedAtUtc` của `D-577` (3)(4). Job, rebuild và đối chiếu gọi cùng hàm này. Đơn xác nhận trước lúc chốt mà chưa có fact ⇒ nhánh 3 hoặc 4, không bao giờ bỏ qua (TC-83).

### 5.2 Đơn đủ điều kiện

Đơn vào nguồn `DonHang` khi `IDeliveredShipmentReader` trả vận đơn của nó **và** `!Order.IsCancelled`.

| Điểm chờ người | Thiết kế ở đây theo khuyến nghị | Nếu người chọn khác |
|---|---|---|
| `D-684`: có đòi `FulfillmentStatus = Delivered` không | Không đòi. Mỗi lượt log một `Warning`: số đơn đã ghi doanh thu mà trục giao hàng chưa `Delivered` | Thêm cửa sổ quét theo `OrderStatusHistory` ở §5.3 và mốc "đủ điều kiện" mới; 2d1/2d2 lớn hơn |
| `D-685`: đơn không có vận đơn | 0 fact. Mỗi lượt log một `Warning`: số đơn chưa huỷ, `FulfillmentStatus = Delivered`, không có vận đơn đã xác nhận trong khoảng đọc lại | Thêm một bộ nạp và một lát sau 2d2, kèm luật dời ngày cho đơn bấm muộn |

### 5.3 Tập ngày của một lượt (`D-686`)

Hàm thuần trong `KhoangTongHop`, trả từng ngày kèm lý do *bắt buộc* hoặc *đọc lại*:

| Lượt | Tập ngày | Dùng từ lát |
|---|---|---|
| Tự động (`tu`, `den` trống) | từ `min(mốc + 1, hôm nay − (LookbackNgay − 1))` tới hôm nay, cho **cả** `BanLe` và `DonHang`; chưa có mốc ⇒ 30 ngày như as-built | `2c2`, trên bộ nạp cũ |
| Tự động, `DonHang` theo mốc giao | cùng cửa sổ đó, nhưng chỉ là **mầm**: ngày đích (§5.1) của vận đơn có `ConfirmedAtUtc` trong cửa sổ | 2d2 |
| Có `tu`/`den`, hoặc rebuild | đúng khoảng yêu cầu, mọi ngày là *bắt buộc* | as-built |

- Ngày *đọc lại* mà `DaChot` ⇒ bỏ khỏi tập, một log `Information` gom. Ngày *bắt buộc* mà `DaChot` ⇒ `0011` như as-built (TC-89).
- `LookbackNgay`: ABP Setting `Reporting.LookbackNgay`, mặc định 3; trống, sai hoặc < 1 ⇒ 3. Đọc trong ngữ cảnh tenant của lượt.
- Với `DonHang`, đọc lại là bắt buộc cả khi không có `D-686`, vì `ConfirmedAtUtc` gán trước commit (`D-577` (2)).
- Mốc: `GhiNhan` chạy ở **mọi** lượt thành công, kể cả lượt không ghi ô nào, nên `LastRunAtUtc` vẫn tiến. Ngoại lệ: lượt có `den` < hôm nay chỉ cập nhật ngày và số dòng, **không** đổi `LastRunAtUtc`; nếu không, backfill một ngày cũ làm báo cáo hôm nay trông như vừa tổng hợp (§6.4).
- UoW của lượt phải transactional (§4.2).

### 5.4 Bao đóng S và ghi

"Ô" = cặp `(BusinessDate, Nguon)`. Hai luật *tách nguồn khi xoá* và *ô giống hệt* có từ lát `2c2`; bao đóng S có từ 2d1.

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

- **Tách hai nguồn:** mọi `DELETE` thêm `&& x.Nguon == nguon`. As-built xoá cả ngày; giữ nguyên thì tính lại ô `DonHang` sẽ xoá mất doanh thu `BanLe` của ngày đó (TC-82). Test `TC16` (`RepBatBienTests.cs:226-269`) đòi lệnh xoá nằm trong `TongHopBaoCaoService.cs` và cùng dòng với `BusinessDate ==`.
- S hội tụ vì chỉ lan trong tập ngày của fact hiện có và ngày mốc giao/xác nhận. Quá 366 ô ⇒ `Reports:0003`, chia khoảng nhỏ hơn.
- Ngày fact của một đơn: mọi dòng của đơn ở cùng ngày. Gặp hai ngày khác nhau (dữ liệu hỏng) ⇒ cả hai vào S; nếu một ngày `DaChot` thì nhánh 1.
- "Ô giống hệt" so tập dòng fact (kể cả giá vốn) + dòng gộp + các cột phí; ô phí `NULL` luôn coi là khác. Nhờ vậy lookback không ghi lại 3 ngày dữ liệu mỗi 5 phút và `RepRunLog` chỉ có dòng khi số thật sự đổi (`D-271`).
- `ChungTuBanHangNguon.NgayKinhDoanh`/`XayRaLucUtc` của đơn nhận từ ngoài: `AnhXaNguonBanHang.TuDonHang` (`AnhXaNguonBanHang.cs:68-85`) thêm hai tham số bắt buộc thay cho `CreationTime`.
- `KetQuaTongHopDto.TuNgay/DenNgay` = ngày nhỏ nhất/lớn nhất đã ghi, để `RepRunLog` phủ đủ ô ngoài khoảng.
- **Đối chiếu và chốt kỳ:** `TinhNgayNguonAsync(D)` phải dùng **cùng** bộ nạp trên, đơn `GiuNguyen` tại D được tính vào D. Hai cài đặt khác nhau ⇒ mọi kỳ cũ báo lệch giả và không chốt được (`0014`).

### 5.5 Chụp giá vốn (`D-566`)

- Gọi `GetApprovedCostManyAsync` một lần cho cả lượt, đầu vào là các cặp `(Sku, BusinessDate)` phân biệt; ghép kết quả theo **thứ tự** đầu vào.
- Chép nguyên `AmountValue` khi `CurrencyCode` bằng VND (không phân biệt hoa thường). Khác VND hoặc trống ⇒ `NULL` + `CostMissing`, một `Warning` gom theo ngày.
- **Giữ số đã chụp:** fact cũ của cùng `SourceLineId` có `CostMissing = false` và cùng `BusinessDate` ⇒ dùng lại `CostUnitAmount` cũ, không tra lại. Thiếu bước này, xoá–chèn ở lookback sẽ thay giá vốn cũ bằng giá mới và làm TC-25/TC-36 đỏ. Dòng đang `CostMissing` thì tra lại, nên giá vốn duyệt muộn vẫn vào được khi kỳ còn mở.
- Áp cho cả `BanLe` và `DonHang`.

### 5.6 Phí (`D-570` (3), `D-691`)

`ChannelFeeAmount` = Σ `Order.ChannelFeeAmount` (`Order.cs:173`), `ShippingFeeActualAmount` = Σ `Order.ShippingFeeActual` (`Order.cs:133`), chỉ cộng đơn có giá trị; `SettlementPendingCount` = số đơn có `ChannelFeeAmount`.
Nguồn là `numeric(18,4)`, cột gộp `numeric(18,2)`: `Math.Round(Σ, 2, AwayFromZero)` **một lần** ở tổng ô, trong hàm thuần `TongHopDoanhThu` (khuôn `TongHopDoanhThu.cs:182-197`), không để PostgreSQL tự ép kiểu, không dùng `IRoundingPolicy` (`D-691`). `SettlementPendingCount` đếm theo phí khác `NULL` ở đơn, không theo số sau làm tròn. Tầng đọc không làm tròn lại.
Ô `BanLe` ghi `0/0/0`. Job mới không bao giờ ghi `NULL`.

**Hôm nay cả hai cột trên đơn chưa có code sản xuất nào ghi** ⇒ mọi tổng phí bằng 0: §10 K7, `REP-002-AQ10`.

### 5.7 Lặp tenant của `ReportingAggregationWorker` (lát 2g, `D-686` (3))

Hiện trạng: worker chạy một lượt ở ngữ cảnh host (`ReportingAggregationWorker.cs:54-111`), nên chỉ tổng hợp dữ liệu có `TenantId` trống. Đơn sàn mang `TenantId` của shop (`MarketplaceOrderFactory.cs:85`) không vào báo cáo.
Trong `src/**` chưa có `AbpMultiTenancyOptions` hay `UseMultiTenancy`, tức là HTTP luôn ở host; vòng lặp chỉ đổi số người dùng nhìn thấy khi bật đa tenant. Làm ngay vì Setting theo tenant không có nghĩa nếu thiếu nó.

| Điểm | Chốt |
|---|---|
| Danh sách tenant | `TongHopBaoCaoService.LietKeTenantAsync()`: UoW đọc riêng, `IDataFilter.Disable<IMultiTenant>()`, `SELECT DISTINCT "TenantId"` trên `RptWatermarks`, hoá đơn bán lẻ, đơn hàng, tồn kho; hợp lại, **luôn** thêm host (`null`). Khuôn `LoyaltyJobGate.LietKeTenantAsync`. Repo không có danh mục tenant (0 tham chiếu `ITenantRepository`). UoW này đóng trước khi đổi tenant. |
| Thứ tự | Host trước, rồi `TenantId` tăng dần; tuần tự, không song song |
| Một tenant | Scope DI mới → `ICurrentTenant.Change(id)` **trước** khi mở UoW (khuôn `ReportRebuildWorker.cs:99-100`) → UoW transactional → `ChayAsync` → ghi `RepRunLog` → commit |
| Lỗi | Bắt theo từng tenant: khoá bận ⇒ `Warning`; lỗi khác ⇒ `Error` + một dòng `RepRunLog` `Failed` trong ngữ cảnh **của tenant đó**; tenant kế tiếp vẫn chạy. Lỗi khi liệt kê ⇒ `Error`, bỏ nhịp |
| Khoá Redis | `ReportingLockKeys.TongHop(Guid? tenantId)`: host giữ nguyên chuỗi `report:tong-hop`, tenant là `report:tong-hop:{tenantId}`. Khoá toàn cục như hôm nay thì `POST /aggregate` của tenant A nhận `409` chỉ vì job đang chạy cho tenant B. Hai phiên bản Host chạy lẫn lúc triển khai vẫn an toàn nhờ khoá DB §4 |
| Setting theo tenant | `Reporting.LookbackNgay`, `Reporting.StaleSeconds`: bốn provider như `ShippingHubSettingDefinitionProvider.cs:15-21`, đọc sau `Change` |
| Setting toàn hệ thống | `Reporting.NhipJobPhut`: một timer cho mọi tenant ⇒ khai **không** có `TenantSettingValueProvider`; đọc ở ngữ cảnh host cuối mỗi nhịp rồi gán `Timer.Period` (khuôn `CodReconcileWorker`). Hết đọc `ReportingOptions.NhipJobPhut` |
| Tenant chạy lần đầu | Không có mốc ⇒ 30 ngày gần nhất (`KhoangTongHop.SoNgayLanDau`); cũ hơn thì backfill/rebuild |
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

### 6.2 Hàm thuần lãi gộp

`eCommerce.Reporting.Domain/BaoCao/TinhLaiGop.cs`, không DI, không DB, không số hạng thuế:

```csharp
public readonly record struct NhomGiaVon(decimal SoLuong, decimal? DonGiaVon, int SoDong);   // SoDong = số dòng fact giống hệt

public static class TinhLaiGop
{
    public static Money GiaVonDong(decimal soLuong, decimal donGiaVon, IRoundingPolicy lamTron);      // làm tròn MỘT lần
    public static Money? GiaVon(IEnumerable<NhomGiaVon> nhom, IRoundingPolicy lamTron);                // null khi có dòng thiếu
    public static Money? LaiGop(Money doanhThu, Money? giaVon, Money? phiSan, Money? phiShip);         // chỉ phép trừ
    public static decimal? DonGiaVonKy(IReadOnlyList<DongGiaVonKy> dong, out bool tongSoLuongBangKhong); // D-569, chỉ khi D-687 = giữ bảng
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
Đã chốt (`D-688`): commit riêng ở đầu lát 2b, chạy test resolve **trước** khi thêm attribute để thấy nó đỏ (TC-85). `Pricing:GiaVonDongCo` vẫn tắt. ARCH sửa câu "ABP tự đăng ký" ở `docs/features/pricing/PRC-001-arch.md:239-241` trong cùng PR.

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

- DTO theo SRS §6.1, thêm `TongSoSku`. `HangSku` xếp `LineAmountTotal` giảm dần rồi `Sku`; tổng kỳ, cờ và `CauNoi` tính trên **toàn bộ** SKU, không phải trang đang xem (TC-87). `SkipCount` < 0 hoặc `MaxResultCount` ngoài 1..500 ⇒ `400`.
- `BatBuocCoGiaVon = true` chỉ ném `0018` khi `CostMissing`; phạm vi chỉ có `FeesNotAggregated` hoặc `ReadModelBeforeGrossMargin` vẫn trả `200` (`D-689`, TC-86).
- `GetDoanhThuAsync` (lát 2g): `AsOfUtc` = `LastRunAtUtc` nhỏ nhất của hai mốc `BanLe`/`DonHang`; `IsStale` = tuổi **>** `Reporting.StaleSeconds` (900). Chưa có lượt nào ⇒ cả hai `null`. Server tính, FE không chép số 900.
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
- Nếu `REP-002-AQ10` = (a): thêm `ShippingFeeMissingCount integer NULL`, `ChannelFeeMissingCount integer NULL` vào `RptAggDailySales` và vào CHECK `Phi_CungCo` (năm cột cùng `NULL` hoặc cùng có). Có câu trả lời sau 2c thì hai cột đi một migration riêng ở 2e, CHECK cũ giữ nguyên, thêm CHECK mới cho hai cột.
- 0 index mới: tra fact theo `(TenantId, Nguon, SourceLineId)` và `(TenantId, BusinessDate, Nguon)` đã có.
- **Lùi:** triển khai lại code cũ. Code cũ không ghi hai cột mới của fact ⇒ DB điền `CostMissing = true`, cột phí `NULL`: đúng nghĩa "tổng hợp trước khi có lãi gộp". Vì vậy **giữ `DEFAULT true` ở DB**.

### 7.3 Migration 3 — `RptGrossMarginSnapshot` (lát 2f, chỉ khi người chọn giữ bảng ở `D-687`)

Khuyến nghị `D-687` là **hoãn**: khi đó bỏ mục này, không có migration 3. SRS không nêu ai ghi, ghi lúc nào, `PeriodFrom/PeriodTo` là kỳ nào, và không endpoint nào đọc bảng. Thiết kế đủ để bảng có nghĩa:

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

Mỗi lát dừng ở điểm xanh: `dotnet build eCommerce.slnx --no-incremental`, `dotnet test test/eCommerce.Tests`, `pwsh -File tools/kiem-tat-ca.ps1`. Lát có migration chạy thêm **toàn bộ** `test/eCommerce.IntegrationTests`. Số dòng là ước lượng, chưa kể migration. Mã `TC-` là của SRS v0.12; ca của `SHP-002` ghi rõ tên tài liệu.

### 9.1 `W32-2` — BE

| Lát | Nội dung | Test bắt buộc | ~Dòng | Chờ |
|---|---|---|---|---|
| **2a** ShippingHub | §3 toàn bộ, migration 1, `Warning` ở `ShipmentReconciler` | `SHP-002` TC-58, TC-59; TC-42 ①②③④⑧ phần domain; tên 2 index đích danh | 450 | chữ ký `SHP-002` |
| **2b** DI + cổng kỳ | Commit đầu: `[ExposeServices]` cho hai adapter (`D-688`). Rồi §4; hai `ProjectReference` + test R2/R3 | TC-85 (đỏ trước khi thêm attribute), kèm resolve `IDeliveredShipmentReader` và `ICongKyChot`; TC-80, 81, 32; mở kỳ đọc lại dưới khoá | 450 | — |
| **2c** Schema + giá vốn + phí | Migration 2, entity, §5.5, §5.6, `TinhLaiGop` phần giá vốn; nguồn `DonHang` **vẫn** theo `CreationTime` | TC-16, 25, 36, 45, 46 (nửa bảng fact), 47, 48, 49, 63, 72, 75, 77, 78, 84; bốn ca làm tròn phí của `D-691` ⑥ | 550 | `REP-002-AQ10` nên có trước, không chặn |
| **2c2** Đọc lại 3 ngày | Ngay sau 2c, **trên bộ nạp cũ**: §5.3 (tập ngày, Setting `Reporting.LookbackNgay`, mốc), tách nguồn khi xoá và ô giống hệt (§5.4) cho cả hai nguồn | TC-88 (code hiện tại phải đỏ), 89, 82, 44, 30; TC-35 phần `LookbackNgay`; backfill ngày cũ không đổi `LastRunAtUtc` | 400 | — |
| **2d1** Hàm thuần xếp ngày + bộ nạp | §5.1, vòng lặp S dưới dạng hàm nhận bộ nạp | TC-83 phần unit; bảng 4 nhánh; hội tụ; ca A, ca B của TC-42 ⑪ trên bộ nạp giả | 400 | **`D-684`** |
| **2d2** Chuyển nguồn | Nối 2d1 vào `ChayAsync`/`ChayKhoangAsync`/`TinhNgayNguonAsync`; hai log `Warning` ở §5.2; cờ `D-690` nếu người chọn; sửa test as-built theo `CreationTime` | TC-42 đủ 11 ca trên PostgreSQL thật; TC-74; TC-83 phần Integration; chạy lại TC-81, 82, 44, 88; hai ca đếm của `D-684` ⑥, `D-685` ⑥; bốn ca cờ của `D-690` ⑥; chốt kỳ sau rebuild ⇒ 0 lệch; kỳ `DaChot` cũ đối chiếu ⇒ 0 lệch giả | 550 | **`D-684`, `D-690`** |
| **2e** API đọc + quyền | §6.4, §8, `pnpm gen:api`, `tools/kiem-openapi-drift.ps1` | TC-02, 33, 38, 39, 40, 50–55, 68–71, 73, 76, 79, 86, 87; `COUNT × làm tròn` = Σ từng dòng | 550 | — |
| **2f** Bảng kỳ | §7.3 | TC-22, 37, 46 (nửa bảng kỳ), 56–62, 64, 65; `EXCLUDE`: có mặt · chồng ⇒ `23P01` · liền kề nhận · `TenantId` trống vẫn chặn; chốt → mở → chốt lại khoảng khác | 450 | **`D-687`**; hoãn ⇒ bỏ lát |
| **2g** Nhịp + độ tươi + tenant | Setting `Reporting.NhipJobPhut` (5), `Reporting.StaleSeconds` (900), `AsOfUtc` + `IsStale`, §5.7 | TC-35, 43, 07, 10, 11, 12; các ca ở hàng "Test" của §5.7 | 400 | — |

Thứ tự: 2a và 2b độc lập; 2c sau 2b; `2c2` ngay sau 2c; 2d1 → 2d2 sau 2a + `2c2`; 2e sau 2c; 2g sau `2c2`; 2f cuối.
Không câu chờ người nào chặn 2a, 2b, 2c, `2c2`, 2e, 2g, nhưng `D-610` khoá cả `W32-2` tới khi `SHP-002` có chữ ký. `D-685` không chặn lát nào, chỉ chặn bật ở production.

Mọi ca mới TC-80…TC-89 có lát nhận: 2b (80, 81, 85) · 2c (84) · `2c2` (82, 88, 89) · 2d1/2d2 (83) · 2e (86, 87).
Ca ⬜ không thuộc lát BE nào: TC-17 và phần FE của TC-07, 43, 79 ở `W32-3`; TC-04, 13, 19, 23, 26–29, 31, 34, 66, 67 ở `W32-4` (`qa`); TC-08, 18, 20 thuộc `ACC-001`; TC-41 chờ `REC-002`.

### 9.2 `W32-3` — FE

| Việc | Chi tiết |
|---|---|
| Trang | Thêm vùng lãi gộp vào `apps/admin-web/app/[business]/report/revenue/page.tsx`, không thêm route |
| Tải dữ liệu | Gọi `gross-margin` **chỉ** khi người dùng có quyền; lỗi của vùng này không làm hỏng vùng doanh thu |
| Hiển thị | Tổng kỳ, điểm, bảng SKU có phân trang kèm *"đang hiện n / `tongSoSku` SKU"*, cầu nối. `null` ⇒ `—`, không bao giờ `0`. `isStale = true` ⇒ cảnh báo *số cũ* |
| Nhãn | Bốn nhãn của SRS §10 theo cờ; hàng SKU ghi rõ *"lãi gộp dòng — trước chiết khấu chứng từ, phí sàn, phí ship"*; kỳ `DaChot` không có nút tổng hợp lại. Nếu `REP-002-AQ10` = (a): *"chưa trừ phí ship của n/m đơn"*, *"chưa trừ phí sàn của n/m đơn sàn"* cạnh số lãi gộp |
| CSV | Bỏ cột lãi gộp khi `costMissing` (TC-17) |
| Hợp đồng | Kiểu từ `schema.d.ts` do 2e sinh; không khai tay |
| Test | Có/không quyền; đủ năm cờ; `null` không thành `0`; ca kỳ chốt của TC-79; ảnh so sánh không phụ thuộc ngày hiện tại |

---

## 10. Rủi ro

| # | Rủi ro | Giảm thiểu |
|---|---|---|
| K1 | **Doanh thu `DonHang` về 0 ở mọi môi trường.** Ngoài lớp giả trong test, chưa lớp nào cài `IShippingCarrierStatusReader`, nên không vận đơn nào được đối soát xác nhận `Delivered` ⇒ không đơn nào đủ điều kiện. **Nối hãng vẫn chưa đủ:** tạo vận đơn ném `0109` khi `Order.CodAmount` trống (`ShipmentAppService.cs:107`), mà chưa code sản xuất nào ghi `CodAmount` lần đầu (`shp-003` mục "Trạng thái triển khai", nợ 10; cùng gốc với K7) | Cờ `D-690`: điều kiện bật là "có đơn thật đi hết đường tạo vận đơn → đối soát → `Delivered`", không chỉ "đã nối hãng"; `D-685`; log `Warning` ở §5.2; ghi vào hướng dẫn phát hành |
| K2 | `BanLe` hôm nay đứng ở lượt chạy đầu tiên của ngày: mốc ghi = hôm nay, lượt sau `tu = mốc + 1 > den` ⇒ rỗng (`KhoangTongHop.cs:64-72`). Hoá đơn phát sinh sau đó không vào báo cáo cho tới khi chạy tay | Lỗi có sẵn từ `WP-08`; sửa ở `2c2` (`D-686`). Trước đó gọi tay `POST /api/v1/reports/aggregate` từng ngày |
| K3 | Lỗi DI làm hỏng cả báo cáo doanh thu | §6.3, test resolve ở 2b, trước mọi lát tiêm port |
| K4 | Một fact hỏng chặn cả lượt (một UoW) | Giữ fail-closed; `RepRunLog` `Failed` + log lỗi đã có |
| K5 | Test as-built dựng đơn không vận đơn sẽ đỏ ở 2d2 | Sửa dữ liệu dựng (thêm vận đơn giả), không nới khẳng định |
| K6 | Ô ngoài khoảng rebuild cũng bị ghi | Log danh sách ô; `RowsWritten` đếm đủ |
| K7 | **"Lãi gộp sau phí" bằng lãi gộp trước phí, không có cảnh báo.** Hai cột phí trên đơn chưa có nguồn ghi (bảng dưới). Theo luật đã ký, phí `NULL` không cấn trừ ⇒ tổng phí = 0, `SettlementPendingCount` = 0, 0 cờ. TC-40, TC-68, TC-72 vẫn xanh vì dữ liệu dựng tự đặt phí | `REP-002-AQ10` |

**K7, kết quả kiểm code** (`codegraph_explore` 3 truy vấn + `Grep` `ChannelFeeAmount`, `ShippingFeeActual`, `.DatVanChuyen(` trên `modules/**`, `src/**`, `test/**`):

| Đường | Thấy gì |
|---|---|
| `Order.ChannelFeeAmount` | Khai ở `Order.cs:173`, ánh xạ ở `SalesDbContextModelCreatingExtensions.cs:38`; **0** lệnh gán ở mọi nơi, kể cả test |
| Đơn sàn | `MarketplaceOrderFactory.TaoOrder` (`:85-114`) không gán phí; `ChannelOrderPulledEto` (`ChannelEvents.cs:17-30`) không có trường phí sàn. `CHN-*` và `REC-002` ở GĐ5 |
| `Order.ShippingFeeActual` | Chỉ gán ở `Order.DatVanChuyen` (`Order.cs:338`); hàm này **chỉ** test gọi. Checkout (`DonHangAppService`) và đơn sàn không gọi |
| Hãng vận chuyển thật | Phí hãng báo **có** ở `Shipment.ShippingFee` (`Shipment.cs:193`, từ `GhnCarrierProvider.cs:162`) và trong `ShipmentCreatedEto.ShippingFee`, nhưng bên nhận duy nhất là sổ COD (`ShipmentCodRecordHandlers.cs:18`). `shp-001` §7.1 (:868) giao việc chép sang đơn cho một consumer của Sales; chưa WP nào nhận |
| Đối soát COD (`WP-28`, `WP-29`) | `WP-28` chỉ đổi `CodAmount`. `rec-003` không có trường phí ship; module `Reconciliation` 0 kiểu về phí |
| Báo cáo khác | `REP-003` (`GrossMargin2Amount`) và `ACC-001` (`ShippingFee`, `ChannelFee`) dùng cùng nguồn nên dính cùng lỗi: báo cho `W33-1`, `W34-1` |

**Đường lùi chung:** triển khai lại bản trước + rebuild `DoanhThu` khoảng mở. Cột và index mới để nguyên, vô hại. Kỳ `DaChot` không bị đụng ở cả hai chiều.

---

## 11. Thay đổi cần sửa ở `SHP-002`

Sửa tài liệu đã duyệt nên **người ký lại** (`D-610`), `W32-2` không bắt đầu trước đó.
**Đã áp:** BA đưa S1–S10 vào [`shp-002`](../shipping/shp-002-webhook-trang-thai-van-don.md) v0.4.20 (26/12/2026). Từ đây bản `shp-002` thắng; phần dưới giữ làm dấu vết.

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

**`SHP-002-arch.md`** (ARCH đã sửa ở v0.2, không đổi thiết kế cũ): §4 câu "`ShpShipments` 0 đổi" thêm "(đúng cho WP-21; `WP-32` thêm `ProviderDeliveredAtUtc`, xem `REP-002-arch.md` §3 và §7.1)"; §5.6 sau "`ConfirmedAtUtc = nowUtc`" thêm "`ProviderDeliveredAtUtc = mocSuKien` khi `Delivered` (`WP-32`)".

---

## 12. docDeviation — SRS `rep-002` lệch code hoặc thiếu

Bảng gốc soi SRS v0.11. Cột cuối là trạng thái sau SRS v0.12 (BA, 26/12/2026; mọi chỗ sửa vẫn chờ người ký ở `W32-n`).

| # | Chỗ SRS | Lệch | Sau v0.12 |
|---|---|---|---|
| V1 | BR-017 (:770), §4.2 | Đòi `FulfillmentStatus = Delivered`, nhưng Sales chưa có consumer `ShipmentDeliveredEto`; trục này chỉ đổi bằng tay (`OrderStatusAppService.cs:59-88`). `shp-002` §7.1 (:756) mô tả consumer đó như đã có | **Mở**: SRS chờ `D-684`; câu ở `shp-002` cũng chưa sửa |
| V2 | §4.2, BR-017, TC-42 | `D-577` (3)(7) giao BA ghi luật so `ClosedAtUtc`; SRS chưa ghi | Đóng: không áp cho `REP-002` (`D-683`) |
| V3 | §4.2, §8.2, §12 | Chưa trỏ `D-572` (3): khoá shared trước cổng, exclusive trước băm, khoá ghi `DonHang` | Đóng: TC-80, TC-81 (thay cho "ca ⑫" từng đề nghị) |
| V4 | §4.2 | Chưa nói phải tách xoá theo nguồn; as-built xoá cả ngày | Đóng: TC-82 |
| V5 | §4.2 | Chưa xử lý "ô đích `DaChot`" của fact cũ (DOCREV P3 #2) | Đóng: ném `0011`, giữ fact cũ, TC-83 |
| V6 | §7.2, §14.4 | Ghi port giá vốn "đã có"; trong Host nó chưa resolve được (§6.3) | Đóng: TC-85 |
| V7 | §6.1 `BatBuocCoGiaVon = true` | Trái §12, TC-73, TC-79 (xem thì `200` + `null`) | Đóng: `D-689`, TC-86 |
| V8 | §6.1, §6.2 | `GetDataQualityAsync` không có route; `HangSku` không phân trang; tổng route thành 17 | Đóng: `D-689`, TC-87 |
| V9 | §5.2.4 | Bảng kỳ không có bên ghi, bên đọc, định nghĩa kỳ; `EXCLUDE` thiếu `COALESCE` và `CostingMethod`; "ca đối chứng `Status`" không áp được vì bảng không có cột đó | **Mở**: chờ `D-687`; hoãn thì sửa ở WP dựng bảng |
| V10 | §5.2.2 | Chưa nói ghi lại ô có giữ giá đã chụp không | Đóng: giữ, TC-84 |
| V11 | BR-018, TC-44 | "Lượt kế tiếp không sửa D" chỉ còn đúng khi D cũ hơn lookback | Đóng |
| V12 | §0, §4.2 | Job chỉ chạy `mốc + 1` nên số trong ngày đứng yên (K2) | Đóng: TC-88, TC-89 |
| V13 | §6.3, §12, §15.2 | DOCREV P3 #4 và #5 chưa sửa | Đóng |
| V14 | BR-002 (§8.1), §12 | `warnings[]` không có trong DTO: FE dựng nhãn từ cờ. (v0.1 của tệp này ghi nhầm chỗ là §9, §13) | Đóng: BR-002 ghi rõ không có trường này, §12 đổi sang cờ |
| V15 | Số dòng trích | `Order.cs`, `eCommerceDbContext.cs`, `Shipment.cs` lệch vài dòng | Đóng |
| V16 | §5.2.1, §6.3, §14.1 | Chưa có luật làm tròn hai cột phí và bốn ca của `D-691` (7) (dòng này chốt sau v0.12) | **Mở**: BA, trước 2c |
| V17 | §6.1/§10, §14.1 | Chưa nói job lặp tenant và lượt backfill ngày cũ không đổi `asOfUtc` (§5.3, §5.7); chưa có ca cho hai việc này | **Mở**: BA, trước `2c2` và 2g |
| V18 | §5.2.1, §6.1, §10 | Không nói hai cột phí trên đơn chưa có nguồn ghi (§10 K7) | **Mở**: chờ `REP-002-AQ10` |

---

## 13. Câu hỏi mở

### 13.1 Trạng thái chín câu đầu

| Mã | Câu hỏi | Trạng thái | Kết quả hoặc khuyến nghị | Lát bị chặn |
|---|---|---|---|---|
| AQ1 | Luật xếp ngày khi ngày giao thuộc kỳ `DaChot` | Chốt `D-683` | Theo SRS: tra fact hiện có, dời sang ngày xác nhận, cả hai chốt ⇒ `0011`. Nợ `W33-1`: `REP-003` lấy ngày từ `RptFactSalesLines` | — |
| AQ2 | Có đòi `Order.FulfillmentStatus = Delivered` không | **Chờ người** `D-684` | Không đòi, kèm log đếm | **2d1, 2d2** |
| AQ3 | Đơn không có vận đơn ghi doanh thu thế nào | **Chờ người** `D-685` | Chưa ghi, có đếm và báo | không lát nào; chặn bật ở production và release |
| AQ4 | Đưa `D-172` vào `WP-32` | Chốt `D-686` | Có. Đọc lại làm sớm ở `2c2`; nhịp, độ tươi, lặp tenant ở 2g (§5.7) | — |
| AQ5 | Dựng `RptGrossMarginSnapshot` ở `WP-32` | **Chờ người** `D-687` | Hoãn tới khi có bên đọc | **2f** |
| AQ6 | Sửa DI hai adapter giá vốn ở đâu | Chốt `D-688` | Commit đầu của 2b | — |
| AQ7 | `BatBuocCoGiaVon` và phân trang `HangSku` | Chốt `D-689` | Mặc định `false`; phân trang 100/500 | — |
| AQ8 | Bật nguồn `DonHang` mới ở production lúc nào | **Chờ người** `D-690` | Cờ `Reporting:DonHangTheoMocGiao`, không cấu hình ⇒ bật; production tắt và **không chốt kỳ** khi cờ tắt. Cờ tắt ⇒ `DinhNghiaTien` nói đơn tính theo ngày tạo. Lưu ý mới: điều kiện bật phải rộng hơn "nối hãng" (§10 K1) | **2d2** |
| AQ9 | Làm tròn hai cột phí | Chốt `D-691` | Một lần ở tổng ô, 2 chữ số, `AwayFromZero` | — |

### 13.2 `REP-002-AQ10` — phí sàn và phí ship trên đơn chưa có nguồn ghi (K7)

**Hỏi:** cho tới khi có code ghi hai cột phí, báo cáo hiện lãi gộp thế nào để người đọc không tưởng đã trừ phí? Công thức `D-114` P3 / `D-181` (4) / `D-570` giữ nguyên ở mọi phương án được khuyến nghị.

| | Phương án | Hệ quả |
|---|---|---|
| **(a)** | Giữ công thức. Job đếm thêm hai số mỗi ô: `ShippingFeeMissingCount` (đơn có `ShippingFeeActual` trống) và `ChannelFeeMissingCount` (đơn có `ChannelShopId` mà `ChannelFeeAmount` trống). DTO lãi gộp và `data-quality` trả tổng hai số; FE in *"chưa trừ phí ship của n/m đơn"*. Việc ghi phí là **nợ có chủ, chặn release** | +2 cột trong migration 2, khoảng 60 dòng ở 2c, 2e, `W32-3`. Lãi gộp vẫn hiện số, kèm lời nói thật |
| **(b)** | (a) + làm luôn consumer `ShipmentCreatedEto` ở Sales để chép phí ship thật vào đơn | +1 lát (khoảng 300 dòng), thêm module Sales vào `WP-32`. Phải có hàm ghi hẹp trên `Order` vì `DatVanChuyen` ghi đè cả sáu trường, gồm `CodAmount`. Phí sàn vẫn chưa có (GĐ5). Có thể tách thành WP riêng |
| **(c)** | Reporting lấy phí ship từ `Shipment.ShippingFee` qua `IDeliveredShipmentReader` | Đổi nguồn phí đã ký (`D-570` (3)), sinh hai nguồn cho một số; đơn nhiều vận đơn phải định luật riêng. Loại |
| **(d)** | Thiếu phí ⇒ lãi gộp `null` | Đổi công thức đã ký, trái TC-72; hôm nay mọi số thành `—`. Loại |
| **(e)** | Không làm gì | Lãi gộp cao hơn thật, 0 cờ. Loại |

**Khuyến nghị: (a).** Đúng nguyên tắc "không biết thì nói không biết" (BR-002) mà không đụng công thức; hai cột thêm bây giờ rẻ hơn một migration sau. Chủ nợ đề xuất: phí ship ⇒ BA `SAL-003` + `be` (cùng việc với đường ghi `CodAmount` lần đầu, K1); phí sàn ⇒ `CHN-*`/`REC-002`.
**Ai quyết:** DEC chốt hình dạng (thêm trường, đảo ngược được); người + kế toán xác nhận điều kiện release cùng gói `W32-n`. **Chặn:** không lát nào. Nên có trước 2c; muộn hơn thì hai cột đi migration riêng ở 2e (§7.2).
**Lùi:** bỏ hiển thị, để cột trống. **Test giao `qa`:** 3 đơn, một đơn có phí ship ⇒ đếm 2, tổng phí đúng một đơn; đơn web không có phí sàn ⇒ không đếm vào phí sàn; ô `BanLe` ⇒ 0/0.

---

## 14. Tự kiểm

- [x] Mỗi bảng có module chủ; mỗi hợp đồng có bên gọi thật; không module nguồn nào tham chiếu Reporting.
- [x] Mỗi thay đổi schema có migration expand-only và đường lùi; index unique mới chỉ ở §7.3, có `NULLS NOT DISTINCT`.
- [x] Mỗi lát có test và điểm xanh; lát ≤ 600 dòng.
- [x] Đã đo: `lock_timeout` áp cho advisory lock trên PostgreSQL 17.12.
- [x] Mọi ca TC-80…TC-89 của SRS v0.12 có lát nhận; mọi ca ⬜ còn lại có hàng nhận (§9.1).
- [ ] Chưa đo: resolve port trong Host (§6.3), kế hoạch truy vấn của hai index mới, thời gian job với 100.000 dòng (TC-66), bốn câu `DISTINCT` tenant (§5.7).

## 15. Lịch sử

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| v0.1 | 26/12/2026 | ARCH N311 (`W32-1`): bản đầu, 8 câu mở, 15 `docDeviation`, 8 lát BE |
| v0.2 | 26/12/2026 | ARCH N311: áp `D-683`…`D-691`; lát `2c2` (§5.3, §9.1); lặp tenant (§5.7); `IsStale`, `LastRunAtUtc` không tiến khi backfill ngày cũ; khớp SRS v0.12 và `shp-002` v0.4.20; §12 thêm trạng thái, V16–V18, sửa V14; K1 thêm chặn `0109`; K7 + `REP-002-AQ10` (phí trên đơn chưa có nguồn ghi) |

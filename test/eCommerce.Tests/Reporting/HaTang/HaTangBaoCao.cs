using System.Linq.Expressions;
using eCommerce.Inventory.Reporting;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Pricing;
using eCommerce.Pricing.Dtos;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Reporting.HaTang;

/// <summary>Cổng chèn lô giả theo hợp đồng <see cref="ICongGhiAnhTon"/>: chèn vào repository giả.</summary>
public sealed class CongGhiAnhGia(RepoBaoCaoGia<RptInventoryDailySnapshot> anh) : ICongGhiAnhTon
{
    public Task ChenAsync(IReadOnlyList<RptInventoryDailySnapshot> dong, CancellationToken ct = default)
        => anh.InsertManyAsync(dong, autoSave: true, cancellationToken: ct);
}

/// <summary>Cổng đọc ảnh tồn giả theo hợp đồng <see cref="ICongDocAnhTon"/>: đọc từ repository giả.</summary>
public sealed class CongDocAnhGia(RepoBaoCaoGia<RptInventoryDailySnapshot> anh) : ICongDocAnhTon
{
    public Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DongAnhTon>>(anh.TatCa
            .Where(x => x.BusinessDate == ngay)
            .Select(x => new DongAnhTon(
                x.WarehouseId, x.Sku, x.ClosingOnHand, x.ClosingReserved, x.ClosingAvailable, x.InventoryValueAmount))
            .ToList());
}

/// <summary>
/// **REPOSITORY GIẢ IN-MEMORY** cho tầng app service của `REP-001` (`WP-26`, khuôn `D-229`/`D-248`).
///
/// Mở **đúng** các thành viên mà luồng vận hành đi qua (đọc theo predicate, chèn, sửa, xoá theo predicate —
/// `TongHopBaoCaoService` dùng `DeleteAsync(predicate)` để thay thế theo ngày). Mọi thành viên khác **NÉM**
/// để lời gọi ngoài thiết kế nổ ngay, thay vì im lặng.
/// </summary>
public sealed class RepoBaoCaoGia<T> : IRepository<T, Guid> where T : class, IEntity<Guid>
{
    private readonly Dictionary<Guid, T> _duLieu = [];

    public int SoLanChen { get; private set; }
    public int SoLanSua { get; private set; }
    public int SoLanXoa { get; private set; }

    /// <summary>Số **lời gọi** `DeleteAsync(predicate)` (kể cả khi 0 dòng khớp).</summary>
    public int SoLanGoiXoa { get; private set; }

    public IReadOnlyCollection<T> TatCa => _duLieu.Values;

    /// <summary>Nạp sẵn dữ liệu — KHÔNG tính là một lần chèn của app service.</summary>
    public void Them(T entity) => _duLieu[entity.Id] = entity;

    public string? EntityName { get; set; } = typeof(T).Name;
    public string ProviderName => "Test";
    public bool? IsChangeTrackingEnabled => false;

    // 📌 `FirstOrDefaultAsync`/`CountAsync` của ABP là extension ⇒ đi qua `GetQueryableAsync` + `AsyncExecuter`.
    public IAsyncQueryableExecuter AsyncExecuter { get; }
        = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

    public Task<T?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.TryGetValue(id, out var entity) ? entity : null);

    public Task<T> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => _duLieu.TryGetValue(id, out var entity)
            ? Task.FromResult(entity)
            : throw new EntityNotFoundException(typeof(T), id);

    public Task<T?> FindAsync(
        Expression<Func<T, bool>> predicate, bool includeDetails = true,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.FirstOrDefault(predicate.Compile()));

    public Task<List<T>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.ToList());

    public Task<List<T>> GetListAsync(
        Expression<Func<T, bool>> predicate, bool includeDetails = false,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.Where(predicate.Compile()).ToList());

    public Task<long> GetCountAsync(
        Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Task.FromResult((long)_duLieu.Values.Count(predicate.Compile()));

    public IQueryable<T> GetQueryable() => _duLieu.Values.AsQueryable();

    public Task<IQueryable<T>> GetQueryableAsync()
        => Task.FromResult<IQueryable<T>>(_duLieu.Values.AsQueryable());

    public Task<T> InsertAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        SoLanChen++;
        _duLieu[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task InsertManyAsync(
        IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities)
        {
            SoLanChen++;
            _duLieu[entity.Id] = entity;
        }

        return Task.CompletedTask;
    }

    public Task<T> UpdateAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        SoLanSua++;
        _duLieu[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task DeleteAsync(
        Expression<Func<T, bool>> predicate, bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        SoLanGoiXoa++;

        foreach (var id in _duLieu.Values.Where(predicate.Compile()).Select(x => x.Id).ToList())
        {
            _duLieu.Remove(id);
            SoLanXoa++;
        }

        return Task.CompletedTask;
    }

    public Task DeleteDirectAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => DeleteAsync(predicate, cancellationToken: cancellationToken);

    // ── Mọi thành viên còn lại ⇒ NÉM (không im lặng) ──────────────────────────────────────────────

    public Task<long> GetCountAsync(CancellationToken cancellationToken = default) => throw Nem(nameof(GetCountAsync));

    public Task<T> GetAsync(
        Expression<Func<T, bool>> predicate, bool includeDetails = true,
        CancellationToken cancellationToken = default) => throw Nem(nameof(GetAsync));

    public Task UpdateManyAsync(
        IEnumerable<T> entities, bool autoSave = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(UpdateManyAsync));

    public Task DeleteAsync(
        T entity, bool autoSave = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteAsync));

    public Task DeleteAsync(
        Guid id, bool autoSave = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteAsync));

    public Task DeleteManyAsync(
        IEnumerable<T> entities, bool autoSave = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteManyAsync));

    public Task DeleteManyAsync(
        IEnumerable<Guid> ids, bool autoSave = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteManyAsync));

    public Task<IQueryable<T>> WithDetailsAsync() => throw Nem(nameof(WithDetailsAsync));

    public Task<IQueryable<T>> WithDetailsAsync(Expression<Func<T, object>> propertySelector)
        => throw Nem(nameof(WithDetailsAsync));

    public Task<IQueryable<T>> WithDetailsAsync(params Expression<Func<T, object>>[] propertySelectors)
        => throw Nem(nameof(WithDetailsAsync));

    public IQueryable<T> WithDetails() => throw Nem(nameof(WithDetails));

    public IQueryable<T> WithDetails(params Expression<Func<T, object>>[] propertySelectors)
        => throw Nem(nameof(WithDetails));

    public Task<List<T>> GetPagedListAsync(
        int skipCount, int maxResultCount, string sorting, bool includeDetails = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(GetPagedListAsync));

    private static Exception Nem(string thanhVien)
        => new NotSupportedException(
            $"`RepoBaoCaoGia<{typeof(T).Name}>.{thanhVien}` không được dùng trong luồng này (D-229: fake chỉ mở đường đi).");
}

/// <summary>Khoá phân tán giả — bật/tắt giành được khoá, ghi lại tên khoá đã thử.</summary>
public sealed class KhoaBaoCaoGia : IAbpDistributedLock
{
    public bool ChoGiu { get; set; } = true;

    public int SoLanThu { get; private set; }

    public string? KhoaCuoi { get; private set; }

    public Task<IAbpDistributedLockHandle?> TryAcquireAsync(
        string name, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        SoLanThu++;
        KhoaCuoi = name;
        return Task.FromResult<IAbpDistributedLockHandle?>(ChoGiu ? new Giu() : null);
    }

    private sealed class Giu : IAbpDistributedLockHandle
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>
/// Cổng kỳ chốt giả: không khoá thật (khoá đo trên PostgreSQL ở `ReportingCongKyChotHostTests`), chỉ ghi thứ tự lời gọi và đọc kỳ
/// `DaChot` từ repo giả **tại lúc gọi**.
/// </summary>
public sealed class CongKyChotGia(RepoBaoCaoGia<RepPeriodClose> kyChot) : ICongKyChot
{
    public List<string> LoiGoi { get; } = [];

    /// <summary>Chạy khi khoá được cấp cho bên chốt/mở kỳ: mô phỏng lượt khác vừa commit, hoặc ném để mô phỏng khoá bận.</summary>
    public Action? KhiChot { get; set; }

    /// <summary>Như <see cref="KhiChot"/>, cho bên ghi.</summary>
    public Action? KhiGhi { get; set; }

    /// <summary>Như <see cref="KhiGhi"/>, cho khoá ghi ô `DonHang`.</summary>
    public Action? KhiGhiDonHang { get; set; }

    /// <summary>Như <see cref="KhiGhi"/>, cho khoá đối chiếu.</summary>
    public Action? KhiDoiChieu { get; set; }

    public Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default)
    {
        LoiGoi.Add("ghi");
        KhiGhi?.Invoke();

        return DocKyDaChotAsync(ct);
    }

    /// <summary>Đọc không khoá nên không vào <see cref="LoiGoi"/>.</summary>
    public Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<KyDaChot>>(kyChot.TatCa
            .Where(x => x.Status == RepPeriodStatus.DaChot)
            .Select(x => new KyDaChot(x.Id, x.FromDate, x.ToDate, x.ClosedAtUtc!.Value))
            .ToList());

    public Task GiuDeChotAsync(CancellationToken ct = default)
    {
        LoiGoi.Add("chot");
        KhiChot?.Invoke();
        return Task.CompletedTask;
    }

    public Task GiuDeGhiDonHangAsync(CancellationToken ct = default)
    {
        LoiGoi.Add("ghi-don-hang");
        KhiGhiDonHang?.Invoke();
        return Task.CompletedTask;
    }

    public Task GiuDeDoiChieuAsync(CancellationToken ct = default)
    {
        LoiGoi.Add("doi-chieu");
        KhiDoiChieu?.Invoke();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Cổng giá vốn giả theo hợp đồng của `CostPriceLookupAdapter`: một kết quả cho mỗi đầu vào, đúng thứ tự; SKU không có giá đã duyệt ⇒
/// `AmountValue = null`. Để trống ⇒ mọi SKU đều thiếu giá vốn.
/// </summary>
public sealed class GiaVonGia : ICostPriceLookup
{
    /// <summary>Giá đã duyệt theo SKU, như nhau ở mọi ngày.</summary>
    public Dictionary<string, (decimal? Gia, string? LoaiTien)> Gia { get; } = [];

    /// <summary>Thay cho <see cref="Gia"/> khi giá phụ thuộc ngày.</summary>
    public Func<string, DateOnly, (decimal? Gia, string? LoaiTien)>? TraTheoNgay { get; set; }

    /// <summary>Làm hỏng kết quả để thử bên gọi (thiếu dòng, đảo thứ tự).</summary>
    public Func<List<CostPriceLookupDto>, List<CostPriceLookupDto>>? SuaKetQua { get; set; }

    /// <summary>Đầu vào của từng lời gọi lô.</summary>
    public List<List<(string Sku, DateOnly Ngay)>> LoiGoi { get; } = [];

    public Task<CostPriceLookupDto?> GetApprovedCostAsync(string sku, DateOnly at)
        => throw new NotSupportedException("Job phải tra theo LÔ (`REP-002-arch` §5.5).");

    public Task<List<CostPriceLookupDto>> GetApprovedCostManyAsync(GetApprovedCostManyInput input)
    {
        LoiGoi.Add(input.Items.Select(x => (x.Sku, x.At)).ToList());

        var ketQua = input.Items
            .Select(x =>
            {
                var (gia, loaiTien) = TraTheoNgay?.Invoke(x.Sku, x.At) ?? Gia.GetValueOrDefault(x.Sku);
                return new CostPriceLookupDto { Sku = x.Sku, At = x.At, AmountValue = gia, CurrencyCode = loaiTien };
            })
            .ToList();

        return Task.FromResult(SuaKetQua?.Invoke(ketQua) ?? ketQua);
    }
}

/// <summary>
/// Cổng mốc giao giả theo hợp đồng của `IDeliveredShipmentReader`: chỉ chứa vận đơn đã đối soát `Delivered`; trang theo con trỏ
/// `(ConfirmedAtUtc, ShipmentId)`, `[FromUtc, ToUtc)` khớp mốc giao HOẶC mốc xác nhận.
/// </summary>
public sealed class CongVanDonGia : IDeliveredShipmentReader
{
    private readonly List<DeliveredShipmentDto> _vanDon = [];

    /// <summary>Ép trang nhỏ để thử đường nhiều trang.</summary>
    public int TranTrang { get; set; } = 1000;

    public int SoTrangDaDoc { get; private set; }

    public void Gieo(Guid orderId, DateTime giaoUtc, DateTime? xacNhanUtc = null)
        => _vanDon.Add(new DeliveredShipmentDto
        {
            ShipmentId = Guid.NewGuid(), OrderId = orderId, DeliveryEventAtUtc = giaoUtc, ConfirmedAtUtc = xacNhanUtc ?? giaoUtc
        });

    public void Bo(Guid orderId) => _vanDon.RemoveAll(x => x.OrderId == orderId);

    public Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default)
    {
        Assert.True(input.FromUtc < input.ToUtc);
        Assert.Equal((DateTimeKind.Utc, DateTimeKind.Utc), (input.FromUtc.Kind, input.ToUtc.Kind));
        SoTrangDaDoc++;

        bool Trong(DateTime x) => x >= input.FromUtc && x < input.ToUtc;
        var con = _vanDon
            .Where(x => Trong(x.DeliveryEventAtUtc) || Trong(x.ConfirmedAtUtc))
            .Where(x => input.AfterConfirmedAtUtc is not { } sau
                        || (x.ConfirmedAtUtc, x.ShipmentId).CompareTo((sau, input.AfterShipmentId!.Value)) > 0)
            .OrderBy(x => x.ConfirmedAtUtc).ThenBy(x => x.ShipmentId)
            .ToList();
        var soDong = Math.Min(TranTrang, input.PageSize);

        return Task.FromResult(new DeliveredShipmentPageDto { Items = con.Take(soDong).ToList(), HasMore = con.Count > soDong });
    }

    public Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
    {
        Assert.InRange(orderIds.Count, 1, 1000);
        return Task.FromResult<IReadOnlyList<DeliveredShipmentDto>>(_vanDon.Where(x => orderIds.Contains(x.OrderId)).ToList());
    }
}

/// <summary>Hai `Warning` mỗi lượt khi cờ `Reporting:DonHangTheoMocGiao` bật (`REP-002-arch` §5.2).</summary>
public static class LogMocGiao
{
    public const string ChuaDelivered = "trạng thái giao hàng chưa là Delivered";
    public const string KhongVanDon = "không có vận đơn được xác nhận";

    private static readonly string[] Mau =
    [
        "Tổng hợp {TuNgay}..{DenNgay}: {SoDon} đơn đã tính vào doanh thu mà trạng thái giao hàng chưa là Delivered.",
        "Tổng hợp {TuNgay}..{DenNgay}: {SoDon} đơn đã Delivered nhưng không có vận đơn được xác nhận, không tính vào doanh thu."
    ];

    /// <summary>So đúng nguyên mẫu của hai câu: mọi `Warning` khác, kể cả câu gần giống, vẫn phải hiện ra cho ca đang đếm.</summary>
    public static bool La(IReadOnlyDictionary<string, object?> truong)
        => truong.TryGetValue("{OriginalFormat}", out var mau) && Mau.Contains(mau as string, StringComparer.Ordinal);
}

/// <summary>Setting giả: khoá không đặt ⇒ `null`, tức là "trống" (bên đọc phải tự dùng mặc định).</summary>
public sealed class CaiDatBaoCaoGia : ISettingProvider
{
    public Dictionary<string, string?> GiaTri { get; } = [];

    public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.GetValueOrDefault(name));

    public Task<List<SettingValue>> GetAllAsync(string[] names) => throw new NotSupportedException();

    public Task<List<SettingValue>> GetAllAsync() => throw new NotSupportedException();

    public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => throw new NotSupportedException();
}

/// <summary>Đồng hồ giả — mốc UTC cố định để ngày kinh doanh tất định.</summary>
public sealed class DongHoBaoCaoGia : IClock
{
    public DongHoBaoCaoGia(DateTime now) => Now = now;

    public DateTime Now { get; set; }

    public DateTimeKind Kind => DateTimeKind.Utc;

    public bool SupportsMultipleTimezone => false;

    public DateTime Normalize(DateTime dateTime) => dateTime;

    public DateTime ConvertToUserTime(DateTime dateTime) => dateTime;

    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTime) => dateTime;

    public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
}

/// <summary>`ICurrentTenant` giả — chỉ cần `Id`.</summary>
public sealed class TenantBaoCaoGia : ICurrentTenant
{
    public bool IsAvailable => true;

    public Guid? Id { get; set; }

    public string? Name => null;

    public IDisposable Change(Guid? id, string? name = null)
    {
        Id = id;
        return new DoiTen();
    }

    private sealed class DoiTen : IDisposable
    {
        public void Dispose() { }
    }
}

/// <summary>`ICurrentUser` giả — chỉ cần `Id` (dùng cho `RequestedBy`/`ClosedBy`).</summary>
public sealed class NguoiDungBaoCaoGia : ICurrentUser
{
    public bool IsAuthenticated => Id is not null;

    public Guid? Id { get; set; } = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public string? UserName => "qa";

    public string? Name => "QA";

    public string? SurName => null;

    public string? Email => null;

    public string? PhoneNumber => null;

    public string[] Roles => [];

    public Guid? TenantId => null;

    public bool PhoneNumberVerified => false;

    public bool EmailVerified => false;

    public bool IsInRole(string role) => false;

    public string? FindClaimValue(string claimType) => null;

    public System.Security.Claims.Claim? FindClaim(string claimType) => null;

    public System.Security.Claims.Claim[] FindClaims(string claimType) => [];

    public System.Security.Claims.Claim[] GetAllClaims() => [];
}

/// <summary>
/// Sổ cái giả cho bộ so `TonKhoNgay`: số dư và phát sinh do ca đặt theo mốc đầu ngày (UTC); mặc định rỗng.
/// </summary>
public sealed class SoCaiBaoCaoGia : IStockLedgerReportReader
{
    public Func<DateTime, IReadOnlyList<StockBalanceDto>> SoDu { get; set; } = _ => [];

    public Func<DateTime, IReadOnlyList<StockMovementTotalDto>> PhatSinh { get; set; } = _ => [];

    public List<DateTime> LanQuetSoDu { get; } = [];

    public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
    {
        LanQuetSoDu.Add(beforeUtc);
        return Task.FromResult(SoDu(beforeUtc));
    }

    public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => Task.FromResult(PhatSinh(fromUtc));

    /// <summary>Câu kiểm lại bút toán ghi lùi; mặc định không có.</summary>
    public Func<DateTime, DateTime?, DateTime?> SomNhat { get; set; } = (_, _) => null;

    public List<(DateTime GhiTu, DateTime? TruocMoc)> LanHoiSom { get; } = [];

    public Task<DateTime?> GetEarliestOccurredAsync(
        DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
    {
        LanHoiSom.Add((recordedFromUtc, occurredBeforeUtc));
        return Task.FromResult(SomNhat(recordedFromUtc, occurredBeforeUtc));
    }
}

public sealed class GuidBaoCaoGia : IGuidGenerator
{
    public Guid Create() => Guid.NewGuid();
}

/// <summary>
/// **HẠ TẦNG TỐI THIỂU** để dựng app service bằng `new` rồi gán `LazyServiceProvider` (`D-229` ①(A4)).
/// `ApplicationService` lấy `Logger`/`Clock`/`AsyncExecuter`/`CurrentUser` **qua property injection** ⇒ test
/// phải cấp một `ServiceProvider` tối thiểu. KHÔNG host ABP, KHÔNG SQLite/EF thật.
/// </summary>
public static class HaTangBaoCao
{
    /// <param name="uow">Trống ⇒ có sẵn một UoW transactional đang mở, như khi interceptor của ABP đã chạy.</param>
    /// <param name="nhaMayLog">Trống ⇒ log bị bỏ.</param>
    public static TDich Noi<TDich>(
        TDich dich, IClock clock, ICurrentUser user, ICurrentTenant tenant, IUnitOfWorkManager? uow = null,
        ILoggerFactory? nhaMayLog = null, Action<IServiceCollection>? them = null)
        where TDich : ApplicationService
    {
        if (uow is null)
        {
            var coSan = new UowManagerLoy();
            coSan.MoUowChungTu();
            uow = coSan;
        }

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IGuidGenerator>(new GuidBaoCaoGia());
        services.AddSingleton<ILogger>(NullLogger.Instance);
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<ICurrentUser>(user);
        services.AddSingleton<ICurrentTenant>(tenant);
        services.AddSingleton<IUnitOfWorkManager>(uow);
        them?.Invoke(services);

        // `ApplicationService.Logger` dựng từ `ILoggerFactory`; đăng ký sau cùng thắng bản của `AddLogging`.
        if (nhaMayLog is not null)
        {
            services.AddSingleton(nhaMayLog);
        }
        services.AddSingleton<IAsyncQueryableExecuter>(
            new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        dich.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        return dich;
    }
}

/// <summary>
/// Dấu vân giả của `ICongDauVan`: ca đặt trả gì theo số lần đọc (từ 1); mặc định rỗng, tức số không đổi giữa các lần đọc.
/// </summary>
public sealed class CongDauVanGia : ICongDauVan
{
    public int SoLanDoc { get; private set; }

    public Func<int, PhamViDauVan, IReadOnlyList<DauVanO>> Tra { get; set; } = (_, _) => [];

    public Task<IReadOnlyList<DauVanO>> DocAsync(PhamViDauVan phamVi, CancellationToken ct = default)
        => Task.FromResult(Tra(++SoLanDoc, phamVi));
}

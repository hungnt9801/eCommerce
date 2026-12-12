using System.Linq.Expressions;
using eCommerce.Customers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty.Tests.HaTang;

/// <summary>
/// **HẠ TẦNG GIẢ CHO CỔNG ĐIỂM THƯỞNG (`LOY-001` lát 2b-2, khuôn `D-229`)** — dựng `LoyaltyEarnGateway`/`LoyaltyAccountResolver`/
/// `LoyaltyUowLockHolder` bằng `new`, KHÔNG host ABP, KHÔNG DB. Phía **sổ khách** dùng `CustomerLedger`/`CustomerDirectory`
/// **THẬT** (trên repo in-memory) ⇒ mã lỗi `Customers:*` và số dư `Points` là của code thật, không phải số giả.
///
/// 🚨 Điều fake KHÔNG mô phỏng được (đã có integration test PG/Redis thật ở `eCommerce.IntegrationTests/PostgreSqlLoyaltyEarnGateway*`):
/// rollback thật của DB, `23505` thật, khoá Redis thật.
/// </summary>
internal sealed class RepoLoy<T> : IRepository<T, Guid> where T : class, IEntity<Guid>
{
    private readonly Dictionary<Guid, T> _duLieu = [];

    public int SoLanChen { get; private set; }

    public int SoLanSua { get; private set; }

    /// <summary>Số lần `InsertManyAsync`/`UpdateManyAsync` được gọi (cổng ghi lô tiêu và giảm lô qua hai method này).</summary>
    public int SoLanGhiHangLoat { get; private set; }

    /// <summary>Móc chạy TRƯỚC khi chèn thật — ném để mô phỏng lỗi DB (vd `23505`); có thể tự thêm bản ghi "của người khác".</summary>
    public Action<T>? TruocKhiChen { get; set; }

    public IReadOnlyCollection<T> TatCa => _duLieu.Values;

    /// <summary>Thứ tự các bản ghi được `InsertAsync`/`InsertManyAsync` (không tính `Them` nạp sẵn) — khẳng định "VoidRedeem TRƯỚC Reversal".</summary>
    public List<T> ThuTuChen { get; } = [];

    /// <summary>Nạp sẵn dữ liệu (không tính là một lần ghi của đối tượng được test).</summary>
    public void Them(T entity) => _duLieu[entity.Id] = entity;

    /// <summary>Tổng số lần ghi (chèn + sửa + hàng loạt) — khẳng định "0 ghi".</summary>
    public int TongSoLanGhi => SoLanChen + SoLanSua + SoLanGhiHangLoat;

    public string? EntityName { get; set; } = typeof(T).Name;
    public string ProviderName => "Test";
    public bool? IsChangeTrackingEnabled => false;

    public IAsyncQueryableExecuter AsyncExecuter { get; } = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

    public Task<T?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.TryGetValue(id, out var e) ? e : null);

    public Task<T> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => _duLieu.TryGetValue(id, out var e) ? Task.FromResult(e) : throw new EntityNotFoundException(typeof(T), id);

    public Task<T?> FindAsync(Expression<Func<T, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.FirstOrDefault(predicate.Compile()));

    public Task<List<T>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.ToList());

    public Task<List<T>> GetListAsync(Expression<Func<T, bool>> predicate, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_duLieu.Values.Where(predicate.Compile()).ToList());

    public Task<long> GetCountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Task.FromResult((long)_duLieu.Values.Count(predicate.Compile()));

    public Task<T> InsertAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        TruocKhiChen?.Invoke(entity);
        SoLanChen++;
        ThuTuChen.Add(entity);
        _duLieu[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task InsertManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        SoLanGhiHangLoat++;
        foreach (var e in entities)
        {
            SoLanChen++;
            ThuTuChen.Add(e);
            _duLieu[e.Id] = e;
        }

        return Task.CompletedTask;
    }

    public Task<T> UpdateAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        SoLanSua++;
        _duLieu[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task UpdateManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        SoLanGhiHangLoat++;
        foreach (var e in entities)
        {
            SoLanSua++;
            _duLieu[e.Id] = e;
        }

        return Task.CompletedTask;
    }

    public IQueryable<T> GetQueryable() => _duLieu.Values.AsQueryable();

    public Task<IQueryable<T>> GetQueryableAsync() => Task.FromResult<IQueryable<T>>(_duLieu.Values.AsQueryable());

    public Task<long> GetCountAsync(CancellationToken cancellationToken = default) => throw Nem(nameof(GetCountAsync));

    public Task<T> GetAsync(Expression<Func<T, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
        => throw Nem(nameof(GetAsync));

    public Task DeleteAsync(T entity, bool autoSave = false, CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteAsync));

    public Task DeleteAsync(Guid id, bool autoSave = false, CancellationToken cancellationToken = default) => throw Nem(nameof(DeleteAsync));

    public Task DeleteAsync(Expression<Func<T, bool>> predicate, bool autoSave = false, CancellationToken cancellationToken = default)
        => throw Nem(nameof(DeleteAsync));

    public Task DeleteManyAsync(IEnumerable<T> entities, bool autoSave = false, CancellationToken cancellationToken = default)
        => throw Nem(nameof(DeleteManyAsync));

    public Task DeleteManyAsync(IEnumerable<Guid> ids, bool autoSave = false, CancellationToken cancellationToken = default)
        => throw Nem(nameof(DeleteManyAsync));

    public Task DeleteDirectAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => throw Nem(nameof(DeleteDirectAsync));

    public Task<IQueryable<T>> WithDetailsAsync() => throw Nem(nameof(WithDetailsAsync));

    public Task<IQueryable<T>> WithDetailsAsync(Expression<Func<T, object>> propertySelector) => throw Nem(nameof(WithDetailsAsync));

    public Task<IQueryable<T>> WithDetailsAsync(params Expression<Func<T, object>>[] propertySelectors) => throw Nem(nameof(WithDetailsAsync));

    public IQueryable<T> WithDetails() => throw Nem(nameof(WithDetails));

    public IQueryable<T> WithDetails(params Expression<Func<T, object>>[] propertySelectors) => throw Nem(nameof(WithDetails));

    public Task<List<T>> GetPagedListAsync(int skipCount, int maxResultCount, string sorting, bool includeDetails = false,
        CancellationToken cancellationToken = default) => throw Nem(nameof(GetPagedListAsync));

    private static Exception Nem(string thanhVien)
        => new NotSupportedException($"`RepoLoy<{typeof(T).Name}>.{thanhVien}` không nằm trên đường đi của cổng điểm thưởng.");
}

/// <summary>
/// `IUnitOfWorkManager` giả: `Begin` dựng UoW mới (đặt làm `Current`), **ghi lại** `requiresNew`/`isTransactional`.
/// UoW con `Dispose` ⇒ `Current` trả về UoW ngoài.
/// </summary>
internal sealed class UowManagerLoy : IUnitOfWorkManager
{
    public IUnitOfWork? Current { get; set; }

    public List<(bool RequiresNew, bool IsTransactional)> LanBegin { get; } = [];

    public List<UowLoy> Uows { get; } = [];

    public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false)
    {
        LanBegin.Add((requiresNew, options.IsTransactional));
        var uow = new UowLoy(options) { Manager = this, Cha = Current as UowLoy };
        Current = uow;
        Uows.Add(uow);
        return uow;
    }

    /// <summary>Mở UoW "của chứng từ" (UoW gốc mà cổng chạy bên trong) — **không** tính vào `LanBegin`.</summary>
    public UowLoy MoUowChungTu()
    {
        var uow = new UowLoy(new AbpUnitOfWorkOptions { IsTransactional = true }) { Manager = this, Cha = Current as UowLoy };
        Current = uow;
        Uows.Add(uow);
        return uow;
    }

    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();

    public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

    public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();
}

/// <summary>
/// UoW giả có **sự kiện thật**: `OnCompleted` chạy khi `CompleteAsync`, `Failed` chạy khi `GiaLapThatBai`, `Disposed` chạy khi
/// `Dispose` — đúng 3 đường nhả khoá của `LoyaltyUowLockHolder` (arch §6.2).
/// </summary>
internal sealed class UowLoy : IUnitOfWork
{
    private readonly List<Func<Task>> _sauCommit = [];
    private EventHandler<UnitOfWorkFailedEventArgs>? _failed;
    private EventHandler<UnitOfWorkEventArgs>? _disposed;

    public UowLoy(IAbpUnitOfWorkOptions options) => Options = options;

    public UowManagerLoy? Manager { get; set; }

    public UowLoy? Cha { get; set; }

    public int SoLanLuu { get; private set; }

    /// <summary>Móc cho `SaveChangesAsync` (mô phỏng `AbpDbConcurrencyException`/lỗi ràng buộc nổ ở lần ghi duy nhất của cổng).</summary>
    public Func<Task>? KhiLuu { get; set; }

    /// <summary>Ép `OnCompleted` NÉM (mô phỏng đăng ký nhả khoá thất bại).</summary>
    public bool NemKhiDangKyOnCompleted { get; set; }

    public int SoOnCompletedDangKy => _sauCommit.Count;

    public int SoFailedDangKy { get; private set; }

    public int SoDisposedDangKy { get; private set; }

    public Guid Id { get; } = Guid.NewGuid();
    public Dictionary<string, object> Items { get; } = [];
    public IAbpUnitOfWorkOptions Options { get; }
    public IUnitOfWork? Outer => Cha;
    public bool IsReserved => false;
    public bool IsDisposed { get; private set; }
    public bool IsCompleted { get; private set; }
    public string? ReservationName => null;
    public IServiceProvider ServiceProvider { get; set; } = new ServiceCollection().BuildServiceProvider();

    public event EventHandler<UnitOfWorkFailedEventArgs>? Failed
    {
        add
        {
            SoFailedDangKy++;
            _failed += value;
        }
        remove => _failed -= value;
    }

    public event EventHandler<UnitOfWorkEventArgs>? Disposed
    {
        add
        {
            SoDisposedDangKy++;
            _disposed += value;
        }
        remove => _disposed -= value;
    }

    public void Initialize(AbpUnitOfWorkOptions options)
    {
    }

    public void SetOuter(IUnitOfWork? outer) => Cha = outer as UowLoy;

    public void Reserve(string reservationName) => throw new NotSupportedException();

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SoLanLuu++;
        if (KhiLuu is not null)
        {
            await KhiLuu();
        }
    }

    public async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        if (IsCompleted)
        {
            return;
        }

        IsCompleted = true;
        foreach (var action in _sauCommit.ToList())
        {
            await action();
        }
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void OnCompleted(Func<Task> handler)
    {
        if (NemKhiDangKyOnCompleted)
        {
            throw new InvalidOperationException("Đăng ký OnCompleted thất bại (giả lập).");
        }

        _sauCommit.Add(handler);
    }

    /// <summary>Mô phỏng UoW lỗi: bắn `Failed` rồi `Dispose` (đúng thứ tự ABP khi không `Complete`).</summary>
    public void GiaLapThatBai(Exception? loi = null)
    {
        _failed?.Invoke(this, new UnitOfWorkFailedEventArgs(this, loi ?? new InvalidOperationException("giả lập"), true));
        Dispose();
    }

    public void AddOrReplaceLocalEvent(UnitOfWorkEventRecord eventRecord, Predicate<UnitOfWorkEventRecord>? replacementPredicate = null)
    {
    }

    public void AddOrReplaceDistributedEvent(UnitOfWorkEventRecord eventRecord, Predicate<UnitOfWorkEventRecord>? replacementPredicate = null)
    {
    }

    public IDatabaseApi? FindDatabaseApi(string key) => null;

    public void AddDatabaseApi(string key, IDatabaseApi api) => throw new NotSupportedException();

    public IDatabaseApi GetOrAddDatabaseApi(string key, Func<IDatabaseApi> factory) => throw new NotSupportedException();

    public ITransactionApi? FindTransactionApi(string key) => null;

    public void AddTransactionApi(string key, ITransactionApi api) => throw new NotSupportedException();

    public ITransactionApi GetOrAddTransactionApi(string key, Func<ITransactionApi> factory) => throw new NotSupportedException();

    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        if (ReferenceEquals(Manager?.Current, this))
        {
            Manager!.Current = Cha;
        }

        _disposed?.Invoke(this, new UnitOfWorkEventArgs(this));
        GC.SuppressFinalize(this);
    }
}

/// <summary>Khoá phân tán giả: ghi tên + thời hạn chờ đã xin, đếm số lần nhả của TỪNG tay giữ; `LuonBan` ⇒ trả `null` (khoá bận).</summary>
internal sealed class KhoaLoy : IAbpDistributedLock
{
    public bool LuonBan { get; set; }

    /// <summary>Chỉ các khoá có tên trong tập này bận (khoá khác vẫn cấp) — mô phỏng "chỉ khoá `Reverse` bận".</summary>
    public HashSet<string> BanTheoTen { get; } = [];

    /// <summary>Móc chạy khi có người xin khoá (mô phỏng "người khác vừa tạo xong trong lúc ta chờ khoá").</summary>
    public Action<string>? KhiXin { get; set; }

    /// <summary>Ép `DisposeAsync` của tay giữ NÉM (mô phỏng Redis lỗi lúc nhả).</summary>
    public bool NemKhiNha { get; set; }

    public List<(string Ten, TimeSpan ChoToiDa)> DaXin { get; } = [];

    /// <summary>Nhật ký thứ tự chung (khoá + đọc khách) — khẳng định "khoá TRƯỚC khi đọc khách".</summary>
    public List<string>? NhatKy { get; set; }

    public List<Handle> TayGiu { get; } = [];

    public IEnumerable<string> TenDaXin => DaXin.Select(x => x.Ten);

    public int TongSoLanNha => TayGiu.Sum(h => h.SoLanNha);

    public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
    {
        DaXin.Add((name, timeout));
        NhatKy?.Add("khoa:" + name);
        KhiXin?.Invoke(name);

        if (LuonBan || BanTheoTen.Contains(name))
        {
            return Task.FromResult<IAbpDistributedLockHandle?>(null);
        }

        var h = new Handle(name, NemKhiNha);
        TayGiu.Add(h);
        return Task.FromResult<IAbpDistributedLockHandle?>(h);
    }

    internal sealed class Handle : IAbpDistributedLockHandle
    {
        private readonly bool _nem;

        public Handle(string ten, bool nem)
        {
            Ten = ten;
            _nem = nem;
        }

        public string Ten { get; }

        public int SoLanNha { get; private set; }

        public ValueTask DisposeAsync()
        {
            SoLanNha++;
            return _nem ? throw new InvalidOperationException("Redis lỗi lúc nhả (giả lập).") : ValueTask.CompletedTask;
        }
    }
}

/// <summary>
/// Bọc `CustomerLedger` THẬT: **đếm** số lần `GhiNhanBanHangAsync` và ghi đối số; có thể **ném** thay vì ghi hoặc **làm lệch** `Points`
/// sau khi ghi (mô phỏng sổ khách có lỗi lập trình ⇒ cổng phải ném `0014`).
/// </summary>
internal sealed class SoKhachLoy : ICustomerLedger
{
    private readonly ICustomerLedger _that;

    public SoKhachLoy(ICustomerLedger that) => _that = that;

    public List<(Guid? KhachId, decimal TienHang, decimal DiemTich, decimal DiemSuDung, decimal NoTang, string Nguon)> Cuoc { get; } = [];

    /// <summary>Gọi sau khi ghi thật — dùng để làm lệch `Points` của khách.</summary>
    public Func<Task>? SauKhiGhi { get; set; }

    /// <summary>Có đặt ⇒ NÉM thay vì ghi.</summary>
    public Exception? Nem { get; set; }

    public int SoLanGoi => Cuoc.Count;

    public async Task<bool> GhiNhanBanHangAsync(Guid? customerId, decimal tienHang, decimal diemTich, decimal diemSuDung, decimal noTang, string nguon)
    {
        Cuoc.Add((customerId, tienHang, diemTich, diemSuDung, noTang, nguon));
        if (Nem is not null)
        {
            throw Nem;
        }

        var kq = await _that.GhiNhanBanHangAsync(customerId, tienHang, diemTich, diemSuDung, noTang, nguon);
        if (SauKhiGhi is not null)
        {
            await SauKhiGhi();
        }

        return kq;
    }

    public List<(Guid? KhachId, decimal TienHang, decimal DiemTich, decimal DiemSuDung, decimal NoGiam, string Nguon)> CuocDao { get; } = [];

    public List<(Guid? KhachId, decimal TienHangTra, decimal DiemThuHoi, decimal NoGiam, string Nguon)> CuocTra { get; } = [];

    /// <summary>Tổng lời gọi ghi vào sổ khách (bán + đảo + trả) — bất biến "đúng 1 lần".</summary>
    public int TongSoLanGoi => Cuoc.Count + CuocDao.Count + CuocTra.Count;

    public Task<bool> DaoBanHangAsync(Guid? customerId, decimal tienHang, decimal diemTich, decimal diemSuDung, decimal noGiam, string nguon)
        => _that.DaoBanHangAsync(customerId, tienHang, diemTich, diemSuDung, noGiam, nguon);

    public Task<bool> GhiNhanTraHangAsync(Guid? customerId, decimal tienHangTra, decimal diemThuHoi, decimal noGiam, string nguon)
        => _that.GhiNhanTraHangAsync(customerId, tienHangTra, diemThuHoi, noGiam, nguon);

    public async Task<KetQuaDaoSoKhach?> DaoBanHangCoKetQuaAsync(Guid? customerId, decimal tienHang, decimal diemTich, decimal diemSuDung,
        decimal noGiam, string nguon)
    {
        CuocDao.Add((customerId, tienHang, diemTich, diemSuDung, noGiam, nguon));
        if (Nem is not null)
        {
            throw Nem;
        }

        var kq = await _that.DaoBanHangCoKetQuaAsync(customerId, tienHang, diemTich, diemSuDung, noGiam, nguon);
        if (SauKhiGhi is not null)
        {
            await SauKhiGhi();
        }

        return kq;
    }

    public async Task<KetQuaDaoSoKhach?> GhiNhanTraHangCoKetQuaAsync(Guid? customerId, decimal tienHangTra, decimal diemThuHoi, decimal noGiam,
        string nguon)
    {
        CuocTra.Add((customerId, tienHangTra, diemThuHoi, noGiam, nguon));
        if (Nem is not null)
        {
            throw Nem;
        }

        var kq = await _that.GhiNhanTraHangCoKetQuaAsync(customerId, tienHangTra, diemThuHoi, noGiam, nguon);
        if (SauKhiGhi is not null)
        {
            await SauKhiGhi();
        }

        return kq;
    }
}

/// <summary>Bọc `ICustomerDirectory` THẬT: ghi "khach" vào nhật ký thứ tự mỗi lần `TimTheoIdAsync`.</summary>
internal sealed class DirectoryGhi : ICustomerDirectory
{
    private readonly ICustomerDirectory _that;
    private readonly List<string> _nhatKy;

    public DirectoryGhi(ICustomerDirectory that, List<string> nhatKy)
    {
        _that = that;
        _nhatKy = nhatKy;
    }

    public int SoLanTimTheoId { get; private set; }

    public Task<CustomerDto?> TimTheoIdAsync(Guid customerId)
    {
        SoLanTimTheoId++;
        _nhatKy.Add("khach");
        return _that.TimTheoIdAsync(customerId);
    }

    public Task<CustomerDto?> TimTheoTaiKhoanAsync(Guid identityUserId) => _that.TimTheoTaiKhoanAsync(identityUserId);

    public Task<bool> ChoPhepGiaoDichAsync(Guid? customerId) => _that.ChoPhepGiaoDichAsync(customerId);
}

/// <summary>`ILogger` ghi lại mọi dòng log (mức + thông điệp đã format + exception) để khẳng định "chỉ log, không ném".</summary>
internal sealed class LogGhi<T> : ILogger<T>
{
    public List<(LogLevel Muc, string NoiDung, Exception? Loi, Dictionary<string, object?> Truong)> Dong { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        // Trường có cấu trúc (message template `{Ten}`) — khẳng định log đủ trường chứ không chỉ chuỗi.
        var truong = new Dictionary<string, object?>();
        if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
        {
            foreach (var kv in kvs)
            {
                truong[kv.Key] = kv.Value;
            }
        }

        Dong.Add((logLevel, formatter(state, exception), exception, truong));
    }
}

internal sealed class GuidLoy : IGuidGenerator
{
    public Guid Create() => Guid.NewGuid();
}

/// <summary>Lỗi giả có thuộc tính `SqlState` (Npgsql `PostgresException`/`NpgsqlException` cũng có) — resolver đọc bằng reflection.</summary>
internal sealed class LoiSqlGia : Exception
{
    public LoiSqlGia(string sqlState, Exception? inner = null) : base($"SQLSTATE {sqlState}", inner) => SqlState = sqlState;

    public string SqlState { get; }
}

/// <summary>Bộ dựng một "thế giới" đầy đủ cho cổng: repo in-memory + UoW/khoá giả + sổ khách THẬT.</summary>
internal sealed class MoiTruongCong
{
    public RepoLoy<LoyaltyProgramRule> Rules { get; } = new();
    public RepoLoy<LoyaltyPointCreditLot> Lots { get; } = new();
    public RepoLoy<LoyaltyRedemption> Redemptions { get; } = new();
    public RepoLoy<LoyaltyPointConsumption> Consumptions { get; } = new();
    public RepoLoy<LoyaltyPointLedgerEntry> Entries { get; } = new();
    public RepoLoy<LoyaltyAccount> Accounts { get; } = new();
    public RepoLoy<Customer> Khach { get; } = new();
    public RepoLoy<CustomerLevel> Cap { get; } = new();

    public UowManagerLoy UowManager { get; } = new();
    public KhoaLoy Khoa { get; } = new();
    public LogGhi<LoyaltyUowLockHolder> LogKhoa { get; } = new();
    public LogGhi<LoyaltyEarnGateway> LogCong { get; } = new();
    public ICurrentTenant Tenant { get; } = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);

    public SoKhachLoy SoKhach { get; }
    public ICustomerDirectory Directory { get; }

    /// <summary>Thứ tự sự kiện: `khoa:<tên>` (xin khoá) và `khach` (đọc khách qua directory).</summary>
    public List<string> NhatKy { get; } = [];
    public LoyaltyUowLockHolder GiuKhoa { get; }
    public LoyaltyAccountResolver Resolver { get; }
    public LoyaltyEarnGateway Cong { get; }

    /// <summary>UoW "của chứng từ" mà cổng chạy bên trong (đã đặt làm `Current`).</summary>
    public UowLoy Uow { get; }

    public MoiTruongCong()
    {
        SoKhach = new SoKhachLoy(new CustomerLedger(Khach, Cap, NullLogger<CustomerLedger>.Instance));
        Khoa.NhatKy = NhatKy;
        Directory = new DirectoryGhi(new CustomerDirectory(Khach, NullLogger<CustomerDirectory>.Instance), NhatKy);
        GiuKhoa = new LoyaltyUowLockHolder(Khoa, UowManager, LogKhoa);
        var guid = new GuidLoy();
        Resolver = new LoyaltyAccountResolver(Accounts, GiuKhoa, UowManager, guid, Tenant);
        Cong = new LoyaltyEarnGateway(
            Rules, Lots, Redemptions, Consumptions, Entries, Resolver, GiuKhoa, SoKhach, Directory, UowManager, guid, Tenant, LogCong);
        Uow = UowManager.MoUowChungTu();
    }

    /// <summary>Khách `Active` đã có `diem` điểm (đi qua đường ghi THẬT của domain).</summary>
    public Customer ThemKhach(decimal diem = 0m, string ten = "Nguyen Van A")
    {
        var k = new Customer(Guid.NewGuid(), ten, $"{Guid.NewGuid():N}@example.com", "0912345678");
        k.KichHoat();
        if (diem > 0m)
        {
            k.GhiNhanMuaHang(0m, diemTich: diem, diemSuDung: 0m, noTang: 0m);
        }

        Khach.Them(k);
        return k;
    }

    public LoyaltyProgramRule ThemRule(decimal rate = 0.0001m, int? expiryDays = null, DateOnly? from = null, DateOnly? to = null, bool active = true)
    {
        var r = LoyaltyTestKit.Rule(rate, expiryDays, from, to, active);
        Rules.Them(r);
        return r;
    }

    public LoyaltyAccount ThemTaiKhoan(Guid customerId)
    {
        var a = new LoyaltyAccount(Guid.NewGuid(), null, customerId);
        Accounts.Them(a);
        return a;
    }

    public LoyaltyPointCreditLot ThemLo(LoyaltyAccount a, decimal amount, DateTime? expires = null, DateTime? earned = null)
    {
        var lo = LoyaltyTestKit.Lot(amount, expires, earned, accountId: a.Id);
        Lots.Them(lo);
        return lo;
    }

    public static GhiNhanDiemBanLeInput Input(
        Guid? customerId,
        decimal tienHang = 100_000m,
        decimal diemSuDung = 0m,
        decimal noTang = 0m,
        string nguon = "POS:HD-001",
        DateTime? luc = null,
        Guid? billId = null)
        => new(customerId, billId ?? Guid.NewGuid(), tienHang, diemSuDung, noTang, nguon, luc ?? LoyaltyTestKit.Now);

    /// <summary>Tổng số lần ghi vào mọi repo của Loyalty (không tính repo khách) — khẳng định "0 ghi".</summary>
    public int TongGhiLoyalty =>
        Lots.TongSoLanGhi + Redemptions.TongSoLanGhi + Consumptions.TongSoLanGhi + Entries.TongSoLanGhi + Accounts.TongSoLanGhi;
}

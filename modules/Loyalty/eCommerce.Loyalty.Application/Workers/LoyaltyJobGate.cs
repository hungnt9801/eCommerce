using System.Globalization;
using System.Text.Json;
using eCommerce.Messaging.Idempotency;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>Kết quả một lượt qua <see cref="LoyaltyJobGate"/>.</summary>
public enum LoyaltyJobGateOutcome
{
    /// <summary>Đã chạy phần việc (có thể ném nếu phần việc ném).</summary>
    DaChay = 0,

    /// <summary>Khoá phân tán đang bận (instance khác đang chạy) ⇒ **SkipIfBusy**, KHÔNG chạy.</summary>
    BoQuaKhoaBan = 1,

    /// <summary>Kỳ này đã xử lý xong (idempotency `TraVeKetQuaCu`) ⇒ KHÔNG chạy lại.</summary>
    DaXuLyKyNay = 2,

    /// <summary>Guard idempotency chặn (`Messaging:0001`/`0002`) ⇒ KHÔNG chạy.</summary>
    BiChan = 3
}

/// <summary>
/// **CỔNG CHUNG CỦA HAI JOB ĐIỂM THƯỞNG**: (1) khoá phân tán job `SkipIfBusy` (`LoyaltyConsts.LockKeys.ExpireJob`/`OrphanReconcile`),
/// (2) idempotency theo kỳ qua <see cref="IIdempotencyGuard"/> (`LoyaltyExpire:{t}:{kỳ}` / `LoyaltyReconcile:{t}:{kỳ}` — chỉ namespace
/// `eCommerce.Messaging.Idempotency`, ngoại lệ B2 `D-490`), (3) liệt kê tenant (tắt filter `IMultiTenant` **có chủ** — job hệ thống phục vụ mọi tenant).
///
/// 📌 Phần việc `xuLy` chạy **không** trong UoW ngoài — mỗi job tự mở UoW `requiresNew` cho từng khách / từng lô tiêu.
/// </summary>
public class LoyaltyJobGate : ITransientDependency
{
    private readonly IAbpDistributedLock _khoa;
    private readonly IIdempotencyGuard _guard;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IDataFilter _boLoc;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly ILogger<LoyaltyJobGate> _logger;
    private readonly LoyaltyTelemetry? _telemetry;

    public LoyaltyJobGate(
        IAbpDistributedLock khoa,
        IIdempotencyGuard guard,
        IUnitOfWorkManager uowManager,
        IDataFilter boLoc,
        IAsyncQueryableExecuter thucThi,
        ILogger<LoyaltyJobGate> logger,
        LoyaltyTelemetry? telemetry = null)
    {
        _khoa = khoa;
        _guard = guard;
        _uowManager = uowManager;
        _boLoc = boLoc;
        _thucThi = thucThi;
        _logger = logger;
        _telemetry = telemetry;
    }

    /// <summary>`yyyy-MM-dd` (InvariantCulture) — định dạng **kỳ** dùng cho khoá job và khoá idempotency.</summary>
    public static string Ky(DateOnly ky) => ky.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Tên tenant dùng trong khoá idempotency (`"host"` khi `null`, khớp <c>LockKeys</c>).</summary>
    public static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? "host";

    /// <summary>
    /// Lấy khoá job (`SkipIfBusy`: bận ⇒ <see cref="LoyaltyJobGateOutcome.BoQuaKhoaBan"/>) rồi — nếu <paramref name="scopeIdempotency"/> khác `null` —
    /// chạy <paramref name="xuLy"/> dưới <see cref="IIdempotencyGuard"/> với khoá `{scope}:{tenant}:{kỳ}`; `null` ⇒ chạy trực tiếp (không ghi vết).
    /// </summary>
    public async Task<LoyaltyJobGateOutcome> ChayAsync(
        string tenJob,
        Guid? tenantId,
        DateOnly ky,
        string tenKhoa,
        string? scopeIdempotency,
        Func<Task<string?>> xuLy)
    {
        await using var giu = await _khoa.TryAcquireAsync(tenKhoa, LoyaltyConsts.LockKeys.Timings.JobWait);
        if (giu is null)
        {
            _logger.LogWarning(
                "JOB {Job}: bỏ lượt tenant {TenantId} kỳ {Ky} — khoá {Khoa} đang bận (SkipIfBusy). [LOY-JOB-SKIP]",
                tenJob, TenTenant(tenantId), Ky(ky), tenKhoa);

            // `lock_skipped_total` + `loyalty_expiry_job_skipped_total` (hết hạn) / `loyalty_orphan_redemption_total{skipped}` (mồ côi) — không ném (SRS §13).
            _telemetry?.JobBoQuaKhoaBan(tenJob);
            return LoyaltyJobGateOutcome.BoQuaKhoaBan;
        }

        if (scopeIdempotency is null)
        {
            await xuLy();
            return LoyaltyJobGateOutcome.DaChay;
        }

        var khoaIdem = IdempotencyKey.Cua(scopeIdempotency, $"{TenTenant(tenantId)}:{Ky(ky)}");

        // Payload CỐ ĐỊNH theo (tenant, kỳ): chạy lại cùng kỳ ⇒ `TraVeKetQuaCu` (không chạy lại); nội dung không đổi giữa các lần chạy.
        // 🚨 DEFECT-3a-1: `EfCoreIdempotencyStore` đọc LƯỜI (`GetQueryableAsync`) ⇒ guard PHẢI chạy trong một UoW còn sống. UoW `requiresNew` + KHÔNG transaction:
        // `ThemAsync`/`CapNhatAsync` dùng `autoSave: true` ⇒ bản ghi `DangXuLy`/`HoanThanh` commit NGAY (không đợi hết job) — `D-490`, handover N225 §5 #3.
        // Phần việc `xuLy` tự mở UoW `requiresNew` riêng cho từng khách / từng lô nên không phụ thuộc UoW này.
        IdempotencyOutcome ketQua;
        using (var uowGuard = _uowManager.Begin(requiresNew: true, isTransactional: false))
        {
            ketQua = await _guard.ThucThiAsync(
                khoaIdem,
                JsonSerializer.Serialize(new { tenant = TenTenant(tenantId), ky = Ky(ky) }),
                async _ => await xuLy());
            await uowGuard.CompleteAsync();
        }

        if (ketQua.LaPhatLai)
        {
            _logger.LogInformation(
                "JOB {Job}: tenant {TenantId} kỳ {Ky} đã xử lý trước đó (idempotency {Khoa}) — 0 việc lặp lại. [LOY-JOB-DAXONG]",
                tenJob, TenTenant(tenantId), Ky(ky), khoaIdem.ToString());
            return LoyaltyJobGateOutcome.DaXuLyKyNay;
        }

        if (ketQua.LaLoi)
        {
            _logger.LogWarning(
                "JOB {Job}: tenant {TenantId} kỳ {Ky} bị guard idempotency chặn ({Loai}/{Ma}) — không chạy. [LOY-JOB-CHAN]",
                tenJob, TenTenant(tenantId), Ky(ky), ketQua.Kind, ketQua.ErrorCode);
            return LoyaltyJobGateOutcome.BiChan;
        }

        return LoyaltyJobGateOutcome.DaChay;
    }

    /// <summary>
    /// Danh sách `TenantId` phân biệt của một truy vấn trên thực thể `IMultiTenant`. 🚨 Tắt filter tenant **có chủ**: job hệ thống phục vụ MỌI
    /// tenant, chỉ trả id tenant cho chính nó (không bao giờ ra client). UoW đọc đóng **trước** khi bên gọi `ICurrentTenant.Change`.
    /// </summary>
    public async Task<List<Guid?>> LietKeTenantAsync<TEntity>(
        IRepository<TEntity, Guid> repo,
        Func<IQueryable<TEntity>, IQueryable<Guid?>> chon)
        where TEntity : class, Volo.Abp.Domain.Entities.IEntity<Guid>, IMultiTenant
    {
        using var uow = _uowManager.Begin(requiresNew: true);
        using (_boLoc.Disable<IMultiTenant>())
        {
            var truyVan = await repo.GetQueryableAsync();
            var ds = await _thucThi.ToListAsync(chon(truyVan).Distinct());
            await uow.CompleteAsync();
            return ds;
        }
    }
}

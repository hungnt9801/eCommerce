using System.Text.Json;
using eCommerce.Customers;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **JOB HẾT HẠN ĐIỂM** (`LOY-001` `D10`, `BR-020`; `LOY-001-arch` §5.4/§5.3) — phần việc của <c>LoyaltyExpiryWorker</c> (1 lần/ngày, **TẮT** mặc định).
///
/// <list type="bullet">
/// <item>**Chỉ tenant có rule hiệu lực `PointExpiryDays &gt; 0`** (hôm nay theo giờ VN, `D-499`); seed `NULL` ⇒ 0 việc.</item>
/// <item>Mỗi tenant: khoá `LockKeys.ExpireJob(t, kỳ)` **SkipIfBusy** + idempotency `LoyaltyExpire:{t}:{kỳ}` (`kỳ` = ngày VN, `yyyy-MM-dd`) qua <see cref="LoyaltyJobGate"/>.</item>
/// <item>**UoW `requiresNew` MỖI KHÁCH**, giữ khoá **`Redeem` của khách** tới hết UoW (cùng khoá của mọi đường giảm lô — không chen vào giữa `redeem`/`void`/`adjust`).</item>
/// <item>Mỗi **lô đã hết hạn còn dư** (FIFO: `ExpiresAtUtc`, `EarnedAtUtc`, `Id`): `ICustomerLedger.DaoBanHangCoKetQuaAsync(diemTich = dư)` (đảo điểm qua **một cửa**, kẹp 0 không ném)
/// → đọc lại `Points` (`0014` nếu lệch) → bút toán **`Expire` `AmountDelta = −DiemDaDao`** (đúng CHECK dấu `&lt; 0`; `DiemDaDao = 0` ⇒ **không** ghi, giữ CHECK) + lô về `0`.
/// Unique lưới 2 `(TenantId, CreditLot, lotId, Expire)` chặn ghi trùng nếu khoá/idempotency cùng hỏng.</item>
/// </list>
/// 📌 Lỗi một khách **không** chặn khách khác (rollback riêng UoW khách đó, log `Error`); có lỗi ⇒ cuối tenant **ném** để guard ghi `ThatBai` (kỳ chưa "xong", lần chạy sau làm tiếp).
/// 📌 `Expire` KHÔNG kiểm `LoyaltyAccount.EnsureCanTransact` (điểm của tài khoản bị khoá vẫn hết hạn — chỉ cộng/tiêu mới bị chặn `0009`).
/// </summary>
public class LoyaltyExpiryJob : ITransientDependency
{
    public const string TenJob = "loyalty-expiry";
    public const string ScopeIdempotency = "LoyaltyExpire";

    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly IRepository<LoyaltyAccount, Guid> _taiKhoan;
    private readonly IRepository<LoyaltyPointCreditLot, Guid> _lots;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly LoyaltyJobGate _cong;
    private readonly LoyaltyUowLockHolder _locks;
    private readonly ICustomerLedger _soKhach;
    private readonly ICustomerDirectory _khach;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly ILogger<LoyaltyExpiryJob> _logger;

    public LoyaltyExpiryJob(
        IRepository<LoyaltyProgramRule, Guid> rules,
        IRepository<LoyaltyAccount, Guid> taiKhoan,
        IRepository<LoyaltyPointCreditLot, Guid> lots,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        LoyaltyJobGate cong,
        LoyaltyUowLockHolder locks,
        ICustomerLedger soKhach,
        ICustomerDirectory khach,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        ICurrentTenant tenant,
        IClock clock,
        IAsyncQueryableExecuter thucThi,
        ILogger<LoyaltyExpiryJob> logger)
    {
        _rules = rules;
        _taiKhoan = taiKhoan;
        _lots = lots;
        _entries = entries;
        _cong = cong;
        _locks = locks;
        _soKhach = soKhach;
        _khach = khach;
        _uowManager = uowManager;
        _guid = guid;
        _tenant = tenant;
        _clock = clock;
        _thucThi = thucThi;
        _logger = logger;
    }

    /// <summary>Một lượt chạy cho **mọi** tenant đủ điều kiện (lỗi tenant này không chặn tenant khác). Trả tổng số khách lỗi (để worker/test đo).</summary>
    public async Task<int> ChayAsync()
    {
        var luc = _clock.Now.ToUniversalTime();
        var ky = LoyaltyProgramRule.BusinessDateVn(luc);

        var tenants = await LietKeTenantCoHanAsync(ky);
        if (tenants.Count == 0)
        {
            _logger.LogInformation("JOB {Job}: không tenant nào có rule hiệu lực PointExpiryDays > 0 (kỳ {Ky}) — 0 việc.", TenJob, LoyaltyJobGate.Ky(ky));
            return 0;
        }

        var tongLoi = 0;
        foreach (var tenantId in tenants)
        {
            try
            {
                using (_tenant.Change(tenantId))
                {
                    var ketQua = await _cong.ChayAsync(
                        TenJob, tenantId, ky,
                        LoyaltyConsts.LockKeys.ExpireJob(tenantId, ky),
                        ScopeIdempotency,
                        () => XuLyTenantAsync(tenantId, ky, luc));
                    _logger.LogInformation("JOB {Job}: tenant {TenantId} kỳ {Ky} ⇒ {KetQua}.", TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky), ketQua);
                }
            }
            catch (Exception ex)
            {
                tongLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} kỳ {Ky} LỖI — các khách đã commit giữ nguyên; kỳ chưa đóng, lần chạy sau làm tiếp. [LOY-EXPIRE-LOI]",
                    TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky));
            }
        }

        return tongLoi;
    }

    /// <summary>Tenant có ít nhất một rule `IsActive` ∧ `PointExpiryDays &gt; 0` hiệu lực hôm nay (giờ VN). Rule xoá mềm bị filter loại.</summary>
    private Task<List<Guid?>> LietKeTenantCoHanAsync(DateOnly ngay)
        => _cong.LietKeTenantAsync(_rules, q => q
            .Where(r => r.IsActive && r.PointExpiryDays > 0 && r.EffectiveFrom <= ngay && (r.EffectiveTo == null || r.EffectiveTo > ngay))
            .Select(r => r.TenantId));

    private async Task<string?> XuLyTenantAsync(Guid? tenantId, DateOnly ky, DateTime luc)
    {
        // Tài khoản có ít nhất một lô đã hết hạn còn dư (đọc một lần; mỗi khách được đọc LẠI trong UoW riêng, dưới khoá).
        List<(Guid AccountId, Guid CustomerId)> canXuLy;
        using (var uow = _uowManager.Begin(requiresNew: true))
        {
            var lots = await _lots.GetQueryableAsync();
            var idTaiKhoan = await _thucThi.ToListAsync(lots
                .Where(l => l.ExpiresAtUtc != null && l.ExpiresAtUtc <= luc && l.RemainingAmount > 0m)
                .Select(l => l.AccountId)
                .Distinct());

            var taiKhoan = await _taiKhoan.GetQueryableAsync();
            var ds = await _thucThi.ToListAsync(taiKhoan.Where(a => idTaiKhoan.Contains(a.Id)).Select(a => new { a.Id, a.CustomerId }));
            canXuLy = ds.OrderBy(a => a.Id).Select(a => (a.Id, a.CustomerId)).ToList();
            await uow.CompleteAsync();
        }

        int khachXong = 0, khachLoi = 0, loHet = 0;
        decimal diemHet = 0m;
        foreach (var (accountId, customerId) in canXuLy)
        {
            try
            {
                var (lo, diem) = await HetHanMotKhachAsync(accountId, customerId, luc);
                khachXong++;
                loHet += lo;
                diemHet += diem;
            }
            catch (Exception ex)
            {
                khachLoi++;
                _logger.LogError(ex, "JOB {Job}: khách {KhachId} LỖI khi hết hạn điểm (rollback riêng khách này). [LOY-EXPIRE-KHACH]", TenJob, customerId);
            }
        }

        _logger.LogInformation(
            "JOB {Job}: tenant {TenantId} kỳ {Ky} — {KhachXong} khách xong, {KhachLoi} lỗi, {Lo} lô hết hạn, {Diem} điểm bị thu. [LOY-EXPIRE]",
            TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky), khachXong, khachLoi, loHet, diemHet);

        if (khachLoi > 0)
        {
            // Ném ⇒ guard ghi `ThatBai` (kỳ chưa đóng); khách đã commit giữ nguyên, khách lỗi sẽ làm lại lần sau (lô còn dư ⇒ vẫn được chọn).
            throw new InvalidOperationException($"{khachLoi}/{canXuLy.Count} khách lỗi khi hết hạn điểm (tenant {LoyaltyJobGate.TenTenant(tenantId)}, kỳ {LoyaltyJobGate.Ky(ky)}).");
        }

        return JsonSerializer.Serialize(new { khach = khachXong, lo = loHet, diem = diemHet });
    }

    /// <summary>UoW `requiresNew` + transactional **của một khách**: khoá `Redeem` trước mọi lần đọc → đọc LẠI lô hết hạn → giảm lô + ghi sổ khách + bút toán `Expire`.</summary>
    private async Task<(int Lo, decimal Diem)> HetHanMotKhachAsync(Guid accountId, Guid customerId, DateTime luc)
    {
        using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);

        // Khoá `Redeem` LẤY TRƯỚC mọi lần đọc khách/lô (DEFECT-1), giữ tới hết UoW (nhả sau commit/rollback). Bận quá hạn chờ ⇒ `0005` (khách này lỗi, lần sau làm tiếp).
        await _locks.GiuDenHetUowAsync(
            LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
            LoyaltyConsts.LockKeys.Timings.RedeemWait);

        var khach = await _khach.TimTheoIdAsync(customerId);
        if (khach is null)
        {
            _logger.LogWarning("JOB {Job}: khách {KhachId} không còn (xoá mềm) — bỏ qua, lô giữ nguyên. [LOY-EXPIRE-KHACH-MAT]", TenJob, customerId);
            return (0, 0m);
        }

        var taiKhoan = await _taiKhoan.GetAsync(accountId);
        var lots = (await _lots.GetListAsync(l =>
                l.AccountId == taiKhoan.Id && l.RemainingAmount > 0m && l.ExpiresAtUtc != null && l.ExpiresAtUtc <= luc))
            .OrderBy(l => l.ExpiresAtUtc).ThenBy(l => l.EarnedAtUtc).ThenBy(l => l.Id)
            .ToList();

        var diemTruoc = khach.Points;
        var loDoi = new List<LoyaltyPointCreditLot>();
        var tongThu = 0m;

        foreach (var lot in lots)
        {
            var thu = lot.ExpireRemaining(luc);
            if (thu <= 0m)
            {
                continue;
            }

            loDoi.Add(lot);

            // Sổ khách — ĐÚNG 1 LẦN mỗi lô (đảo `diemTich = thu`; kẹp 0 khi số dư khách < thu, KHÔNG ném — `D-45` ④).
            var ketQua = await _soKhach.DaoBanHangCoKetQuaAsync(
                             customerId, tienHang: 0m, diemTich: thu, diemSuDung: 0m, noGiam: 0m,
                             nguon: $"LOY-EXPIRE:{LoyaltyConsts.ReferenceTypes.IdOf(lot.Id)}")
                         ?? throw new InvalidOperationException("Sổ khách trả null cho khách có Id — hợp đồng ICustomerLedger bị vi phạm.");

            var diemSau = await LoyaltyWriteSupport.DocDiemSauGhiAsync(_khach, customerId);
            LoyaltyPointLedgerEntry.EnsureBalanceMatches(LoyaltyWriteSupport.LamTron(diemTruoc - ketQua.DiemDaDao), diemSau);

            if (ketQua.DiemDaDao <= 0m)
            {
                // Giữ `CHECK Expire < 0`: khách đã hết điểm ⇒ KHÔNG ghi bút toán; lô vẫn về 0 (đã hết hạn, sổ phụ phải đóng lại).
                _logger.LogWarning(
                    "JOB {Job}: khách {KhachId} lô {LoId} hết hạn {Thu} điểm nhưng sổ khách không còn điểm để thu — 0 bút toán Expire, lô về 0. [LOY-EXPIRE-KEP0]",
                    TenJob, customerId, lot.Id, thu);
            }
            else
            {
                if (ketQua.DiemDaDao < thu)
                {
                    _logger.LogWarning(
                        "JOB {Job}: khách {KhachId} lô {LoId} hết hạn {Thu} điểm nhưng chỉ thu được {DaDao} (số dư khách chạm 0) — sổ lô lệch cần đối soát. [LOY-RECON]",
                        TenJob, customerId, lot.Id, thu, ketQua.DiemDaDao);
                }

                await _entries.InsertAsync(LoyaltyPointLedgerEntry.Create(
                    _guid.Create(), taiKhoan.TenantId, taiKhoan.Id, customerId,
                    LoyaltyLedgerEntryType.Expire, -ketQua.DiemDaDao, diemSau,
                    LoyaltyConsts.ReferenceTypes.CreditLot, LoyaltyConsts.ReferenceTypes.IdOf(lot.Id), null, luc));
            }

            tongThu += ketQua.DiemDaDao;
            diemTruoc = diemSau;
        }

        if (loDoi.Count > 0)
        {
            await _lots.UpdateManyAsync(loDoi);
        }

        await uow.SaveChangesAsync();
        await uow.CompleteAsync();

        return (loDoi.Count, tongThu);
    }
}

using eCommerce.Kernel.Data;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **LẤY HOẶC TẠO `LoyaltyAccount` LƯỜI** (`LOY-001-arch` §3.1 "Quy tắc chung") — dùng chung cho mọi method của cổng.
///
/// <list type="number">
/// <item>Đọc **không khoá** trước (đường nóng: khách đã có tài khoản ⇒ 0 khoá, 0 ghi).</item>
/// <item>Chưa có ⇒ giữ khoá `Account(t,c)` **tới hết UoW** rồi đọc lại (double-check) và mới tạo.</item>
/// <item>Tạo trong **UoW riêng** (`requiresNew`): `23505` của unique `(TenantId, CustomerId)` làm **hỏng cả transaction**
/// PostgreSQL ("current transaction is aborted") nên **không thể** đọc lại trong UoW của chứng từ. UoW riêng commit/rollback
/// độc lập ⇒ nuốt đúng **một** loại lỗi (`23505` = người khác vừa tạo) rồi đọc lại tài khoản của họ.</item>
/// </list>
/// 📌 Hệ quả cố ý: tài khoản `Active` vừa tạo **không** rollback theo hoá đơn (đăng ký không mang tiền/điểm; tạo lại vô hại).
/// </summary>
public class LoyaltyAccountResolver : ITransientDependency
{
    private readonly IRepository<LoyaltyAccount, Guid> _taiKhoan;
    private readonly LoyaltyUowLockHolder _khoa;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _tenant;

    public LoyaltyAccountResolver(
        IRepository<LoyaltyAccount, Guid> taiKhoan,
        LoyaltyUowLockHolder khoa,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        ICurrentTenant tenant)
    {
        _taiKhoan = taiKhoan;
        _khoa = khoa;
        _uowManager = uowManager;
        _guid = guid;
        _tenant = tenant;
    }

    /// <summary>Trả tài khoản (đã được theo dõi trong UoW hiện tại). **Không** kiểm trạng thái — người gọi gọi `EnsureCanTransact()`.</summary>
    public async Task<LoyaltyAccount> LayHoacTaoAsync(Guid customerId)
    {
        if (customerId == Guid.Empty)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("field", nameof(customerId));
        }

        var taiKhoan = await DocAsync(customerId);
        if (taiKhoan is not null)
        {
            return taiKhoan;
        }

        await _khoa.GiuDenHetUowAsync(
            LoyaltyConsts.LockKeys.Account(_tenant.Id, customerId),
            LoyaltyConsts.LockKeys.Timings.DefaultWait);

        taiKhoan = await DocAsync(customerId);
        if (taiKhoan is not null)
        {
            return taiKhoan;
        }

        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);
            await _taiKhoan.InsertAsync(new LoyaltyAccount(_guid.Create(), _tenant.Id, customerId), autoSave: true);
            await uow.CompleteAsync();
        }
        catch (Exception ex) when (LaViPhamDuyNhat(ex))
        {
            // Người khác vừa tạo (khoá `Account` không che được mọi tiến trình/khoá hết hạn) ⇒ đọc lại bên dưới.
        }

        return await DocAsync(customerId)
            ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);
    }

    private Task<LoyaltyAccount?> DocAsync(Guid customerId)
        => _taiKhoan.FirstOrDefaultAsync(x => x.CustomerId == customerId);

    /// <summary>
    /// `23505` ở bất kỳ lớp `InnerException` nào. Đọc `SqlState` bằng **reflection** để `Loyalty.Application` không phải
    /// tham chiếu Npgsql (module trung lập provider — khuôn mapping `NullsDistinctAnnotation`).
    /// </summary>
    private static bool LaViPhamDuyNhat(Exception? ex)
    {
        for (var i = 0; ex is not null && i < 10; i++, ex = ex.InnerException)
        {
            var sqlState = ex.GetType().GetProperty("SqlState")?.GetValue(ex) as string;
            if (ViPhamRangBuocDb.LaViPhamDuyNhat(sqlState))
            {
                return true;
            }
        }

        return false;
    }
}

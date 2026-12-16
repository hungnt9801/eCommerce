using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Kết quả tra ánh xạ (<c>D-550</c>): trạng thái nội bộ + cờ <c>IsConfirmedByCarrier</c> của CÙNG MỘT dòng hiệu lực. Webhook chỉ dùng <see cref="InternalStatus"/>;
/// đối soát đọc cờ khi đích là <c>Delivered</c>/<c>Returned</c> (cờ <c>false</c> ⇒ không được là "xác nhận cuối").
/// </summary>
public sealed record CarrierStatusResolution(ShipmentStatus InternalStatus, bool IsConfirmedByCarrier);

/// <summary>
/// Tra <b>mã trạng thái thô của hãng → trạng thái nội bộ</b> (<c>SHP-002-arch</c> §5.2 bước 4; D6/BR-009 — ánh xạ là DỮ LIỆU <c>ShpCarrierStatusMappings</c>, không hard-code).
/// Thứ tự: dòng của <b>tenant hiện tại</b> trước; không có ⇒ dòng <b>dùng chung</b> (<c>TenantId = null</c>) đọc trong <c>ICurrentTenant.Change(null)</c> (B5 — 0 <c>IgnoreQueryFilters()</c>).
/// Hiệu lực <c>EffectiveFrom ≤ ngày(atUtc) &lt; EffectiveTo</c> (<c>EffectiveTo = null</c> ⇒ không hạn) theo lịch <b>UTC</b> (S11, TC-52) — cùng luật <see cref="CarrierStatusMapping.IsEffectiveOn"/>.
/// Nhiều dòng cùng hiệu lực (khung chồng) ⇒ lấy dòng <c>EffectiveFrom</c> MUỘN NHẤT. Hàm chỉ ĐỌC — bên gọi cung cấp UoW; không ghi, không ném khi không ánh xạ được (trả <c>null</c> ⇒ <c>0210</c> do bên gọi).
/// </summary>
public class CarrierStatusMapper : ITransientDependency
{
    private readonly IRepository<CarrierStatusMapping, Guid> _mappings;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ICurrentTenant _currentTenant;

    public CarrierStatusMapper(IRepository<CarrierStatusMapping, Guid> mappings, IAsyncQueryableExecuter exec, ICurrentTenant currentTenant)
    {
        _mappings = mappings;
        _exec = exec;
        _currentTenant = currentTenant;
    }

    /// <param name="providerCode">Mã hãng của dòng sự kiện (<c>ShpShipmentEvents.ProviderCode</c>).</param>
    /// <param name="providerStatusCode">Mã trạng thái thô của hãng (khớp CHÍNH XÁC, phân biệt hoa/thường như cột).</param>
    /// <param name="atUtc"><c>ProviderOccurredAtUtc ?? ReceivedAtUtc</c> — chỉ lấy ngày UTC.</param>
    /// <returns>Trạng thái nội bộ + cờ xác nhận cuối của dòng hiệu lực được chọn; <c>null</c> khi không có dòng hiệu lực (cả tenant lẫn dùng chung).</returns>
    /// <exception cref="ArgumentException"><paramref name="atUtc"/> có <see cref="DateTimeKind.Local"/> (lệch ngày theo múi giờ máy); mã rỗng.</exception>
    public async Task<CarrierStatusResolution?> ResolveAsync(string providerCode, string providerStatusCode, DateTime atUtc, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerStatusCode);
        if (atUtc.Kind == DateTimeKind.Local)
            throw new ArgumentException("Thời điểm phải là UTC (không Local).", nameof(atUtc));

        var day = DateOnly.FromDateTime(atUtc);

        // (1) Tenant hiện tại (host ⇒ chính là phạm vi dùng chung, không cần đọc lần hai).
        var own = await FindAsync(providerCode, providerStatusCode, day, cancellationToken);
        if (own is not null || _currentTenant.Id is null)
            return own;

        // (2) Dòng dùng chung — Change(null) thay cho IgnoreQueryFilters() (B5).
        using (_currentTenant.Change(null))
        {
            return await FindAsync(providerCode, providerStatusCode, day, cancellationToken);
        }
    }

    private async Task<CarrierStatusResolution?> FindAsync(string providerCode, string providerStatusCode, DateOnly day, CancellationToken ct)
    {
        var query = (await _mappings.GetQueryableAsync())
            .Where(m => m.ProviderCode == providerCode
                        && m.ProviderStatusCode == providerStatusCode
                        && m.EffectiveFrom <= day
                        && (m.EffectiveTo == null || day < m.EffectiveTo))
            .OrderByDescending(m => m.EffectiveFrom)
            .Select(m => new CarrierStatusResolution(m.InternalStatus, m.IsConfirmedByCarrier));
        return await _exec.FirstOrDefaultAsync(query, ct);
    }
}

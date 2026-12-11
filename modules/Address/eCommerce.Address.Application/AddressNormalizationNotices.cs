using System.Diagnostics;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;

namespace eCommerce.Address;

/// <summary>
/// Sự kiện thông báo của sổ cái chuẩn hoá (không PII) — dùng chung cho đường chuẩn hoá và đường review.
/// Phải gọi bên trong UoW ghi dòng sổ.
/// </summary>
internal static class AddressNormalizationNotices
{
    public static string CorrelationId(IGuidGenerator guid)
        => Activity.Current?.Id is { Length: <= AddressNormalizationLedgerEntry.DoDaiCorrelationId } id
            ? id
            : guid.Create().ToString("N");

    public static Task ThanhCongAsync(
        IDistributedEventBus bus, AddressNormalizationLedgerEntry banGhi, Address ketQua, Guid? nguonId)
        => bus.PublishAsync(
            new AddressNormalizedEto
            {
                TenantId = banGhi.TenantId,
                AggregateId = ketQua.Id,
                AggregateVersion = ketQua.ConcurrencyStamp,
                SourceEntityType = banGhi.SourceEntityType,
                SourceEntityId = banGhi.SourceEntityId,
                ProvinceCode = banGhi.ToProvinceCode!,
                WardCode = banGhi.ToWardCode!,
                SchemaVersion = banGhi.ToSchemaVersion!.Value,
                MappingImportId = banGhi.MappingImportId,
                Method = banGhi.Method.ToString(),
                OldAddressId = ketQua.Id == nguonId ? null : nguonId,
                NewAddressId = ketQua.Id,
                LedgerId = banGhi.Id
            },
            onUnitOfWorkComplete: true,
            useOutbox: true);

    public static Task ThatBaiAsync(IDistributedEventBus bus, AddressNormalizationLedgerEntry banGhi)
        => bus.PublishAsync(
            new AddressNormalizationFailedEto
            {
                TenantId = banGhi.TenantId,
                SourceEntityId = banGhi.SourceEntityId,
                Outcome = banGhi.Outcome.ToString(),
                ReasonCode = banGhi.ReasonCode?.ToString(),
                LedgerId = banGhi.Id
            },
            onUnitOfWorkComplete: true,
            useOutbox: true);
}

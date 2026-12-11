using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Address;

/// <summary>
/// **Chuỗi địa chỉ tự do** của một dòng sổ cái (`ADDR-003` §5.2, `D-105`) — tách khỏi ledger để **xoá được**.
/// WP-19 chỉ INSERT và đọc (đường xoá = Q21, chưa chốt).
/// </summary>
public class AddressNormalizationInputText : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    /// <summary>Dòng ledger sở hữu chuỗi (soft ref, không FK).</summary>
    public Guid LedgerId { get; private set; }

    public string? RawText { get; private set; }

    public string? StreetLine { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    protected AddressNormalizationInputText()
    {
    }

    /// <summary>
    /// Một cửa tạo: cả hai chuỗi rỗng sau chuẩn hoá ⇒ `null` (**không** INSERT, `HasFreeText = false`).
    /// Quá độ dài ⇒ NÉM `0105`.
    /// </summary>
    public static AddressNormalizationInputText? TaoNeuCo(
        Guid ledgerId,
        string? rawText,
        string? streetLine,
        DateTime createdAtUtc,
        Guid? tenantId = null,
        Guid? id = null)
    {
        var (raw, street) = AddressInputNormalizer.ChuanHoaChuoiTuDo(rawText, streetLine);

        if (raw is null && street is null)
        {
            return null;
        }

        return new AddressNormalizationInputText
        {
            Id = id ?? Guid.NewGuid(),
            TenantId = tenantId,
            LedgerId = NormalizationGuards.KhacRong(ledgerId, nameof(ledgerId)),
            RawText = raw,
            StreetLine = street,
            CreatedAtUtc = NormalizationGuards.Utc(createdAtUtc)
        };
    }
}

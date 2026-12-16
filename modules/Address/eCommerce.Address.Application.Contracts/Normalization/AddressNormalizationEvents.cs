using eCommerce.Kernel.Events;

namespace eCommerce.Address;

// Cả 3 là sự kiện THÔNG BÁO (`D-455`): ledger + bảng lô là nguồn sự thật. Không PII.

[Serializable]
public class AddressNormalizedEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;

    public Guid? TenantId { get; set; }

    public Guid AggregateId { get; set; }

    public string? AggregateVersion { get; set; }

    public string SourceEntityType { get; set; } = default!;

    public Guid SourceEntityId { get; set; }

    public string ProvinceCode { get; set; } = default!;

    public string WardCode { get; set; } = default!;

    public int SchemaVersion { get; set; }

    public Guid? MappingImportId { get; set; }

    public string Method { get; set; } = default!;

    public Guid? OldAddressId { get; set; }

    public Guid? NewAddressId { get; set; }

    public Guid LedgerId { get; set; }
}

/// <summary>**Không** mang `Candidates` — consumer đọc qua API.</summary>
[Serializable]
public class AddressNormalizationFailedEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public Guid? TenantId { get; set; }

    public Guid SourceEntityId { get; set; }

    public string Outcome { get; set; } = default!;

    public string? ReasonCode { get; set; }

    public Guid LedgerId { get; set; }
}

[Serializable]
public class AddressUnitMappingsImportedEto : INotificationEvent
{
    public Guid ImportId { get; set; }

    public int[] FromSchemaVersion { get; set; } = [];

    public int[] ToSchemaVersion { get; set; } = [];
}

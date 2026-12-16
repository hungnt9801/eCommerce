namespace eCommerce.Address;

/// <summary>Khoá idempotency ghi vào ledger — **ổn định**, do server dựng (`ADDR-003-arch` §6.3).</summary>
public static class AddressNormalizationKeys
{
    public static string Normalize(Guid? tenantId, Guid sourceEntityId, string inputHash)
        => $"Address:Normalize:{tenantId?.ToString() ?? "host"}:{sourceEntityId}:{inputHash}";

    /// <summary>Khoá riêng của ca đầu vào sai — không chiếm khoá của ca hợp lệ.</summary>
    public static string NormalizeInvalid(Guid? tenantId, Guid sourceEntityId, string inputHash)
        => $"{Normalize(tenantId, sourceEntityId, inputHash)}:Invalid";

    public static string ReviewDecision(Guid reviewLedgerId) => $"Address:Review:{reviewLedgerId}:Decision";

    public static string ReNormalize(Guid mappingImportId, Guid addressId)
        => $"Address:ReNormalize:{mappingImportId}:{addressId}";

    public static string Batch(string batchId, Guid addressId) => $"Address:Batch:{batchId}:{addressId}";
}

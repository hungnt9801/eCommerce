using eCommerce.ShippingHub.Cod;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.ShippingHub.Shipments;

/// <inheritdoc cref="ICodLedgerReader"/>
/// <remarks>
/// Mỗi method MỘT câu SQL: join <c>ShpShipments</c> ⋈ <c>ShpCodRecords</c> trên <c>(TenantId, ShipmentId)</c>, data filter tenant áp cho cả hai vế.
/// Chiếu thẳng ra các cột cần đọc ⇒ không entity nào bị theo dõi thay đổi.
/// </remarks>
public class CodLedgerReader : ICodLedgerReader, ITransientDependency
{
    /// <summary>Trần một trang (theo kỳ) và một lô mã (theo mã).</summary>
    private const int MaxBatchSize = 1000;

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IAsyncQueryableExecuter _exec;

    public CodLedgerReader(IRepository<Shipment, Guid> shipments, IRepository<ShipmentCodRecord, Guid> codRecords, IAsyncQueryableExecuter exec)
    {
        _shipments = shipments;
        _codRecords = codRecords;
        _exec = exec;
    }

    public async Task<CodLedgerPageDto> GetConfirmedDeliveredPageAsync(GetCodLedgerPageInput input, CancellationToken ct = default)
    {
        Validate(input);
        var (carrierCode, fromUtc, toUtc, pageSize) = (input.CarrierCode, input.FromUtc, input.ToUtc, input.PageSize);

        var shipments = (await _shipments.GetQueryableAsync())
            .Where(s => s.ProviderCode == carrierCode && s.Status == ShipmentStatus.Delivered
                        && s.ConfirmedAtUtc != null && s.ConfirmedAtUtc >= fromUtc && s.ConfirmedAtUtc < toUtc);
        if (input is { AfterConfirmedAtUtc: { } afterUtc, AfterShipmentId: { } afterId })
        {
            // Keyset: dòng mới xác nhận giữa hai lần gọi không làm trang sau lặp/sót. So `uuid` do DB quyết.
            shipments = shipments.Where(s => s.ConfirmedAtUtc > afterUtc || (s.ConfirmedAtUtc == afterUtc && s.Id.CompareTo(afterId) > 0));
        }

        var records = (await _codRecords.GetQueryableAsync()).Where(r => r.Amount > 0m && r.Status != ShipmentCodRecordStatus.Cancelled);

        var rows = await _exec.ToListAsync(
            Join(shipments, records).OrderBy(x => x.ConfirmedAtUtc).ThenBy(x => x.ShipmentId).Take(pageSize + 1), // +1 dòng chỉ để đặt HasMore
            ct);

        return new CodLedgerPageDto { Items = rows.Take(pageSize).Select(ToDto).ToList(), HasMore = rows.Count > pageSize };
    }

    public async Task<IReadOnlyList<CodLedgerEntryDto>> GetByTrackingCodesAsync(GetCodLedgerByTrackingCodesInput input, CancellationToken ct = default)
    {
        var codes = Validate(input);
        var carrierCode = input.CarrierCode;

        // KHÔNG lọc trạng thái/xác nhận/số tiền (D-563): lọc ở đây biến dòng file của vận đơn huỷ/COD 0 thành "thiếu trong sổ" giả.
        var shipments = (await _shipments.GetQueryableAsync())
            .Where(s => s.ProviderCode == carrierCode && s.ProviderTrackingCode != null && codes.Contains(s.ProviderTrackingCode));

        var rows = await _exec.ToListAsync(
            Join(shipments, await _codRecords.GetQueryableAsync()).OrderBy(x => x.TrackingCode).ThenBy(x => x.ShipmentId),
            ct);

        return rows.Select(ToDto).ToList();
    }

    private static IQueryable<Row> Join(IQueryable<Shipment> shipments, IQueryable<ShipmentCodRecord> records)
        => shipments.Join(
            records,
            s => new { s.TenantId, ShipmentId = s.Id },
            r => new { r.TenantId, r.ShipmentId },
            (s, r) => new Row
            {
                ShipmentId = s.Id,
                OrderId = s.OrderId,
                TrackingCode = s.ProviderTrackingCode,
                Amount = r.Amount,
                Currency = r.Currency,
                Status = r.Status,
                ConfirmedAtUtc = s.ConfirmedAtUtc,
            });

    private static CodLedgerEntryDto ToDto(Row row) => new()
    {
        ShipmentId = row.ShipmentId,
        OrderId = row.OrderId,
        // Vận đơn đã giao mà không có mã hãng là dữ liệu không thể có ⇒ fail-closed, không trả chuỗi rỗng.
        TrackingCode = row.TrackingCode ?? throw new InvalidOperationException($"Vận đơn {row.ShipmentId} trong sổ COD không có mã vận đơn của hãng."),
        CodAmountMinorUnits = ShippingMoney.ToVndMinorUnits(row.Amount),
        Currency = row.Currency,
        Status = row.Status,
        ConfirmedAtUtc = row.ConfirmedAtUtc,
    };

    private static void Validate(GetCodLedgerPageInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureCarrierCode(input.CarrierCode);
        EnsureUtc(input.FromUtc, nameof(input.FromUtc));
        EnsureUtc(input.ToUtc, nameof(input.ToUtc));
        if (input.FromUtc >= input.ToUtc)
            throw new ArgumentException("FromUtc phải nhỏ hơn ToUtc.", nameof(input));
        if (input.AfterConfirmedAtUtc.HasValue != input.AfterShipmentId.HasValue)
            throw new ArgumentException("AfterConfirmedAtUtc và AfterShipmentId phải cùng có hoặc cùng trống.", nameof(input));
        if (input.AfterConfirmedAtUtc is { } afterUtc)
            EnsureUtc(afterUtc, nameof(input.AfterConfirmedAtUtc));
        if (input.PageSize is < 1 or > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(input), input.PageSize, $"PageSize phải trong [1, {MaxBatchSize}].");
    }

    /// <returns>Bản chụp danh sách mã đã kiểm — câu truy vấn dùng đúng bản này.</returns>
    private static string[] Validate(GetCodLedgerByTrackingCodesInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureCarrierCode(input.CarrierCode);
        ArgumentNullException.ThrowIfNull(input.TrackingCodes, nameof(input));

        var codes = input.TrackingCodes.ToArray();
        if (codes.Length is < 1 or > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(input), codes.Length, $"Số mã vận đơn phải trong [1, {MaxBatchSize}].");
        if (codes.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > ShippingHubConsts.ProviderTrackingCodeMaxLength))
            throw new ArgumentException($"Mã vận đơn không được trống hay dài quá {ShippingHubConsts.ProviderTrackingCodeMaxLength} ký tự.", nameof(input));
        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
            throw new ArgumentException("Mã vận đơn không được trùng.", nameof(input));

        return codes;
    }

    private static void EnsureCarrierCode(string carrierCode)
    {
        if (string.IsNullOrWhiteSpace(carrierCode) || carrierCode.Length > ShippingHubConsts.ProviderCodeMaxLength)
            throw new ArgumentException($"CarrierCode bắt buộc, tối đa {ShippingHubConsts.ProviderCodeMaxLength} ký tự.", nameof(carrierCode));
    }

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException($"{name} phải có Kind = Utc.", name);
    }

    private sealed class Row
    {
        public Guid ShipmentId { get; init; }
        public Guid OrderId { get; init; }
        public string? TrackingCode { get; init; }
        public decimal Amount { get; init; }
        public string Currency { get; init; } = default!;
        public ShipmentCodRecordStatus Status { get; init; }
        public DateTime? ConfirmedAtUtc { get; init; }
    }
}

using eCommerce.Kernel.Money;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Lệch</b> phát hiện khi đối soát / xử lý webhook (<c>ShpDiscrepancies</c> — <c>shp-002</c> §5.2, BR-013). <c>ShipmentId</c> NOT NULL (<c>D-536</c> AQ4), FK <b>trong</b> module
/// (<c>Restrict</c>, cấu hình EF ở <c>W21-2b</c>) — entity KHÔNG có navigation (B1/M3). Chống trùng: unique <c>(TenantId, ShipmentId, Kind, RunId)</c> + partial
/// <c>(TenantId, ShipmentId, Kind) WHERE ResolvedAtUtc IS NULL</c>; thấy lại lệch đang mở ⇒ <see cref="MarkSeen"/> (không dòng mới, không ETO).
/// 💰 Tiền là <c>decimal</c> <c>numeric(18,4)</c> + <c>char(3)</c> RIÊNG cho mỗi số (<c>Currency</c> ↔ <c>ExpectedAmount</c>, <c>ActualCurrency</c> ↔ <c>ActualAmount</c> — <c>D-544</c> Q5); so qua <see cref="Money"/> (<see cref="ShipmentCodComparer"/>, BR-007) — CẤM <c>==</c> trên <c>decimal</c> trần.
/// </summary>
public class ShipmentDiscrepancy : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ShipmentId { get; private set; }

    /// <summary>Khoá chạy lại: job <c>yyyyMMddHHmm</c> · <c>man:yyyyMMddHHmm</c> · <c>evt:{eventId}</c> (<see cref="ShipmentEventKeys"/>).</summary>
    public string RunId { get; private set; } = default!;

    public ShipmentDiscrepancyKind Kind { get; private set; }

    /// <summary>Trạng thái ta đang giữ (<c>WebhookOnly</c>: <c>PendingConfirmStatus</c> vừa xoá — <c>D-544</c> Q4 (3)).</summary>
    public ShipmentStatus ExpectedStatus { get; private set; }

    /// <summary>
    /// Trạng thái hãng trả (đã ánh xạ); <c>null</c> = KHÔNG biết (<c>D-544</c> Q4 — cấm giá trị giả). Bắt buộc cho <c>StatusMismatch</c>/<c>WebhookOnly</c>;
    /// <c>UnmappedStatusCode</c> ghi <c>null</c> (mã thô truy qua dòng sự kiện <c>evt:{eventId}</c>).
    /// </summary>
    public ShipmentStatus? ActualStatus { get; private set; }

    /// <summary>COD ta đang giữ — loại tiền ở <see cref="Currency"/>.</summary>
    public decimal? ExpectedAmount { get; private set; }

    /// <summary>COD hãng báo — loại tiền ở <see cref="ActualCurrency"/> (KHÔNG mượn <see cref="Currency"/>, <c>D-544</c> Q5).</summary>
    public decimal? ActualAmount { get; private set; }

    /// <summary>Loại tiền (ISO-4217) của <see cref="ExpectedAmount"/> (ta).</summary>
    public string? Currency { get; private set; }

    /// <summary>Loại tiền (ISO-4217, <c>char(3)</c>) của <see cref="ActualAmount"/> (hãng). Khác <see cref="Currency"/> ⇒ vẫn là <c>AmountMismatch</c>, KHÔNG quy đổi (<c>D-544</c> Q5).</summary>
    public string? ActualCurrency { get; private set; }
    public DateTime DetectedAtUtc { get; private set; }
    public DateTime LastSeenAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }

    /// <summary>Cách xử lý — <b>đã che</b> (bên ghi chịu trách nhiệm).</summary>
    public string? ResolutionNote { get; private set; }

    protected ShipmentDiscrepancy()
    {
    }

    /// <summary>Lệch mới (chưa xử lý), <c>LastSeenAtUtc = DetectedAtUtc</c>.</summary>
    /// <exception cref="ArgumentException"><paramref name="shipmentId"/> rỗng; <paramref name="runId"/> rỗng/&gt; 40; enum lạ; <paramref name="kind"/> = <c>UnmatchedEvent</c>
    /// (giữ chỗ, v1 KHÔNG ghi — <c>D-536</c> AQ4, TC-50); <c>StatusMismatch</c>/<c>WebhookOnly</c> thiếu <paramref name="actualStatus"/> (<c>D-544</c> Q4);
    /// có <paramref name="expectedAmount"/> mà thiếu/sai <paramref name="currency"/>; có <paramref name="actualAmount"/> mà thiếu/sai <paramref name="actualCurrency"/>
    /// (KHÔNG mượn <paramref name="currency"/> — <c>D-544</c> Q5); <c>AmountMismatch</c> thiếu một trong hai số tiền.</exception>
    public ShipmentDiscrepancy(
        Guid id,
        Guid? tenantId,
        Guid shipmentId,
        string runId,
        ShipmentDiscrepancyKind kind,
        ShipmentStatus expectedStatus,
        ShipmentStatus? actualStatus,
        decimal? expectedAmount,
        decimal? actualAmount,
        string? currency,
        string? actualCurrency,
        DateTime detectedAtUtc) : base(id)
    {
        if (shipmentId == Guid.Empty)
            throw new ArgumentException("ShipmentId bắt buộc (D-536 AQ4).", nameof(shipmentId));
        ShippingHubGuard.DefinedEnum(kind, nameof(kind));
        if (kind == ShipmentDiscrepancyKind.UnmatchedEvent)
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "UnmatchedEvent giữ chỗ — v1 không ghi dòng lệch cho sự kiện không khớp (D-536 AQ4).");
        ShippingHubGuard.DefinedEnum(expectedStatus, nameof(expectedStatus));
        if (actualStatus is { } st)
            ShippingHubGuard.DefinedEnum(st, nameof(actualStatus));
        else if (kind is ShipmentDiscrepancyKind.StatusMismatch or ShipmentDiscrepancyKind.WebhookOnly)
            throw new ArgumentException($"{kind} bắt buộc ActualStatus (trạng thái hãng đã ánh xạ — D-544 Q4, cấm giá trị giả).", nameof(actualStatus));
        if (expectedAmount is not null && currency is null)
            throw new ArgumentException("Có ExpectedAmount thì bắt buộc Currency (ISO-4217).", nameof(currency));
        if (actualAmount is not null && actualCurrency is null)
            throw new ArgumentException("Có ActualAmount thì bắt buộc ActualCurrency (ISO-4217) — không mượn Currency (D-544 Q5).", nameof(actualCurrency));
        if (kind == ShipmentDiscrepancyKind.AmountMismatch && (expectedAmount is null || actualAmount is null))
            throw new ArgumentException("AmountMismatch bắt buộc cả ExpectedAmount và ActualAmount.", nameof(actualAmount));

        TenantId = tenantId;
        ShipmentId = shipmentId;
        RunId = ShippingHubGuard.Required(runId, nameof(runId), ShippingHubConsts.RunIdMaxLength);
        Kind = kind;
        ExpectedStatus = expectedStatus;
        ActualStatus = actualStatus;
        ExpectedAmount = expectedAmount;
        ActualAmount = actualAmount;
        Currency = currency is null ? null : ShippingHubGuard.CurrencyCode(currency, nameof(currency));
        ActualCurrency = actualCurrency is null ? null : ShippingHubGuard.CurrencyCode(actualCurrency, nameof(actualCurrency));
        DetectedAtUtc = detectedAtUtc;
        LastSeenAtUtc = detectedAtUtc;
    }

    /// <summary>
    /// Job/webhook <b>thấy lại</b> đúng lệch đang mở (BR-013) ⇒ <c>LastSeenAtUtc = max(cũ, seenAtUtc)</c>; không tạo dòng mới, không phát ETO (bên gọi).
    /// </summary>
    /// <exception cref="InvalidOperationException">Lệch đã xử lý (<see cref="ResolvedAtUtc"/> ≠ <c>null</c>) — lệch còn đó sau xử lý phải là dòng MỚI.</exception>
    public void MarkSeen(DateTime seenAtUtc)
    {
        if (ResolvedAtUtc is not null)
            throw new InvalidOperationException($"ShipmentDiscrepancy {Id} đã xử lý — lệch tái diễn phải ghi dòng mới (BR-013).");
        if (seenAtUtc > LastSeenAtUtc)
            LastSeenAtUtc = seenAtUtc;
    }

    /// <summary>
    /// Đánh dấu <b>đã xử lý</b> (<c>ResolveDiscrepancyAsync</c> — SRS §6.1, lát <c>W21-2e</c>): <c>ResolvedAtUtc = resolvedAtUtc</c>, <c>ResolutionNote = resolutionNote</c> (bên gọi đã che dữ liệu nhạy cảm).
    /// Rời partial unique "lệch chưa xử lý" ⇒ lệch tái diễn sau đó là dòng MỚI (BR-013).
    /// </summary>
    /// <exception cref="InvalidOperationException">Đã xử lý (<see cref="ResolvedAtUtc"/> ≠ <c>null</c>) — không ghi đè ghi chú cũ.</exception>
    /// <exception cref="ArgumentException"><paramref name="resolutionNote"/> rỗng hoặc dài hơn <see cref="ShippingHubConsts.ResolutionNoteMaxLength"/>.</exception>
    public void Resolve(string resolutionNote, DateTime resolvedAtUtc)
    {
        if (ResolvedAtUtc is not null)
            throw new InvalidOperationException($"ShipmentDiscrepancy {Id} đã xử lý — không ghi đè ResolutionNote.");

        var note = ShippingHubGuard.Required(resolutionNote, nameof(resolutionNote), ShippingHubConsts.ResolutionNoteMaxLength);
        ResolutionNote = note;
        ResolvedAtUtc = resolvedAtUtc;
    }

    /// <summary>COD ta giữ dưới dạng <see cref="Money"/>; <c>null</c> khi không có số tiền.</summary>
    /// <exception cref="Volo.Abp.BusinessException">Loại tiền chưa đăng ký ở <c>Kernel</c> (<see cref="Kernel.Money.Currency.FromCode"/> — không im lặng coi là VND).</exception>
    public Money? GetExpectedMoney() => ExpectedAmount is { } a ? Money.Cua(a, Kernel.Money.Currency.FromCode(Currency!)) : null;

    /// <summary>COD hãng báo dưới dạng <see cref="Money"/> theo <see cref="ActualCurrency"/> (<c>D-544</c> Q5 — không gắn nhãn loại tiền của ta); <c>null</c> khi không có số tiền.</summary>
    /// <exception cref="Volo.Abp.BusinessException">Loại tiền chưa đăng ký ở <c>Kernel</c>.</exception>
    public Money? GetActualMoney() => ActualAmount is { } a ? Money.Cua(a, Kernel.Money.Currency.FromCode(ActualCurrency!)) : null;
}

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Inventory.Reporting;

/// <inheritdoc cref="IStockLedgerReportReader"/>
/// <remarks>
/// Mỗi method MỘT câu SQL trên <c>InvStockLedger</c>; DB chỉ cộng theo loại, dấu nhân trong bộ nhớ bằng
/// <see cref="StockMovementEffect"/>. Số dư và phát sinh là hai câu riêng (§5.3: gộp một câu vượt NFR-005).
/// </remarks>
public class StockLedgerReportReader : IStockLedgerReportReader, ITransientDependency
{
    /// <summary>Quá mức này thì log <c>Warning</c>: Npgsql tự huỷ lệnh ở 30 giây (<c>REP-003-arch</c> §5.3, K3).</summary>
    private const long NguongCanhBaoMs = 10_000;

    private readonly IRepository<StockLedgerEntry, Guid> _soCai;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ILogger<StockLedgerReportReader> _log;

    public StockLedgerReportReader(
        IRepository<StockLedgerEntry, Guid> soCai, IAsyncQueryableExecuter exec, ILogger<StockLedgerReportReader> log)
    {
        _soCai = soCai;
        _exec = exec;
        _log = log;
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
    {
        EnsureUtc(beforeUtc, nameof(beforeUtc));

        var butToan = (await _soCai.GetQueryableAsync()).Where(x => x.OccurredAtUtc < beforeUtc);
        var nhom = await CongTheoLoaiAsync(butToan, "so-du", ct);

        return nhom
            .GroupBy(x => (x.WarehouseId, x.Sku))
            .Select(g => new StockBalanceDto
            {
                WarehouseId = g.Key.WarehouseId,
                Sku = g.Key.Sku,
                OnHand = g.Sum(x => x.Quantity * StockMovementEffect.Of(x.MovementType).OnHand),
                Reserved = g.Sum(x => x.Quantity * StockMovementEffect.Of(x.MovementType).Reserved),
                Holding = g.Sum(x => x.Quantity * StockMovementEffect.Of(x.MovementType).Holding),
                Damaged = g.Sum(x => x.Quantity * StockMovementEffect.Of(x.MovementType).Damaged),
            })
            .ToList();
    }

    public async Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        EnsureUtc(fromUtc, nameof(fromUtc));
        EnsureUtc(toUtc, nameof(toUtc));
        if (fromUtc >= toUtc)
            throw new ArgumentException("fromUtc phải nhỏ hơn toUtc.", nameof(fromUtc));
        if (toUtc - fromUtc > TimeSpan.FromHours(24))
            throw new ArgumentOutOfRangeException(nameof(toUtc), toUtc, "Khoảng phát sinh tối đa 24 giờ.");

        var butToan = (await _soCai.GetQueryableAsync()).Where(x => x.OccurredAtUtc >= fromUtc && x.OccurredAtUtc < toUtc);
        var nhom = await CongTheoLoaiAsync(butToan, "phat-sinh", ct);

        return nhom
            .Select(x =>
            {
                var dau = StockMovementEffect.Of(x.MovementType);
                return new StockMovementTotalDto
                {
                    WarehouseId = x.WarehouseId,
                    Sku = x.Sku,
                    MovementType = x.MovementType,
                    Quantity = x.Quantity,
                    OnHandDelta = x.Quantity * dau.OnHand,
                    ReservedDelta = x.Quantity * dau.Reserved,
                    HoldingDelta = x.Quantity * dau.Holding,
                    DamagedDelta = x.Quantity * dau.Damaged,
                };
            })
            .ToList();
    }

    public async Task<DateTime?> GetEarliestOccurredAsync(
        DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
    {
        EnsureUtc(recordedFromUtc, nameof(recordedFromUtc));
        if (occurredBeforeUtc is { } truoc)
            EnsureUtc(truoc, nameof(occurredBeforeUtc));

        var butToan = (await _soCai.GetQueryableAsync()).Where(x => x.CreationTime >= recordedFromUtc);
        if (occurredBeforeUtc is { } moc)
            butToan = butToan.Where(x => x.OccurredAtUtc < moc);

        // GroupBy hằng số, KHÔNG MinAsync: với `min()` trần, PostgreSQL có thể dò index (TenantId, OccurredAtUtc) từ bút toán
        // cũ nhất tới khi gặp một dòng mới ghi, tức là quét gần hết sổ cái.
        var dongHo = Stopwatch.GetTimestamp();
        var som = await _exec.FirstOrDefaultAsync(
            butToan.GroupBy(x => 1).Select(g => (DateTime?)g.Min(x => x.OccurredAtUtc)), ct);
        GhiThoiGian("som-nhat", dongHo, som is null ? 0 : 1);

        return som;
    }

    private async Task<List<NhomButToan>> CongTheoLoaiAsync(IQueryable<StockLedgerEntry> butToan, string cau, CancellationToken ct)
    {
        var dongHo = Stopwatch.GetTimestamp();
        var nhom = await _exec.ToListAsync(
            butToan
                .GroupBy(x => new { x.WarehouseId, x.Sku, x.MovementType })
                .Select(g => new NhomButToan(g.Key.WarehouseId, g.Key.Sku, g.Key.MovementType, g.Sum(x => x.QuantityDelta))),
            ct);
        GhiThoiGian(cau, dongHo, nhom.Count);

        return nhom;
    }

    private void GhiThoiGian(string cau, long batDau, int soNhom)
    {
        var durationMs = (long)Stopwatch.GetElapsedTime(batDau).TotalMilliseconds;
        _log.Log(MucLog(durationMs), "Đọc sổ cái kho cho báo cáo: Cau={Cau} DurationMs={DurationMs} SoNhom={SoNhom}", cau, durationMs, soNhom);
    }

    /// <summary>Mức log theo thời gian một câu đọc: quá 10 giây ⇒ <c>Warning</c>.</summary>
    public static LogLevel MucLog(long durationMs) => durationMs > NguongCanhBaoMs ? LogLevel.Warning : LogLevel.Information;

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException($"{name} phải có Kind = Utc.", name);
    }

    private sealed record NhomButToan(Guid WarehouseId, string Sku, StockMovementType MovementType, decimal Quantity);
}

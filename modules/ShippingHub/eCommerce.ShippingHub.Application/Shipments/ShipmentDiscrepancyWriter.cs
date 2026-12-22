using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Kết cục ghi một lệch: <see cref="Inserted"/> = dòng MỚI (bên gọi phát <c>ShipmentDiscrepancyFoundEto</c>); <see cref="SeenAgain"/> = thấy lại lệch đang mở (chỉ <c>LastSeenAtUtc</c>, KHÔNG ETO — BR-013).</summary>
public enum ShipmentDiscrepancyWriteKind
{
    Inserted = 0,
    SeenAgain = 1,
}

/// <param name="Kind">Dòng mới hay thấy lại.</param>
/// <param name="Row">Dòng đã chèn (<see cref="ShipmentDiscrepancyWriteKind.Inserted"/>) hoặc dòng MỞ đã có (<see cref="ShipmentDiscrepancyWriteKind.SeenAgain"/>, <c>LastSeenAtUtc</c> đã dời).</param>
public sealed record ShipmentDiscrepancyWriteResult(ShipmentDiscrepancyWriteKind Kind, ShipmentDiscrepancy Row)
{
    public bool IsNew => Kind == ShipmentDiscrepancyWriteKind.Inserted;
}

/// <summary>
/// <b>Một cửa ghi <c>ShpDiscrepancies</c></b> (BR-013, v0.4.4; <c>SHP-002-arch</c> §5.2 bước 9, §5.3) — dùng chung B2 (webhook) và B3 (đối soát).
/// Chạy TRONG UoW ambient của bên gọi (transactional). Thứ tự: <b>đọc</b> dòng mở cùng <c>(TenantId, ShipmentId, Kind)</c> ⇒ có ⇒ <c>MarkSeen</c> (0 dòng mới, 0 ETO); không ⇒ <c>INSERT</c> (<c>autoSave</c>).
/// 🔒 Ca đua <c>23505</c> (có người chèn dòng mở SAU bước đọc): bắt THEO TÊN một trong hai unique (<c>UX_…_Kind_RunId</c> hoặc <c>UX_…_Kind_Open</c>; tên/SqlState khác ⇒ ném lại nguyên vẹn).
/// Giao dịch ambient ĐÃ BỊ PostgreSQL huỷ (<c>25P02</c> nếu đọc/ghi tiếp) ⇒ <b>không</b> chạm DbContext ambient nữa; mở UoW <c>requiresNew</c> RIÊNG để đọc dòng mở ⇒ có ⇒ <c>LastSeenAtUtc</c>; không ⇒ log <c>Information</c>;
/// rồi <b>NÉM LẠI</b> ⇒ bên gọi rollback cả phần trạng thái + outbox (B2: bước 8 tăng <c>AttemptCount</c>, job nhặt lại; B3: chọn lại nhịp sau). Phải gọi <b>bên trong</b> <c>xuLy</c> của <c>IIdempotencyGuard</c> (trước khi tới guard).
/// 📊 Metric <c>shipping_reconcile_discrepancy_total</c> (và <c>shipping_cod_amount_mismatch_total</c> khi là <c>AmountMismatch</c>) CHỈ cho lệch MỚI và phát SAU commit (<c>OnCompleted</c> — không đếm giao dịch rollback); không UoW ⇒ phát ngay. Lỗi metric không lan (BR-014).
/// </summary>
public class ShipmentDiscrepancyWriter : ITransientDependency
{
    private readonly IRepository<ShipmentDiscrepancy, Guid> _discrepancies;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly IUnitOfWorkManager _uow;
    private readonly ILogger<ShipmentDiscrepancyWriter> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentDiscrepancyWriter(
        IRepository<ShipmentDiscrepancy, Guid> discrepancies,
        IAsyncQueryableExecuter exec,
        IUnitOfWorkManager uow,
        ILogger<ShipmentDiscrepancyWriter> logger,
        eCommerceMetrics? metrics = null)
    {
        _discrepancies = discrepancies;
        _exec = exec;
        _uow = uow;
        _logger = logger;
        _metrics = metrics;
    }

    /// <param name="candidate">Dòng lệch dựng sẵn (chưa lưu). <c>DetectedAtUtc</c> cũng là mốc "thấy lại" khi đã có dòng mở.</param>
    /// <param name="providerCode">Mã hãng của vận đơn — nhãn metric <c>provider</c> (hạ chữ thường).</param>
    /// <exception cref="Exception">Mọi lỗi DB KHÁC hai unique của <c>ShpDiscrepancies</c>; và chính <c>23505</c> của hai unique đó (ném lại SAU khi đã cập nhật <c>LastSeenAtUtc</c> ở UoW riêng).</exception>
    public async Task<ShipmentDiscrepancyWriteResult> WriteAsync(ShipmentDiscrepancy candidate, string providerCode, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerCode);
        var provider = providerCode.ToLowerInvariant();

        // (1) Đọc dòng mở TRƯỚC khi chèn (đường thường: không đụng unique).
        var open = await FindOpenAsync(candidate.ShipmentId, candidate.Kind, cancellationToken);
        if (open is not null)
        {
            open.MarkSeen(candidate.DetectedAtUtc);
            await _discrepancies.UpdateAsync(open, autoSave: false, cancellationToken: cancellationToken);
            return new ShipmentDiscrepancyWriteResult(ShipmentDiscrepancyWriteKind.SeenAgain, open);
        }

        // (2) Chèn; ca đua 23505 theo TÊN.
        try
        {
            await _discrepancies.InsertAsync(candidate, autoSave: true, cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyOpen)
                                   || ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyRun))
        {
            try
            {
                await MarkSeenInNewUnitOfWorkAsync(candidate, provider, cancellationToken);
            }
            catch (Exception inner) when (inner is not OperationCanceledException)
            {
                // Ghi "thấy lại" chỉ là sổ phụ: lỗi ở đây KHÔNG được che nguyên nhân gốc (23505) — log rồi vẫn ném lại lỗi gốc.
                _logger.LogWarning(inner,
                    "Không cập nhật được LastSeenAtUtc của lệch vận đơn ở UoW riêng. Provider={Provider} ShipmentId={ShipmentId} Kind={Kind}",
                    provider, candidate.ShipmentId, candidate.Kind);
            }

            throw;
        }

        EmitAfterCommit(provider, candidate.Kind);
        return new ShipmentDiscrepancyWriteResult(ShipmentDiscrepancyWriteKind.Inserted, candidate);
    }

    /// <summary>
    /// Có dòng lệch MỞ <c>(shipmentId, kind)</c> không — đọc ở UoW <c>requiresNew</c> không giao dịch (ngoài UoW đã hỏng vì <c>23505</c>). Bên gọi dùng SAU khi <see cref="WriteAsync"/> ném lại <c>23505</c>
    /// (writer đã cập nhật <c>LastSeenAtUtc</c> nếu có dòng mở) để phân biệt <c>DiscrepancyFound</c> (có dòng mở) với <c>Unchanged</c> (<c>…_RunId</c> trùng dòng đã xử lý) — <c>SHP-002-arch</c> §5.3.
    /// </summary>
    public async Task<bool> HasOpenAsync(Guid shipmentId, ShipmentDiscrepancyKind kind, CancellationToken cancellationToken = default)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var open = await FindOpenAsync(shipmentId, kind, cancellationToken);
        await uow.CompleteAsync(cancellationToken);
        return open is not null;
    }

    private async Task<ShipmentDiscrepancy?> FindOpenAsync(Guid shipmentId, ShipmentDiscrepancyKind kind, CancellationToken ct)
    {
        var query = (await _discrepancies.GetQueryableAsync())
            .Where(d => d.ShipmentId == shipmentId && d.Kind == kind && d.ResolvedAtUtc == null);
        return await _exec.FirstOrDefaultAsync(query, ct);
    }

    /// <summary>UoW <c>requiresNew</c> (kết nối + giao dịch RIÊNG): dòng mở có ⇒ <c>LastSeenAtUtc</c>; không ⇒ log <c>Information</c> (vd <c>…_RunId</c> trùng dòng đã xử lý).</summary>
    private async Task MarkSeenInNewUnitOfWorkAsync(ShipmentDiscrepancy candidate, string provider, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var open = await FindOpenAsync(candidate.ShipmentId, candidate.Kind, ct);
        if (open is not null)
        {
            open.MarkSeen(candidate.DetectedAtUtc);
            await _discrepancies.UpdateAsync(open, autoSave: true, cancellationToken: ct);
        }
        else
        {
            _logger.LogInformation(
                "Lệch vận đơn trùng khoá nhưng không có dòng mở — bỏ qua cập nhật LastSeenAtUtc. Provider={Provider} ShipmentId={ShipmentId} Kind={Kind} RunId={RunId}",
                provider, candidate.ShipmentId, candidate.Kind, candidate.RunId);
        }

        await uow.CompleteAsync(ct);
    }

    private void EmitAfterCommit(string provider, ShipmentDiscrepancyKind kind)
    {
        var current = _uow.Current;
        if (current is null)
            Emit(provider, kind);
        else
            current.OnCompleted(() =>
            {
                Emit(provider, kind);
                return Task.CompletedTask;
            });
    }

    private void Emit(string provider, ShipmentDiscrepancyKind kind)
    {
        ShippingWebhookTelemetry.DiscrepancyDetected(_metrics, provider, kind);
        if (kind == ShipmentDiscrepancyKind.AmountMismatch)
            ShippingCodTelemetry.AmountMismatch(_metrics, provider);
    }
}

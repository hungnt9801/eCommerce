using eCommerce.Orders;
using eCommerce.PaymentHub;
using Volo.Abp.Tracing;

namespace eCommerce.Tests.Sales;

/// <summary>Ghi lại tên sự kiện và mốc của từng lần phiếu trả báo đổi trạng thái.</summary>
internal sealed class SuKienPhieuTraGia : IOrderReturnEventPublisher
{
    public List<(string Ten, MocSuKienPhieuTra Moc)> DaPhat { get; } = [];

    public List<OrderRefund> LanHoan { get; } = [];

    private Task Ghi(string ten, MocSuKienPhieuTra moc)
    {
        DaPhat.Add((ten, moc));
        return Task.CompletedTask;
    }

    public Task DaYeuCauAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc) => Ghi("YeuCau", moc);

    public Task DaDuyetAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, Guid? nguoiDuyet)
        => Ghi("Duyet", moc);

    public Task DaTuChoiAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, string reasonCode)
        => Ghi("TuChoi", moc);

    public Task DaNhanHangAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc) => Ghi("NhanHang", moc);

    public Task DaDongAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc) => Ghi("Dong", moc);

    public Task DaHoanTienAsync(OrderReturn phieu, OrderRefund lanHoan, MocSuKienPhieuTra moc)
    {
        LanHoan.Add(lanHoan);
        return Ghi("HoanTien", moc);
    }
}

/// <summary>Cổng hoàn tiền giả. Mặc định đơn không có giao dịch đã thu (COD).</summary>
internal sealed class CongHoanTienGia : IPaymentRefundPort
{
    public RefundableBalanceDto? SoDu { get; set; }

    public Exception? NemKhiGhi { get; set; }

    public List<ManualRefundRequest> DaGhi { get; } = [];

    public Guid IdDongHoan { get; } = Guid.NewGuid();

    public Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId) => Task.FromResult(SoDu);

    public Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)
    {
        if (NemKhiGhi is not null)
        {
            throw NemKhiGhi;
        }

        DaGhi.Add(request);
        return Task.FromResult(new PaymentRefundOutcomeDto { PaymentRefundId = IdDongHoan, Status = PaymentRefundOutcomeStatus.Succeeded });
    }
}

internal sealed class CorrelationGia(string giaTri = "corr-qa") : ICorrelationIdProvider
{
    public string? Get() => giaTri;

    public IDisposable Change(string? correlationId) => throw new NotSupportedException();
}

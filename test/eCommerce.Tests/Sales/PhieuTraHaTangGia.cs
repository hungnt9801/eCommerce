using eCommerce.Orders;
using eCommerce.PaymentHub;
using Volo.Abp;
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

/// <summary>Cổng hoàn tiền giả. Mặc định đơn không có giao dịch đã thu (COD), lệnh qua cổng trả "đã hoàn".</summary>
internal sealed class CongHoanTienGia : IPaymentRefundPort
{
    public RefundableBalanceDto? SoDu { get; set; }

    public Exception? NemKhiGhi { get; set; }

    public List<ManualRefundRequest> DaGhi { get; } = [];

    public Guid IdDongHoan { get; } = Guid.NewGuid();

    public int SoLanDocSoDu { get; private set; }

    public Exception? NemKhiDocSoDu { get; set; }

    public List<GatewayRefundRequest> DaChuanBi { get; } = [];

    public Exception? NemKhiChuanBi { get; set; }

    /// <summary>Id mà từng lời gọi <see cref="PrepareAsync"/> trả ra.</summary>
    public List<Guid> IdDaChuanBi { get; } = [];

    /// <summary>Mỗi phần tử là một lời gọi <see cref="ExecuteAsync"/> — một lệnh hoàn đã gửi.</summary>
    public List<Guid> DaGui { get; } = [];

    public PaymentRefundOutcomeStatus KetQua { get; set; } = PaymentRefundOutcomeStatus.Succeeded;

    public string? MaHoanCong { get; set; } = "VNP-RF";

    public string? MaLoiCong { get; set; }

    public Exception? NemKhiGui { get; set; }

    /// <summary>Chạy lúc lệnh hoàn đang được gửi.</summary>
    public Action? KhiGui { get; set; }

    public List<Guid> DaHoi { get; } = [];

    public Exception? NemKhiHoi { get; set; }

    /// <summary>Trả lời riêng theo từng dòng; `null` ⇒ dùng <see cref="KetQua"/>.</summary>
    public Func<Guid, PaymentRefundOutcomeStatus>? TraLoiHoi { get; set; }

    public Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId)
    {
        SoLanDocSoDu++;
        return NemKhiDocSoDu is not null ? throw NemKhiDocSoDu : Task.FromResult(SoDu);
    }

    public Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)
    {
        if (NemKhiGhi is not null)
        {
            throw NemKhiGhi;
        }

        DaGhi.Add(request);
        return Task.FromResult(new PaymentRefundOutcomeDto { PaymentRefundId = IdDongHoan, Status = PaymentRefundOutcomeStatus.Succeeded });
    }

    public Task<Guid> PrepareAsync(GatewayRefundRequest request)
    {
        if (NemKhiChuanBi is not null)
        {
            throw NemKhiChuanBi;
        }

        DaChuanBi.Add(request);
        var id = Guid.NewGuid();
        IdDaChuanBi.Add(id);
        return Task.FromResult(id);
    }

    public Task<PaymentRefundOutcomeDto> ExecuteAsync(Guid paymentRefundId)
    {
        DaGui.Add(paymentRefundId);
        KhiGui?.Invoke();

        return NemKhiGui is not null ? throw NemKhiGui : Task.FromResult(TraLoi(paymentRefundId, KetQua));
    }

    public Task<PaymentRefundOutcomeDto> QueryAsync(Guid paymentRefundId)
    {
        DaHoi.Add(paymentRefundId);

        return NemKhiHoi is not null
            ? throw NemKhiHoi
            : Task.FromResult(TraLoi(paymentRefundId, TraLoiHoi?.Invoke(paymentRefundId) ?? KetQua));
    }

    private PaymentRefundOutcomeDto TraLoi(Guid id, PaymentRefundOutcomeStatus trangThai) => new()
    {
        PaymentRefundId = id,
        Status = trangThai,
        ProviderRefundId = trangThai == PaymentRefundOutcomeStatus.Succeeded ? MaHoanCong : null,
        FailureCode = trangThai == PaymentRefundOutcomeStatus.Failed ? MaLoiCong : null
    };
}

internal sealed class CorrelationGia(string giaTri = "corr-qa") : ICorrelationIdProvider
{
    private string? _giaTri = giaTri;

    public string? Get() => _giaTri;

    public IDisposable Change(string? correlationId)
    {
        var cu = _giaTri;
        _giaTri = correlationId;
        return new DisposeAction(() => _giaTri = cu);
    }
}

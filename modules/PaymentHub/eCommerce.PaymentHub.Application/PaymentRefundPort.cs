using eCommerce.Kernel.Money;
using eCommerce.PaymentHub.Payments;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace eCommerce.PaymentHub;

/// <inheritdoc cref="IPaymentRefundPort"/>
[RemoteService(IsEnabled = false)]
[ExposeServices(typeof(IPaymentRefundPort))]
public class PaymentRefundPort : IPaymentRefundPort, ITransientDependency
{
    private const int ChoKhoaGiay = 15;

    private readonly IRepository<PaymentTransaction, Guid> _giaoDich;
    private readonly IRepository<PaymentRefund, Guid> _dongHoanTien;
    private readonly PaymentRefundRecorder _ghi;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IAbpDistributedLock _khoa;
    private readonly IUnitOfWorkManager _uow;
    private readonly ILogger<PaymentRefundPort> _logger;

    public PaymentRefundPort(
        IRepository<PaymentTransaction, Guid> giaoDich,
        IRepository<PaymentRefund, Guid> dongHoanTien,
        PaymentRefundRecorder ghi,
        IAsyncQueryableExecuter thucThi,
        IAbpDistributedLock khoa,
        IUnitOfWorkManager uow,
        ILogger<PaymentRefundPort> logger)
    {
        _giaoDich = giaoDich;
        _dongHoanTien = dongHoanTien;
        _ghi = ghi;
        _thucThi = thucThi;
        _khoa = khoa;
        _uow = uow;
        _logger = logger;
    }

    public async Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId)
    {
        // Đọc bằng phép chiếu: hàm này chưa giữ khoá nên không được để entity cũ nằm lại trong DbContext cho `RecordManualAsync`.
        var daThu = await _thucThi.ToListAsync((await _giaoDich.GetQueryableAsync())
            .Where(x => x.OrderId == orderId && PaymentTransaction.TrangThaiDaThu.Contains(x.Status))
            .Select(x => new RefundableBalanceDto
            {
                PaymentTransactionId = x.Id,
                ProviderCode = x.ProviderCode,
                Currency = x.Currency,
                CollectedAmount = x.Amount,
                RefundedAmount = x.RefundedAmount
            })
            .Take(2));

        return daThu.Count <= 1
            ? daThu.FirstOrDefault()
            : throw new BusinessException(PaymentErrorCodes.DongHoanTienKhongHopLe)
                .WithData("lyDo", "Đơn có nhiều hơn một giao dịch đã thu ⇒ không xác định được hoàn vào giao dịch nào.")
                .WithData("orderId", orderId);
    }

    public async Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request)
    {
        await GiuKhoaDenHetUowAsync(request.PaymentTransactionId);

        var gd = await _giaoDich.FindAsync(request.PaymentTransactionId)
            ?? throw new BusinessException(PaymentErrorCodes.KhongTimThayGiaoDich)
                .WithData("paymentTransactionId", request.PaymentTransactionId);

        if (!string.Equals(request.Currency, gd.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(MoneyErrorCodes.CurrencyMismatch)
                .WithData("expected", gd.Currency).WithData("actual", request.Currency).WithData("paymentTransactionId", gd.Id);
        }

        if (await _dongHoanTien.AnyAsync(x => x.PaymentTransactionId == gd.Id
                && (x.Status == TrangThaiDongHoanTien.ChoXacNhan || x.Status == TrangThaiDongHoanTien.KhongXacDinh)))
        {
            throw new BusinessException(PaymentErrorCodes.ConLanHoanChuaRo)
                .WithData("lyDo", "Giao dịch còn một khoản hoàn chưa rõ kết quả ⇒ đối chiếu với cổng trước khi hoàn tiếp.")
                .WithData("paymentTransactionId", gd.Id);
        }

        var dong = await _ghi.GhiAsync(
            gd, request.Amount, request.Reason, request.PerformedBy, LuatGhiNhanHoanTien.QuyetDinh.GhiDaHoan);

        _logger.LogWarning(
            "HOÀN TAY đã ghi sổ: giao dịch={MerchantReference} · số tiền={SoTien} · đã hoàn tổng={DaHoan} · người={NguoiThucHien} " +
            "· dòng hoàn={MaYeuCau} · correlation={CorrelationId}. [PAY-HOAN-TAY]",
            gd.MerchantReference, request.Amount, gd.RefundedAmount, request.PerformedBy, dong.RefundRequestId, request.CorrelationId);

        return new PaymentRefundOutcomeDto { PaymentRefundId = dong.Id, Status = PaymentRefundOutcomeStatus.Succeeded };
    }

    /// <summary>
    /// Cùng tên khoá với `PaymentAppService.HoanTienAsync`. `await using` nhả **trước** commit nên bên sau chưa thấy dòng vừa ghi;
    /// ở đây nhả khi UoW bị dispose, tức sau commit hoặc rollback.
    /// </summary>
    private async Task GiuKhoaDenHetUowAsync(Guid paymentTransactionId)
    {
        var uow = _uow.Current
            ?? throw new InvalidOperationException("Khoá hoàn tiền giữ tới hết UoW nhưng không có UoW hiện tại.");

        var giu = await _khoa.TryAcquireAsync($"payments:refund:{paymentTransactionId}", TimeSpan.FromSeconds(ChoKhoaGiay))
            ?? throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", "payments:refund").WithData("choGiay", ChoKhoaGiay);

        uow.Disposed += (_, _) =>
        {
            try
            {
                giu.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KHÔNG NHẢ ĐƯỢC khoá hoàn tiền (sẽ tự hết hạn theo TTL). [PAY-NHA-KHOA]");
            }
        };
    }
}

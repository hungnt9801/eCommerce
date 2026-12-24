using eCommerce.Orders;
using eCommerce.Sales;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Application.Sales;

/// <inheritdoc cref="ISalesCustomerTurnoverReader"/>
[RemoteService(IsEnabled = false)]
[ExposeServices(typeof(ISalesCustomerTurnoverReader))]
public class SalesCustomerTurnoverReader : ISalesCustomerTurnoverReader, ITransientDependency
{
    private readonly IRepository<Order, Guid> _don;
    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly IRepository<OrderReturnLine, Guid> _dongTra;
    private readonly IAsyncQueryableExecuter _thucThi;

    public SalesCustomerTurnoverReader(
        IRepository<Order, Guid> don,
        IRepository<OrderReturn, Guid> phieuTra,
        IRepository<OrderReturnLine, Guid> dongTra,
        IAsyncQueryableExecuter thucThi)
    {
        _don = don;
        _phieuTra = phieuTra;
        _dongTra = dongTra;
        _thucThi = thucThi;
    }

    public async Task<(decimal PostedAmount, decimal ReversedAmount)> GetAsync(Guid customerId)
    {
        var donDaGhi = (await _don.GetQueryableAsync())
            .Where(d => d.CustomerId == customerId && d.CustomerLedgerPostedAtUtc != null);
        var phieuDaDong = (await _phieuTra.GetQueryableAsync())
            .Where(p => p.Status == ReturnLifecycleStatus.Closed && donDaGhi.Any(d => d.Id == p.OrderId));
        var dongDaDong = (await _dongTra.GetQueryableAsync())
            .Where(l => phieuDaDong.Any(p => p.Id == l.ReturnId));

        var daGhi = await _thucThi.SumAsync(donDaGhi, d => d.Subtotal - d.DiscountTotal);
        var tienHoan = await _thucThi.SumAsync(dongDaDong, l => l.RefundAmount);
        var thueHoan = await _thucThi.SumAsync(phieuDaDong, p => p.TaxRefundedAmount);

        // Cùng công thức tiền hàng với `OrderReturnService.TinhDaoSoKhachAsync`.
        return (daGhi, tienHoan - thueHoan);
    }
}

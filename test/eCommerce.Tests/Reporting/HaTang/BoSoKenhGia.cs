using eCommerce.Catalog;
using eCommerce.ChannelHub.Channels;
using eCommerce.ChannelHub.Directory;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting.HaTang;

/// <summary>Bộ so `HieuSuatKenh` thật trên nguồn `Sales`, danh mục kênh và thuế rỗng.</summary>
public static class BoSoKenhGia
{
    public static IBoSoO Tao(
        RepoBaoCaoGia<RptFactSalesLine> fact, RepoBaoCaoGia<RptAggDailySales> gop, RepoBaoCaoGia<RptChannelDailyPerformance> o,
        IUnitOfWorkManager uow, IClock dongHo, ReportingOptions tuyChon)
    {
        var chay = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
        var opt = Options.Create(tuyChon);
        var don = new OrderReportReader(
            new RepoBaoCaoGia<Order>(), new RepoBaoCaoGia<OrderStatusHistory>(), new RepoBaoCaoGia<OrderReturn>(),
            new RepoBaoCaoGia<OrderReturnHistory>(), new RepoBaoCaoGia<OrderRefund>(), chay, NullLogger<OrderReportReader>.Instance);
        var docO = new DocOKenh(
            fact, chay, don, new DocTienHoan(don, uow, NullLogger<DocTienHoan>.Instance),
            new ChannelHubChannelDirectory(new RepoBaoCaoGia<Channel>(), new RepoBaoCaoGia<ChannelShop>(), chay),
            new UnclassifiedTaxSkuLookup(
                new RepoBaoCaoGia<ProductVariant>(), new RepoBaoCaoGia<TaxClassification>(), new RepoBaoCaoGia<TaxRateSchedule>(), chay),
            opt, NullLogger<DocOKenh>.Instance);

        return new BoSoHieuSuatKenh(docO, o, gop, dongHo, opt);
    }
}

using eCommerce.Application.Sales;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace eCommerce.Sales;

/// <summary>
/// **MODULE `Sales` — APPLICATION** (`P0 #1`, 24/10/2026).
/// ⚠️ **Nợ có ý thức:** module tham chiếu `Inventory.Domain` + `Pricing.Domain` để gọi dịch vụ miền
/// (giữ chỗ, tính tiền) — kế hoạch L2 muốn hợp đồng (`IStockReservation`/`IPriceResolver`). Ghi ở
/// `audit-gd1.md`; làm hợp đồng là lát cắt sau.
/// </summary>
[DependsOn(
    typeof(SalesApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule)
)]
public class SalesApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Không có cấu hình (DI tối giản trong test) ⇒ giữ mặc định tắt.
        if (context.Services.GetConfigurationOrNull() is { } cauHinh)
        {
            Configure<SalesWorkersOptions>(cauHinh.GetSection(SalesWorkersOptions.Section));
        }
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        if (!context.ServiceProvider.GetRequiredService<IOptions<SalesWorkersOptions>>().Value.Enabled)
        {
            context.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger<SalesApplicationModule>().LogWarning(
                "worker Sales TẮT (Sales:Workers:Enabled = false): không đối soát các lần hoàn tiền qua cổng chưa rõ kết quả, " +
                "không đánh dấu phiếu quá hạn gửi hàng. Không được bật Returns.GatewayRefundEnabled khi cờ này còn tắt.");
            return;
        }

        await context.AddBackgroundWorkerAsync<ReturnRefundReconcileWorker>();
        await context.AddBackgroundWorkerAsync<ReturnOverdueWorker>();
    }
}

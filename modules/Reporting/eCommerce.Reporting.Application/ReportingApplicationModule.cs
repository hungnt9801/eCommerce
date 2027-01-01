using eCommerce.ChannelHub;
using eCommerce.Inventory;
using eCommerce.Pricing;
using eCommerce.Sales;
using eCommerce.ShippingHub.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace eCommerce.Reporting;

/// <summary>
/// **MODULE `Reporting` — APPLICATION** (`WP-08`).
///
/// 🔒 **Phụ thuộc:** `Reporting.Application.Contracts` + `AbpDddApplicationModule`, cộng năm module Contracts mà báo cáo đọc qua
/// cổng (`Pricing`, `ShippingHub`, `Inventory`, `Sales`, `ChannelHub`; `REP-002-arch` §2, `REP-003-arch` §6.2, §6.3). Việc đọc entity
/// của `Pos`/`Sales`/`Inventory` nằm ở **project reference** của csproj (tầng Domain của chúng), không phải
/// ở `[DependsOn]` — để đồ thị module **không** kéo toàn bộ tầng Application của ba module kia vào mọi test.
/// </summary>
[DependsOn(
    typeof(ReportingApplicationContractsModule),
    typeof(PricingApplicationContractsModule),
    typeof(ShippingHubApplicationContractsModule),
    typeof(InventoryApplicationContractsModule),
    typeof(SalesApplicationContractsModule),
    typeof(ChannelHubApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule)
)]
public class ReportingApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // 📌 Section `Reporting` (múi giờ, ngưỡng "sắp hết"). Mặc định trong `ReportingOptions`
        // đã đúng ⇒ không cấu hình vẫn chạy được; cấu hình chỉ để **đổi** hành vi.
        Configure<ReportingOptions>(context.Services.GetConfiguration().GetSection("Reporting"));
    }

    /// <summary>
    /// 🚨 **ĐĂNG KÝ WORKER — THIẾU DÒNG NÀY THÌ JOB KHÔNG BAO GIỜ CHẠY** và không có lỗi biên dịch nào
    /// (bài học `inv-001` §27.3; lưới an toàn `BackgroundWorkerCoCheTests`).
    /// </summary>
    public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<ReportingAggregationWorker>();

        // 🆕 `WP-26` — worker xử lý hàng đợi rebuild (`RepRunLogs.Status = Queued`).
        await context.AddBackgroundWorkerAsync<ReportRebuildWorker>();

        // Làn L1 của `REP-003`: ảnh tồn cuối ngày, chạy ban đêm.
        await context.AddBackgroundWorkerAsync<ReportInventoryDailyWorker>();

        // Dọn chi tiết ngày của `REP-003` theo retention; mặc định tắt (`D-182`).
        await context.AddBackgroundWorkerAsync<ReportDetailRetentionWorker>();
    }
}

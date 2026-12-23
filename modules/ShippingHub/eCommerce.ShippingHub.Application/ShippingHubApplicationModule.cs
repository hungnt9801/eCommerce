using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Carriers.Ghn;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Caching;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus;
using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub;

/// <summary>
/// <b>MODULE <c>ShippingHub</c> — APPLICATION</b> (<c>SHP-001-arch</c> §2, B5). Khung ở lát <c>W20-2c</c>; cổng adapter + <c>GhnCarrierProvider</c> ở lát <c>W20-2e</c>.
///
/// 🔒 <c>DependsOn</c> đúng danh sách B5; <b>không</b> <c>DependsOn</c> module Application của <c>Address</c>/<c>Sales</c> (hiện thực
/// <c>ICarrierAddressCodeDirectory</c>/<c>IOrderShippingDirectory</c> do Host đăng ký — khuôn <c>PosApplicationModule</c>).
/// 📌 Đã nằm trong <c>[DependsOn]</c> của Host (lát <c>W20-2c-3</c>) nhưng app service <c>ShipmentAppService</c> ở lát <c>W20-2f-1</c>, controller/route ở <c>W20-2f-2</c>.
/// 📌 <c>AddHttpClient</c> KHÔNG đặt ở đây (project thư viện không có gói <c>Microsoft.Extensions.Http</c> — cùng lý do <c>PaymentHub</c>/<c>Address</c>): Host đăng ký typed client <c>ghn</c> cho <c>GhnCarrierProvider</c>.
/// </summary>
[DependsOn(
    typeof(ShippingHubDomainModule),
    typeof(Contracts.ShippingHubApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpEventBusModule),
    typeof(AbpCachingModule)
)]
public class ShippingHubApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Nguồn thời gian có thể thay trong test (backoff retry của adapter dùng TimeProvider, không Thread.Sleep).
        context.Services.TryAddSingleton(TimeProvider.System);

        // Thêm hãng = thêm một class + MỘT dòng ở đây (và một dòng ở Host nếu cần client riêng) — KHÔNG sửa lõi (SHP-004: ghtk).
        context.Services.AddTransient<GhnCarrierProvider>();
        context.Services.AddSingleton(new ShippingCarrierProviderRegistration(GhnCarrierProvider.Code, typeof(GhnCarrierProvider)));

        // Factory SCOPED (khác ChannelConnectorFactory singleton): provider dùng ISettingProvider + typed HttpClient (Host đăng ký) ⇒ resolve từ scope của lời gọi, không chụp scoped từ root.
        context.Services.AddScoped<ShippingCarrierProviderFactory>();
        context.Services.AddScoped<IShippingCarrierProviderFactory>(sp => sp.GetRequiredService<ShippingCarrierProviderFactory>());

        // SHP-002 B1 (W21-2c1): factory verifier webhook theo khuôn factory hãng. WP-21 đăng ký 0 verifier thật (payload/chữ ký GHN/GHTK chưa xác minh — Q1, D-533 (5)) ⇒ mọi mã hãng TryGet = null ⇒ 0207 (fail-closed).
        // Thêm hãng = thêm một verifier + MỘT dòng AddSingleton(new ShipmentWebhookVerifierRegistration(code, typeof(...))) + AddTransient<verifier>(). ShipmentWebhookReceiver/WebhookTenantResolver: ITransientDependency (ABP tự đăng ký).
        context.Services.AddScoped<ShipmentWebhookVerifierFactory>();
        context.Services.AddScoped<IShipmentWebhookVerifierFactory>(sp => sp.GetRequiredService<ShipmentWebhookVerifierFactory>());

        // SHP-003 (W28-2b1): factory client COD. 0 client đăng ký (endpoint/OTP chưa xác minh — Q1/Q2; D-630 cấm adapter mô phỏng) ⇒ mọi mã hãng TryGet = null ⇒ 0101.
        // Thêm hãng = một client + AddTransient<client>() + AddSingleton(new CodProviderClientRegistration(code, typeof(...))).
        context.Services.AddScoped<CodProviderClientFactory>();
        context.Services.AddScoped<ICodProviderClientFactory>(sp => sp.GetRequiredService<CodProviderClientFactory>());

        // SHP-002 (D-534): cờ vận hành worker ShippingHub (mặc định false) — khuôn LoyaltyApplicationModule.
        // Không có IConfiguration (dựng DI tối giản trong test) ⇒ bỏ bind, giữ mặc định C# Enabled = false (fail-closed — cùng kết quả khi section vắng).
        var cauHinh = context.Services.GetConfigurationOrNull();
        if (cauHinh is not null)
            Configure<ShippingHubWorkersOptions>(cauHinh.GetSection(ShippingHubWorkersOptions.Section));

        // SHP-002 B2 (W21-2c2): CarrierStatusMapper + ShipmentDiscrepancyWriter là ITransientDependency (ABP tự đăng ký transient — khuôn ShipmentWebhookReceiver); ShipmentEtoFactory là static (0 DI).
    }

    /// <summary>
    /// 🚨 <b>ĐĂNG KÝ WORKER — THIẾU DÒNG NÀY THÌ JOB KHÔNG BAO GIỜ CHẠY</b> và không có lỗi biên dịch (khuôn <c>PromotionsApplicationModule</c>).
    /// Job thử lại tạo vận đơn <c>SubmitFailed</c> + quét <c>Submitting</c> mồ côi (<c>SHP-001-arch</c> §5.4, <c>W20-2h</c>); đối soát; nhặt lại sự kiện; hai job COD (<c>SHP-003-arch</c> §5.5).
    /// </summary>
    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        var tuyChon = context.ServiceProvider.GetRequiredService<IOptions<ShippingHubWorkersOptions>>().Value;
        if (!tuyChon.Enabled)
        {
            // Không im lặng: tắt worker làm B2 lỗi/E7/A4 kẹt ở Received, không đối soát, Delivered/Returned dừng ở chờ xác nhận (D-534 (2)).
            context.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger<ShippingHubApplicationModule>().LogWarning(
                "worker ShippingHub TẮT (ShippingHub:Workers:Enabled = false) — không thử lại tạo vận đơn, không đối soát (gồm COD), không nhặt lại sự kiện, không đóng yêu cầu đổi COD treo");
            return;
        }

        await context.AddBackgroundWorkerAsync<ShipmentSubmitRetryWorker>();
        await context.AddBackgroundWorkerAsync<ShipmentReconcileWorker>();
        await context.AddBackgroundWorkerAsync<Webhooks.ShipmentEventRetryWorker>();
        await context.AddBackgroundWorkerAsync<CodReconcileWorker>();
        await context.AddBackgroundWorkerAsync<CodStaleRequestWorker>();
    }
}

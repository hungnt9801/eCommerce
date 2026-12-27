using System.Reflection;
using eCommerce.EntityFrameworkCore;
using eCommerce.Observability;
using eCommerce.Messaging.EventCoverage;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenIddict.Server.AspNetCore;
using StackExchange.Redis;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Modularity;
using Volo.Abp.OpenIddict;
using Volo.Abp.Swashbuckle;

namespace eCommerce;

/// <summary>
/// Host của ứng dụng (modular monolith, API-only).
///
/// 🔐 PHASE 0 — xác thực: host này vừa là **auth server** (OpenIddict: /connect/token)
/// vừa là **resource server** ([Authorize] trên các app service).
///
/// ⚠️ CHƯA có UI đăng nhập (solution không có project Web) ⇒ lấy token bằng cách gọi
/// <c>POST /connect/token</c> với grant <c>password</c> hoặc <c>client_credentials</c>
/// (xem README mục "Lấy token để gọi API"). UI login/Admin là việc của giai đoạn P1.
///
/// Muốn có UI: tạo project Web (xem docs/abp-modules-plan.md) rồi thêm
/// <c>Volo.Account</c> + theme (<c>Volo.BasicTheme</c> hoặc <c>Volo.Abp.LeptonXTheme.Lite</c>)
/// trỏ vào project đó — ABP CLI chỉ thêm được phần UI khi có project Web.
/// </summary>
[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpOpenIddictAspNetCoreModule),
    // 🚨 C6a: đăng ký SignInManager<IdentityUser> — THIẾU thì password grant chết.
    typeof(Volo.Abp.Identity.AspNetCore.AbpIdentityAspNetCoreModule),
    // 🚨 C6b: đặt default challenge scheme — THIẾU thì API không token trả 500 thay vì 401.
    typeof(Volo.Abp.AspNetCore.Authentication.JwtBearer.AbpAspNetCoreAuthenticationJwtBearerModule),
    typeof(eCommerceEntityFrameworkCoreModule),
  // 🚨 `CAT-003` — **KHO TỆP MEDIA**: thiếu dòng này thì `IMediaStorage` **KHÔNG** được đăng ký
  // ⇒ **MỌI** POST tải ảnh trả `500` (`"code": null`, *"An internal error occurred"*) — KHÔNG phải
  // `400`/`403` có mã. 📌 Đã đo thật (probe `cat-003` 32 ca, 5 đạt). ⚠️ `ITransientDependency` trên lớp
  // hiện thực là **KHÔNG ĐỦ**: quét tự động **không** đăng ký được nó (xem chú thích `CatalogMediaModule`).
  typeof(eCommerce.Catalog.CatalogMediaModule),
    typeof(eCommerceApplicationModule),
    typeof(ChannelHub.ChannelHubApplicationModule),
    typeof(PaymentHub.PaymentHubApplicationModule),
    typeof(Tax.EntityFrameworkCore.TaxEntityFrameworkCoreModule),
    // 🚨 BẮT BUỘC: thiếu dòng này thì assembly Address.Application KHÔNG nằm trong đồ thị module
    // ⇒ ABP không nạp, không quét app service, không tạo endpoint ⇒ API trả 404 body rỗng (bài học C8/C16).
    // 🚨 BAT BUOC: thieu dong nay thi cac type trong shared/eCommerce.Kernel KHONG duoc dang ky DI.
    typeof(eCommerce.Kernel.eCommerceKernelModule),
    // 🚨 `INV-003`/`REC-001` — **ĐƯỜNG GHI CHUẨN CHO ADMIN** (mục 5 việc 4): nạp HttpApi của
    // `SettingManagement` ⇒ có endpoint `setting-management/*` ⇒ đổi setting qua API thì **cache tự được xoá**
    // (cả Redis **và** cache trong bộ nhớ tiến trình).
    // 📌 VÌ SAO BẮT BUỘC (bài học đã trả giá — `inv-003` §16.6): ghi `AbpSettings` bằng SQL + xoá cache tay
    // đã làm **4 phép đo cho kết quả SAI mà không có lỗi nào**; và **cache tầng 2 sống trong tiến trình**
    // nên "đổi setting" mà không khởi động lại Host ⇒ **giá trị CŨ vẫn có hiệu lực**.
    typeof(Volo.Abp.SettingManagement.AbpSettingManagementHttpApiModule),
    typeof(Address.Application.AddressApplicationModule),
    typeof(EInvoice.Application.EInvoiceApplicationModule),
    typeof(Signing.Application.SigningApplicationModule),
    typeof(Pricing.PricingApplicationModule),
    // 🚨 `CUS-001` — **BẮT BUỘC**: thiếu dòng này thì assembly `eCommerce.Customers.Application` **KHÔNG** nằm
    // trong đồ thị module ⇒ ABP không quét app service ⇒ **không tạo endpoint** ⇒ API trả **404 body rỗng**
    // dù build/test **xanh** (bài học C8/C16, đã trả giá).
    typeof(Customers.CustomersApplicationModule),
    // 🆕 `WP-22` (`NOT-001`) — module THÔNG BÁO. Thiếu dòng này ⇒ assembly Application không nằm trong
    // đồ thị module ⇒ API 404 body rỗng (bài học C8/C16).
    typeof(global::eCommerce.Notification.NotificationApplicationModule),
    // 🆕 `WP-24` (`PRO-002`) — module KHUYẾN MÃI. Thiếu dòng này ⇒ API 404 body rỗng (bài học C8/C16).
    typeof(global::eCommerce.Promotions.PromotionsApplicationModule),
    // 🆕 `WP-31` (`LOY-001`) — module ĐIỂM THƯỞNG. Thiếu dòng này ⇒ hiện thực `ILoyaltyEarnGateway` không được đăng ký (C8/C16).
    typeof(global::eCommerce.Loyalty.LoyaltyApplicationModule),
    // 🆕 `WP-20` (`SHP-001`) — module VẬN CHUYỂN (ShippingHub). Thiếu dòng này ⇒ assembly Application không nằm trong đồ thị module ⇒ API 404 body rỗng (C8/C16).
    typeof(global::eCommerce.ShippingHub.ShippingHubApplicationModule),
    // 🆕 `D-13`/`D-14` — tầng API **tường minh** `/api/v1/**` cho Web Admin Next.js.
    // ⚠️ Thiếu dòng này thì controller v1 **KHÔNG** được nạp (không có lỗi biên dịch) — cùng họ lỗi C8/C16.
    typeof(eCommerceHttpApiModule)
)]
public class eCommerceHttpApiHostModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<Volo.Abp.Uow.AbpUnitOfWorkDefaultOptions>(options =>
        {
            // Mọi thao tác ghi đi qua Unit of Work của ABP ⇒ transaction tự động ở tầng EF Core.
            options.TransactionBehavior = Volo.Abp.Uow.UnitOfWorkTransactionBehavior.Auto;
        });

        // 🚨 C6b — CẤU HÌNH AUTHENTICATION MẶC ĐỊNH (thiếu ⇒ API không token trả 404 body RỖNG thay vì 401):
        //
        // Host vừa là auth server vừa là resource server. Phía resource server BẮT BUỘC phải có một
        // scheme mặc định biết cách validate access token do chính OpenIddict phát ra.
        // Trước đây KHÔNG hề gọi AddAuthentication(...) ⇒ khi [Authorize] thất bại, challenge không có
        // scheme nào để gọi ⇒ sinh **404 body rỗng**.
        // Đã chẩn đoán bằng log `Microsoft.AspNetCore.Routing` = Debug:
        //   "Request matched endpoint 'eCommerce.Channels.ChannelAppService.GetShopsAsync'"
        //   ⇒ route KHỚP, lỗi nằm ở tầng xác thực (không phải routing).
        // Authority/Audience đọc từ appsettings (mục "AuthServer").
        context.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = configuration["AuthServer:Authority"];
                options.Audience = configuration["AuthServer:Audience"];

                // 🚨🚨 F-403 — SỬA LỖI "MỌI API GẮN QUYỀN TRẢ 403 DÙ ĐÃ CẤP QUYỀN" (đo được 14/10/2026).
                //
                // `JwtBearer` mặc định BẬT `MapInboundClaims` ⇒ nó ĐỔI TÊN claim theo khuôn WS-Federation cũ:
                //     `role` → `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`
                //     `sub`  → `http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier`
                //     `email`→ `.../claims/emailaddress`   ·   `unique_name` → `.../claims/name`
                //
                // Nhưng **ABP đọc tên NGẮN của OIDC** (`AbpClaimTypes`: `sub`, `role`, `email`,
                // `preferred_username`). Hệ quả đo được bằng log thật của `ChanDoanTuChoiQuyenHandler`:
                //     `claim vai trò : .../claims/role=admin`        ← token CÓ vai trò
                //     `ABP current user: id='' · IsAuthenticated=False · Roles=[(RỖNG)]`   ← ABP KHÔNG thấy
                //     `quyền: 'eCommerce.Channels.Sync' · định nghĩa: ✅ · cấp: ❌`
                // ⇒ `RolePermissionValueProvider` không có role nào để tra ⇒ **403**, dù DB đã cấp quyền.
                //
                // 🔎 Vì sao `[Authorize]` trần VẪN chạy (endpoint chỉ-cần-đăng-nhập trả 200): ASP.NET chỉ cần
                // `Identity.IsAuthenticated`, thứ KHÔNG phụ thuộc tên claim. Chỉ **máy phân quyền của ABP**
                // (đọc `sub`/`role` theo tên) mới hỏng — nên lỗi này **rất khó đoán** nếu không đo.
                //
                // ⚠️ Đã kiểm chứng toàn bộ mã nguồn: **không** chỗ nào dùng `ClaimTypes.*` hay `Identity.Name`
                // ⇒ tắt ánh xạ KHÔNG làm hỏng chỗ nào khác (xem ma trận 401/403/200 sau khi sửa).
                options.MapInboundClaims = false;

                // Giữ `Identity.Name` có giá trị (trước đây nhờ `unique_name` được ánh xạ sang `.../claims/name`).
                // Đặt TƯỜNG MINH để việc tắt ánh xạ không âm thầm làm `Name` rỗng — ABP dùng `preferred_username`.
                options.TokenValidationParameters.NameClaimType = "preferred_username";

                // ⚠️ DEV chạy http nên phải tắt; PRODUCTION phải BẬT lại (true) — nếu không sẽ
                // chấp nhận metadata qua kênh không mã hoá.
                options.RequireHttpsMetadata = false;

                // 🚨 C9: host TỰ PHÁT và TỰ VALIDATE token trong CÙNG một tiến trình ⇒ claim `aud`
                // do OpenIddict sinh không nhất thiết khớp giá trị "Audience" cấu hình, và việc
                // kiểm tra audience sẽ làm MỌI token hợp lệ bị từ chối (đã đo: có token vẫn 401).
                // ⇒ CHỈ bỏ kiểm tra audience ở Development. Production giữ mặc định (CÓ kiểm tra).
                if (string.Equals(configuration["ASPNETCORE_ENVIRONMENT"], "Development",
                        StringComparison.OrdinalIgnoreCase))
                {
                    options.TokenValidationParameters.ValidateAudience = false;
                }
            });

        // 🚨 VÁ XC-005 (D8 + §11): health check + correlation id.
        // ABP 10.7 KHÔNG kèm gói HealthChecks nào (đã quét DLL xác nhận) ⇒ dùng AddHealthChecks() có sẵn
        // của ASP.NET Core + một check tự viết ⇒ KHÔNG thêm dependency nào.
        context.Services.AddHealthChecks()
            .AddCheck<HealthChecks.DatabaseHealthCheck>("database");

        // 🚨 `S16` — bọc MỌI logger provider để biến lỗi ghi log thành metric + dòng dự phòng ra stderr.
        // 📌 Phải gọi Ở ĐÂY (sau khi WebApplicationBuilder đã thêm console/debug provider, trước khi build).
        context.Services.ThemDemLoiGhiLog();

        // 🚨 MỤC (2) — HẠ TẦNG HTTP CHO CƠ QUAN THUẾ (EINV-002 phát hiện F3: trước đây repo
        // KHÔNG có IHttpClientFactory). `AddHttpClient` nằm trong shared framework của ứng dụng web
        // ⇒ KHÔNG cần thêm gói NuGet nào.
        //
        // 📌 BaseUrl đọc từ cấu hình `TaxAuthority:BaseUrl`; hiện chưa có endpoint thật của CQT nên
        // để giá trị mặc định và GHI RÕ là chưa kiểm chứng được.
        // Nguồn danh mục ĐVHC chính thức (ADDR-001). BaseUrl đọc từ cấu hình để đổi môi trường.
        //
        // 🚨 `D-78` (BR-010) — GUARD KHỞI ĐỘNG: gọi **TRỰC TIẾP trong thân ConfigureServices**, TRƯỚC
        //    `AddHttpClient`. CẤM đặt trong lambda `http => { … }`: lambda chỉ chạy khi typed client được
        //    resolve lần đầu ⇒ host không dùng client sẽ KHÔNG chạy guard (đúng lỗi im lặng D-78 cảnh báo).
        eCommerce.Address.AddressSyncGuard.KiemTra(
            configuration.GetValue("Address:Sync:Enabled", defaultValue: false),
            configuration["Address:Sync:BaseUrl"],
            configuration["ASPNETCORE_ENVIRONMENT"]);

        context.Services.AddHttpClient<eCommerce.Address.ProvincesOpenApiSource>(http =>
        {
            var baseUrl = configuration["Address:Sync:BaseUrl"];
            http.BaseAddress = new Uri(string.IsNullOrWhiteSpace(baseUrl)
                ? "https://provinces.open-api.vn/"
                : baseUrl);
            http.Timeout = TimeSpan.FromSeconds(60);
        });
        // 🚨 `SAL-006` — **HẠ TẦNG HTTP CHO HOÀN TIỀN / TRUY VẤN VNPAY** (bổ sung 16/10/2026).
        //
        // **VÌ SAO Ở HOST, KHÔNG Ở MODULE:** `AddHttpClient` nằm trong shared framework của ứng dụng web
        // (`Microsoft.Extensions.Http`) — KHÔNG có trong `Volo.Abp.Ddd.Application`. Thêm gói đó vào module
        // **nghiệp vụ** là kéo hạ tầng web xuống tầng application (đúng thứ `XC-002` D12 cấm).
        // 📌 Cùng khuôn với `ProvincesOpenApiSource` và `TaxAuthorityClient` ở dưới.
        //
        // 🚨 VÌ SAO BẮT BUỘC (lỗi **im lặng** nếu thiếu): `VnPayPaymentProvider.RefundAsync`/`QueryStatusAsync`
        // cần `HttpClient`. Trước 16/10/2026 hai hàm đó là `NotImplementedException` nên **không ai** để ý
        // rằng `HttpClient` **chưa từng** được đăng ký. Nếu nay thiếu dòng dưới đây thì `_http` là `null`
        // ⇒ hàm trả *"Chưa cấu hình HttpClient"*. 📌 Triệu chứng: *"hoàn tiền luôn thất bại"* mà log
        // **không** có lỗi mạng nào ⇒ mất hàng giờ điều tra **sai hướng** (sang cổng, sang mạng, sang chứng từ).
        //
        // 🔒 Dùng **typed client** (KHÔNG `new HttpClient()` trong provider): tránh **cạn socket** khi job
        // đối soát chạy nhiều, và giữ **một** chỗ cấu hình `Timeout`/handler.
        // ⚠️ `BaseAddress` KHÔNG đặt ở đây: VNPay dùng **URL tuyệt đối** từ `VnPayOptions.TransactionApiUrl`
        // (đổi được giữa sandbox và thật **không cần** build lại). `Timeout` để **30 giây** — hoàn tiền là
        // thao tác tiền, chờ lâu hơn ném-lỗi-sớm; nhưng **cũng không** để vô hạn (job đối soát sẽ treo).
        context.Services.AddHttpClient<eCommerce.PaymentHub.Payments.VnPayPaymentProvider>(http =>
        {
            http.Timeout = TimeSpan.FromSeconds(30);
        });

        context.Services.AddHttpClient(eCommerce.TaxAuthority.TaxAuthorityClient.TenClientHttp, http =>
        {
            var baseUrl = configuration["TaxAuthority:BaseUrl"];
            http.BaseAddress = new Uri(string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost:9999/" : baseUrl);
            http.Timeout = TimeSpan.FromSeconds(30);
        });

        context.Services.AddTransient<eCommerce.TaxAuthority.TaxAuthorityClient>();

        // `ADDR-003` §6.3 — header `Idempotency-Key` của `POST normalize` (đè bản mặc định của module Address).
        context.Services.AddHttpContextAccessor();
        context.Services.AddTransient<
            eCommerce.Address.IAddressIdempotencyKeyAccessor, eCommerce.Address.HttpAddressIdempotencyKeyAccessor>();

        // `LOY-001` §6.1 — header `Idempotency-Key` của `POST /api/app/loyalty/redeem` (BR-013; đè bản mặc định "không có khoá ⇒ 0006" của module).
        context.Services.AddTransient<
            eCommerce.Loyalty.ILoyaltyIdempotencyKeyAccessor, eCommerce.Loyalty.HttpLoyaltyIdempotencyKeyAccessor>();
        // Connection string lấy từ appsettings.json (xem ConnectionStrings:Default).
        Configure<Volo.Abp.Data.AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = configuration.GetConnectionString(eCommerceConsts.DefaultConnectionStringName);
        });

        // Redis dùng cho cả cache và distributed lock.
        Configure<Volo.Abp.Caching.AbpDistributedCacheOptions>(options =>
        {
            // 🚨 C14 — ĐỒNG NHẤT CHỮ THƯỜNG: trước đây cache dùng "eCommerce:" (E HOA) còn lock dùng
            // "ecommerce:" (thường) ⇒ hai quy ước tiền tố trong cùng một hệ thống, rất dễ gõ sai khi
            // vận hành (gỡ cache/khoá treo bằng tay). Nay cả hai dùng "ecommerce:".
            options.KeyPrefix = "ecommerce:";
        });

        Configure<Volo.Abp.DistributedLocking.AbpDistributedLockOptions>(options =>
        {
            // 🚨 BUG ĐÃ SỬA (C12) — BẮT ĐƯỢC BẰNG `redis-cli MONITOR`, 13/10/2026:
            //
            // ABP ghép tiền tố với tên khoá **KHÔNG có dấu phân cách**: `KeyPrefix + name`.
            // Trước đây để `"eCommerce"` và tên khoá của module là `channel:shopee:...`
            // ⇒ khoá thật trong Redis là **`eCommercechannel:shopee:...`** (dính liền, chữ E hoa).
            // Hệ quả: (1) KHÔNG khớp quy ước `ecommerce:<module>:...` của `XC-003` BR-002;
            //          (2) rất dễ gõ sai khi vận hành/gỡ khoá treo bằng tay;
            //          (3) hai tiền tố khác hệ thống có thể dính vào nhau.
            // Nay dùng `"ecommerce:"` (chữ thường + CÓ dấu `:`) ⇒ khoá thật đúng quy ước:
            //   `ecommerce:channel:shopee:SHOP-1:token-refresh`
            options.KeyPrefix = "ecommerce:";
        });

        // 🔒 Provider lock thật (Redis). Bắt buộc khi chạy nhiều instance:
        // nếu chỉ có lock in-process, hai instance vẫn có thể refresh token cùng lúc → mất token.
        //
        // ⚠️ BÀI HỌC KHI CHẠY THẬT: worker dọn token của OpenIddict resolve IDistributedLockProvider
        // ngay lúc khởi động. Nếu Redis chưa lên, ConnectionMultiplexer.Connect() NÉM exception
        // ⇒ cả ứng dụng không start được. Vì vậy đặt AbortOnConnectFail = false để multiplexer
        // tiếp tục thử lại ở nền thay vì làm sập ứng dụng (đúng cả khi Redis restart lúc đang chạy).
        context.Services.AddSingleton<IDistributedLockProvider>(sp =>
        {
            var redisConfiguration = configuration["Redis:Configuration"] ?? "127.0.0.1:6379";
            var redisOptions = ConfigurationOptions.Parse(redisConfiguration);
            redisOptions.AbortOnConnectFail = false;

            var connection = ConnectionMultiplexer.Connect(redisOptions);
            return new RedisDistributedSynchronizationProvider(connection.GetDatabase());
        });

        // 🚨 `S16` — bọc `IAbpDistributedLock` để phát `lock_ttl_exceeded_total` KHI LEASE MẤT THẬT
        // (qua `HandleLostToken` của Medallion), không so thời gian với tham số `timeout` của ABP
        // (đó là thời gian CHỜ giành khoá, không phải TTL). Xem `DoThoiGianGiuKhoa`.
        context.Services.ThemDoThoiGianGiuKhoa();

        // Cấu hình ChannelHub / PaymentHub từ appsettings.json.
        Configure<ChannelHub.ChannelHubOptions>(configuration.GetSection("ChannelHub"));
        Configure<PaymentHub.Payments.PaymentHubOptions>(configuration.GetSection("PaymentHub"));

        // `SHP-001` lát `W20-2e` — cấu hình HÃNG vận chuyển (`ShippingHub:Providers:{code}:…`); ngưỡng vận hành ở ABP Setting `ShippingHub.*`.
        // 🔐 appsettings chỉ có khoá RỖNG; token/BaseUrl thật từ secret ngoài (BR-015). `EnableLiveCalls = false` ⇒ adapter MÔ PHỎNG (A3).
        Configure<ShippingHub.ShippingHubOptions>(configuration.GetSection("ShippingHub"));

        // Typed client tên `ghn` cho adapter GHN (module KHÔNG có gói `Microsoft.Extensions.Http` ⇒ không có IHttpClientFactory; khuôn VnPayPaymentProvider).
        // Timeout từng lời gọi do adapter tự áp từ Setting `ShippingHub.CallTimeoutSeconds` (CancellationToken), nên KHÔNG đặt `Timeout` ở đây. 0 URL thật.
        context.Services.AddHttpClient<ShippingHub.Carriers.Ghn.GhnCarrierProvider>(ShippingHub.Carriers.Ghn.GhnCarrierProvider.HttpClientName);

        // 🚨 VÁ LỖ HỔNG QUAN SÁT (F-403, đo được 14/10/2026): khi request có token hợp lệ nhưng THIẾU QUYỀN,
        // ASP.NET Core trả 403 và KHÔNG ghi một dòng log nào ở phía server ⇒ lỗi "mọi API gắn quyền đều 403"
        // ẩn được rất lâu (chỉ nhìn thấy ở phía client). Handler dưới đây ghi MỘT dòng Warning cho mỗi lần
        // từ chối, kèm dữ kiện chẩn đoán: quyền nào không đạt, quyền đó CÓ ĐƯỢC ĐỊNH NGHĨA hay không
        // (đúng nguyên nhân đã xảy ra thật ở Phase 0 — XC-004 D2/E3), các LOẠI claim đang có, giá trị claim
        // vai trò, và ICURRENTUSER.ROLES (góc nhìn của ABP).
        //
        // ⚠️ Handler này KHÔNG đổi quyết định cho phép/từ chối — nó chỉ ghi nhận rồi chuyển tiếp cho handler
        // mặc định ⇒ mã trạng thái 401/403 giữ nguyên. Việc đó được KIỂM CHỨNG bằng ma trận 401/403/200.
        context.Services.AddSingleton<
            Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler,
            Authorization.ChanDoanTuChoiQuyenHandler>();

        // Auto API controllers: mọi class implements IApplicationService tự thành REST endpoint.
        // 🚨 **TRẢ NỢ (vòng 29):** map vi phạm ràng buộc DB (`23505`/`23514`/`23503`) thành **lỗi nghiệp vụ**
        // thay vì `500`. Đã ĐO được `500` ở 3 chỗ trước khi làm việc này (ghi sổ trùng · giữ chỗ trùng nguồn ·
        // hai request đồng thời). 📌 Phải đăng ký ở **tầng Host** vì lỗi chỉ xuất hiện lúc `SaveChanges`
        // (sau khi app service đã trả về) — không tầng nào phía trong bắt được.
        Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
        {
            options.Filters.Add<HttpApi.Host.Filters.BoLocViPhamRangBuocDb>();
        });

        // 🚨 `ADDR-004` **§12** — **ÁNH XẠ MÃ LỖI NGHIỆP VỤ ⇒ HTTP STATUS** (18/10/2026, `S2`).
        //
        // 🔑 VÌ SAO PHẢI CÓ (đo được, không phải suy đoán): ABP mặc định trả **`403` cho MỌI `BusinessException`**
        // — kể cả *"không tìm thấy"*, *"liên kết trùng"* hay *"vượt trần"*. Hệ quả đo được ở probe `S2`:
        // ① client tưởng lỗi **phân quyền** trong khi thật ra **dữ liệu không tồn tại**;
        // ② mã `409`/`404` mà tài liệu cam kết **không bao giờ xuất hiện** ⇒ UI không phân biệt được
        //    *"thử lại được"* với *"phải sửa dữ liệu"*;
        // ③ trùng với `403` thật ⇒ mất khả năng chẩn đoán `F-403` (đúng thứ `ChanDoanTuChoiQuyenHandler` sinh ra để chống).
        // 📌 Dùng `AbpExceptionHttpStatusCodeOptions` của chính ABP thay vì tự viết exception filter: nó giữ
        // **nguyên payload** `{ error: { code, message, data } }` mà client đang dựa vào (`code` là nguồn sự thật — `D6`).
        Configure<Volo.Abp.AspNetCore.ExceptionHandling.AbpExceptionHttpStatusCodeOptions>(options =>
        {
            // ── Miền ĐỊA CHỈ (`ADDR-004` §12) ────────────────────────────────────────────────────
            options.Map(eCommerce.Address.AddressErrorCodes.KhongTimThayDiaChi, System.Net.HttpStatusCode.NotFound);          // 0101
            options.Map(eCommerce.Address.AddressErrorCodes.KhongTimThayDonVi, System.Net.HttpStatusCode.BadRequest);        // 0001
            options.Map(eCommerce.Address.AddressErrorCodes.XaKhongThuocTinh, System.Net.HttpStatusCode.BadRequest);         // 0003
            options.Map(eCommerce.Address.AddressErrorCodes.HuyenKhongDuocPhepOCap2, System.Net.HttpStatusCode.BadRequest);  // 0004
            options.Map(eCommerce.Address.AddressErrorCodes.PhienBanKhongHopLe, System.Net.HttpStatusCode.BadRequest);       // 0005
            options.Map(eCommerce.Address.AddressErrorCodes.MaDaDong, System.Net.HttpStatusCode.BadRequest);                 // 0006
            options.Map(eCommerce.Address.AddressErrorCodes.DaCoNoiDungDiaLy, System.Net.HttpStatusCode.Conflict);           // 0102
            options.Map(eCommerce.Address.AddressErrorCodes.ChuyenTrangThaiKhongHopLe, System.Net.HttpStatusCode.Conflict);  // 0103
            options.Map(eCommerce.Address.AddressErrorCodes.KhongXacDinhDuocDonVi, System.Net.HttpStatusCode.Conflict);      // 0104
            options.Map(eCommerce.Address.AddressErrorCodes.ThieuNoiDung, System.Net.HttpStatusCode.BadRequest);             // 0105
            options.Map(eCommerce.Address.AddressErrorCodes.ThieuCanCuXacMinh, System.Net.HttpStatusCode.BadRequest);        // 0106
            options.Map(eCommerce.Address.AddressErrorCodes.ConLienKetHieuLuc, System.Net.HttpStatusCode.Conflict);          // 0107

            // ── NẠP DANH MỤC ĐVHC (`ADDR-001` `D-240`, `WP-18`) ────────────────────────────────
            // 🔑 Trước WP-18 các mã `06xx` chỉ đi qua job (log). Khi có `ImportDatasetAsync`, chúng ĐI RA HTTP;
            // không map ⇒ ABP trả `403` ⇒ người dùng đi XIN QUYỀN trong khi lỗi thật là "file thiếu tỉnh".
            // 📌 8 dòng theo `D-240`; `0009` KHÔNG map (không reachable qua HTTP — `ApDung` luôn truyền căn cứ);
            // `eCommerce:Lock:0001` → `409` đã map ở khối hạ tầng chung bên dưới.
            options.Map(eCommerce.Address.AddressErrorCodes.MaKhongHopLe, System.Net.HttpStatusCode.BadRequest);                    // 0002
            options.Map(eCommerce.Address.AddressErrorCodes.HuyenKhongThuocTinh, System.Net.HttpStatusCode.BadRequest);              // 0007
            options.Map(eCommerce.Address.AddressErrorCodes.NguonDoiDonViCapTren, System.Net.HttpStatusCode.Conflict);               // 0008
            options.Map(eCommerce.Address.Sync.AdministrativeSyncErrorCodes.DanhMucRong, System.Net.HttpStatusCode.Conflict);       // 0601
            options.Map(eCommerce.Address.Sync.AdministrativeSyncErrorCodes.DanhMucQuaIt, System.Net.HttpStatusCode.Conflict);      // 0602
            options.Map(eCommerce.Address.Sync.AdministrativeSyncErrorCodes.ThieuCapBatBuoc, System.Net.HttpStatusCode.Conflict);   // 0603
            options.Map(eCommerce.Address.Sync.AdministrativeSyncErrorCodes.DongHangLoatVuotNguong, System.Net.HttpStatusCode.Conflict); // 0604
            options.Map(eCommerce.Address.Sync.AdministrativeSyncErrorCodes.DanhMucSaiDinhDang, System.Net.HttpStatusCode.BadRequest); // 0605

            // ── MÃ HÃNG — `ADDR-002` (`D-233`, `WP-18`) ────────────────────────────────────────
            // 🔑 Trước WP-18 **0** mã `05xx` được map ⇒ mọi lỗi ADDR-002 trả **`403`** (client đọc thành
            // "không có quyền"). Map đúng **6** mã reachable qua HTTP: `ResolveCarrierAddressCodeAsync`
            // (method công khai ⇒ ABP sinh route) + `TraMaHangAsync`. **KHÔNG** map `0506`/`0507`/`0508`/
            // `0509` — job-only ở WP-18 (chưa có đường HTTP gọi `LapKeHoach`) ⇒ thêm dòng khi mở đường đó.
            // 📌 Mã vẫn là nguồn sự thật (`D6`); HTTP chỉ phân loại "thử lại được" / "phải sửa dữ liệu".
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.KhongTimThayMaHang, System.Net.HttpStatusCode.NotFound);              // 0501
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.MaChuaXacMinh, System.Net.HttpStatusCode.Conflict);                 // 0502
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.AnhXaTrungLap, System.Net.HttpStatusCode.Conflict);                 // 0503
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.DonViDichDaDong, System.Net.HttpStatusCode.Conflict);               // 0504
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.ThieuThongTinBatBuoc, System.Net.HttpStatusCode.BadRequest);        // 0505
            options.Map(eCommerce.Address.Carrier.CarrierAddressErrorCodes.AnhXaNguocKhongDuyNhat, System.Net.HttpStatusCode.Conflict);        // 0510

            // ── CHUẨN HOÁ ĐỊA CHỈ — `ADDR-003` §6.3 (`WP-19`) ───────────────────────────────────
            // 📌 `0302`/`0305` hiện chỉ ném ở lời gọi in-process, `0313` là lỗi lập trình (map tường minh `500`,
            // `D-461`) — vẫn map đủ dải để không mã nào rơi về `403` khi lọt ra HTTP.
            options.Map(eCommerce.Address.AddressErrorCodes.KhongTuChuanHoaDuoc, System.Net.HttpStatusCode.UnprocessableEntity);          // 0302
            options.Map(eCommerce.Address.AddressErrorCodes.KhongCoSnapshotBaCap, System.Net.HttpStatusCode.UnprocessableEntity);         // 0305
            options.Map(eCommerce.Address.AddressErrorCodes.FileAnhXaKhongHopLe, System.Net.HttpStatusCode.BadRequest);                   // 0306
            options.Map(eCommerce.Address.AddressErrorCodes.FileAnhXaTrungHashKhacMetadata, System.Net.HttpStatusCode.Conflict);          // 0307
            options.Map(eCommerce.Address.AddressErrorCodes.ReviewDaDuocXuLy, System.Net.HttpStatusCode.Conflict);                        // 0308
            options.Map(eCommerce.Address.AddressErrorCodes.UngVienNgoaiDanhSach, System.Net.HttpStatusCode.BadRequest);                  // 0309
            options.Map(eCommerce.Address.AddressErrorCodes.DanhMucChuaNap, System.Net.HttpStatusCode.Conflict);                          // 0311
            options.Map(eCommerce.Address.AddressErrorCodes.AnhXaDaThayDoiSauKhiMoReview, System.Net.HttpStatusCode.Conflict);            // 0312
            options.Map(eCommerce.Address.AddressErrorCodes.DongAnhXaDaNgungHieuLuc, System.Net.HttpStatusCode.InternalServerError);      // 0313

            // ── SỔ ĐỊA CHỈ (`ADDR-004` phần B) ──────────────────────────────────────────────────
            options.Map(eCommerce.Customers.CustomerErrorCodes.LienKetDiaChiDaTonTai, System.Net.HttpStatusCode.Conflict);     // 0010
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongTimThayLienKet, System.Net.HttpStatusCode.NotFound);       // 0011
            options.Map(eCommerce.Customers.CustomerErrorCodes.MacDinhKhongHopLe, System.Net.HttpStatusCode.Conflict);         // 0012
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongSuaDuocLienKet, System.Net.HttpStatusCode.BadRequest);     // 0013
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongPhucHoiDuocLienKet, System.Net.HttpStatusCode.Conflict);   // 0014
            options.Map(eCommerce.Customers.CustomerErrorCodes.VuotTranDiaChi, System.Net.HttpStatusCode.BadRequest);          // 0015
            options.Map(eCommerce.Customers.CustomerErrorCodes.DiaChiKhongDungDuoc, System.Net.HttpStatusCode.BadRequest);     // 0016
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongTimThayKhach, System.Net.HttpStatusCode.NotFound);         // 0001

            // ── NHÓM KHÁCH (`CUS-001` `ADR-09` — `S3`) ─────────────────────────────────────────
            // 🚨 Đo được ngay ở probe `S3` (T14): thiếu dòng này thì "tạo trùng MÃ NHÓM" trả **`403`** —
            // 📌 client đọc thành *"tôi không có quyền"* trong khi thật ra **cần chọn mã khác**.
            // 🔑 `409` là ngữ nghĩa đúng: yêu cầu **hợp lệ về cú pháp** nhưng **xung đột dữ liệu hiện có**
            // (cùng họ với `0010` liên kết trùng ở trên). 📌 Mã vẫn là nguồn sự thật (`D6`): `0008` nói
            // *"chọn mã khác"*, `0003` nói *"người này đã là khách"* — hai việc khác nhau, hai chỉ dẫn khác nhau.
            options.Map(eCommerce.Customers.CustomerErrorCodes.MaNhomDaTonTai, System.Net.HttpStatusCode.Conflict);          // 0008

            // ── 🆕 `WP-07` — CẤP KHÁCH / ĐIỂM / CÔNG NỢ / CẤU HÌNH ────────────────────────────
            // 🔑 VÌ SAO PHẢI MAP: ABP trả **`403`** cho mọi `BusinessException` không được map ⇒ client đọc
            // thành *"bạn không có quyền"* rồi **đi xin quyền**, trong khi lỗi thật là *"không đủ điểm"* /
            // *"mã đã tồn tại"* — lỗi phân loại sai người dùng (bài học `INV-003` `0042`).
            options.Map(eCommerce.Customers.CustomerErrorCodes.DiemKhongDu, System.Net.HttpStatusCode.Conflict);            // 0018
            options.Map(eCommerce.Customers.CustomerErrorCodes.VuotHanMucNo, System.Net.HttpStatusCode.Conflict);           // 0019
            options.Map(eCommerce.Customers.CustomerErrorCodes.DiemKhongHopLe, System.Net.HttpStatusCode.BadRequest);        // 0017
            options.Map(eCommerce.Customers.CustomerErrorCodes.SoTienKhongHopLe, System.Net.HttpStatusCode.BadRequest);      // 0020
            options.Map(eCommerce.Customers.CustomerErrorCodes.MaCapKhachDaTonTai, System.Net.HttpStatusCode.Conflict);      // 0021
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongTimThayCapKhach, System.Net.HttpStatusCode.NotFound);    // 0022
            options.Map(eCommerce.Customers.CustomerErrorCodes.MaCauHinhDaTonTai, System.Net.HttpStatusCode.Conflict);       // 0023
            options.Map(eCommerce.Customers.CustomerErrorCodes.KhongTimThayCauHinh, System.Net.HttpStatusCode.NotFound);     // 0024
            options.Map(eCommerce.Customers.CustomerErrorCodes.TabKhongHopLe, System.Net.HttpStatusCode.BadRequest);         // 0026
            options.Map(eCommerce.Settings.SettingsErrorCodes.QuyenKhongTonTai, System.Net.HttpStatusCode.BadRequest);      // Settings 0001
            options.Map(eCommerce.Settings.SettingsErrorCodes.VaiTroKhongTonTai, System.Net.HttpStatusCode.BadRequest);     // Settings 0002

            // ── PHÁT LẠI DLQ (`S16b`, `XC-002`) ────────────────────────────────────────────────
            // 🔑 VÌ SAO PHẢI MAP (cùng lý do `ADDR-004` §12 ở trên): không map ⇒ ABP trả **`403`** cho
            // `BusinessException` ⇒ client đọc thành *"tôi không có quyền"* trong khi thật ra
            // **dữ liệu DLQ không cho phép phát lại**. 📌 Với thao tác nguy hiểm này, đọc sai nguyên nhân
            // nghĩa là người trực **xin quyền** thay vì **sửa `TenSuKien`/payload** — và sự kiện **nằm đó mãi**.
            // `409` = yêu cầu hợp lệ nhưng **trạng thái bản ghi** không cho phép (đã phát lại / không ánh xạ
            // được loại / payload không khớp). 🔒 Mã lỗi vẫn là nguồn sự thật (`0008`/`0009`/`0010`).
            options.Map(eCommerce.Messaging.MessagingErrorCodes.DaPhatLai, System.Net.HttpStatusCode.Conflict);                    // 0008
            options.Map(eCommerce.Messaging.MessagingErrorCodes.KhongXacDinhDuocLoaiSuKien, System.Net.HttpStatusCode.Conflict);   // 0009
            options.Map(eCommerce.Messaging.MessagingErrorCodes.PayloadKhongKhopLoaiSuKien, System.Net.HttpStatusCode.Conflict);   // 0010
            options.Map(eCommerce.Messaging.MessagingErrorCodes.KhongTimThay, System.Net.HttpStatusCode.NotFound);                  // 0007

            // ── 🆕 `WP-08` — BÁO CÁO (read-model) ────────────────────────────────────────────
            // 🔑 Cùng lý do các khối trên: không map ⇒ ABP trả **`403`** cho `BusinessException` ⇒ người dùng
            // tưởng *"không có quyền xem báo cáo"* và **đi xin quyền**, trong khi lỗi thật là *"khoảng ngày
            // sai"* / *"chứng từ có chiết khấu âm"*. 📌 Báo cáo là nơi ra quyết định ⇒ chẩn đoán sai ở đây
            // tốn thời gian của người không sửa được gì.
            options.Map(eCommerce.Reporting.ReportingErrorCodes.KhoangKhongHopLe, System.Net.HttpStatusCode.BadRequest);   // 0002
            options.Map(eCommerce.Reporting.ReportingErrorCodes.KhoangQuaDai, System.Net.HttpStatusCode.BadRequest);       // 0003
            options.Map(eCommerce.Reporting.ReportingErrorCodes.NguonKhongHopLe, System.Net.HttpStatusCode.BadRequest);    // 0001
            options.Map(eCommerce.Reporting.ReportingErrorCodes.DoanhThuAm, System.Net.HttpStatusCode.Conflict);           // 0004
            options.Map(eCommerce.Reporting.ReportingErrorCodes.DongMoCoi, System.Net.HttpStatusCode.Conflict);            // 0005
            options.Map(eCommerce.Reporting.ReportingErrorCodes.TonKhoAm, System.Net.HttpStatusCode.Conflict);             // 0006
            options.Map(eCommerce.Reporting.ReportingErrorCodes.DongTrung, System.Net.HttpStatusCode.Conflict);            // 0008
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ChungTuKhongCoDong, System.Net.HttpStatusCode.Conflict);   // 0009

            // 🆕 `WP-26` — VẬN HÀNH GĐ3 (dải `0010–0017`). Thiếu map ⇒ 403 thay vì 404/409/400.
            options.Map(eCommerce.Reporting.ReportingErrorCodes.LanChayKhongTonTai, System.Net.HttpStatusCode.NotFound);          // 0010
            options.Map(eCommerce.Reporting.ReportingErrorCodes.KyDaChot, System.Net.HttpStatusCode.Conflict);                    // 0011
            options.Map(eCommerce.Reporting.ReportingErrorCodes.KyChongLan, System.Net.HttpStatusCode.Conflict);                  // 0012
            options.Map(eCommerce.Reporting.ReportingErrorCodes.KhongHoTroRebuild, System.Net.HttpStatusCode.BadRequest);         // 0013
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ConLechChuaXuLy, System.Net.HttpStatusCode.Conflict);             // 0014
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, System.Net.HttpStatusCode.Conflict);   // 0015
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ThieuLyDo, System.Net.HttpStatusCode.BadRequest);                 // 0016
            options.Map(eCommerce.Reporting.ReportingErrorCodes.CheckpointKhongCo, System.Net.HttpStatusCode.Conflict);            // 0017
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ThieuGiaVon, System.Net.HttpStatusCode.Conflict);                  // 0018
            options.Map(eCommerce.Reporting.ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, System.Net.HttpStatusCode.Conflict);        // 0021

            // ── 🆕 `WP-22` — THÔNG BÁO (`NOT-001`, dải `0010–0020`) ─────────────────────────────
            // 🔑 Không map ⇒ ABP trả `403` cho mọi `BusinessException` ⇒ client đọc thành *"không có quyền"*
            // trong khi lỗi thật là *"template chưa publish"* / *"trùng khoá"* / *"thiếu trường"*. Mã lỗi vẫn
            // là nguồn sự thật (`D6`); HTTP chỉ phân loại "thử lại được" / "phải sửa dữ liệu".
            options.Map(eCommerce.Notification.NotificationErrorCodes.KhoaXungDot, System.Net.HttpStatusCode.Conflict);                  // 0010
            options.Map(eCommerce.Notification.NotificationErrorCodes.ChuyenTrangThaiKhongHopLe, System.Net.HttpStatusCode.Conflict);      // 0011
            options.Map(eCommerce.Notification.NotificationErrorCodes.TemplateChuaSanSang, System.Net.HttpStatusCode.BadRequest);          // 0012
            options.Map(eCommerce.Notification.NotificationErrorCodes.ThieuTruongBatBuoc, System.Net.HttpStatusCode.BadRequest);           // 0013
            options.Map(eCommerce.Notification.NotificationErrorCodes.DaBanGiaoRoi, System.Net.HttpStatusCode.Conflict);                   // 0014
            options.Map(eCommerce.Notification.NotificationErrorCodes.PlaceholderNgoaiWhitelist, System.Net.HttpStatusCode.BadRequest);     // 0015
            options.Map(eCommerce.Notification.NotificationErrorCodes.PhienBanBatBien, System.Net.HttpStatusCode.Conflict);                // 0016
            options.Map(eCommerce.Notification.NotificationErrorCodes.KhongTimThay, System.Net.HttpStatusCode.NotFound);                    // 0017
            options.Map(eCommerce.Notification.NotificationErrorCodes.LoChuaDuyet, System.Net.HttpStatusCode.Conflict);                    // 0018
            options.Map(eCommerce.Notification.NotificationErrorCodes.BiKhudupCuaSo, System.Net.HttpStatusCode.Conflict);                  // 0019
            options.Map(eCommerce.Notification.NotificationErrorCodes.BodyFormatKhongHoTro, System.Net.HttpStatusCode.BadRequest);         // 0020

            // ── 🆕 `WP-23` — KÊNH GỬI `NOT-002` (dải `0001–0009`) ────────────────────────────────
            // `0003` = kênh chưa sẵn sàng (fail-closed TRƯỚC mọi lời gọi mạng) ⇒ **503** (không phải 403).
            options.Map(eCommerce.Notification.NotificationErrorCodes.KenhGuiChuaSanSang, System.Net.HttpStatusCode.ServiceUnavailable); // 0003

            // ── Hạ tầng chung ──────────────────────────────────────────────────────────────────
            // Không giành được khoá phân tán ⇒ **409** (client thử lại được) — `ADDR-004` §12 ghi rõ.
            options.Map(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, System.Net.HttpStatusCode.Conflict);

            // ── 🆕 `WP-24` — KHUYẾN MÃI (`PRO-002` §4.4, 13 mã) ───────────────────────────────
            // 🔑 Không map ⇒ ABP trả `403` cho `BusinessException` ⇒ client đọc thành *"không có quyền"* trong khi
            // lỗi thật là *"cây quá lớn"* / *"hết lượt"* / *"sai trạng thái"*. Mã vẫn là nguồn sự thật (`D6`).
            options.Map(eCommerce.Promotions.PromotionErrorCodes.TreeTooLarge, System.Net.HttpStatusCode.BadRequest);            // 0001
            options.Map(eCommerce.Promotions.PromotionErrorCodes.CombinationExplosion, System.Net.HttpStatusCode.BadRequest);     // 0002
            options.Map(eCommerce.Promotions.PromotionErrorCodes.ConditionCycleDetected, System.Net.HttpStatusCode.BadRequest);  // 0003
            options.Map(eCommerce.Promotions.PromotionErrorCodes.InvalidConditionNode, System.Net.HttpStatusCode.BadRequest);     // 0004
            options.Map(eCommerce.Promotions.PromotionErrorCodes.EvaluationBudgetExceeded, System.Net.HttpStatusCode.UnprocessableEntity); // 0005
            options.Map(eCommerce.Promotions.PromotionErrorCodes.InvalidStatusTransition, System.Net.HttpStatusCode.Conflict);     // 0006
            options.Map(eCommerce.Promotions.PromotionErrorCodes.UsageLimitExceeded, System.Net.HttpStatusCode.Conflict);         // 0007
            options.Map(eCommerce.Promotions.PromotionErrorCodes.UnverifiedCodCondition, System.Net.HttpStatusCode.UnprocessableEntity); // 0008
            options.Map(eCommerce.Promotions.PromotionErrorCodes.DiscountExceedsOrder, System.Net.HttpStatusCode.BadRequest);     // 0009
            options.Map(eCommerce.Promotions.PromotionErrorCodes.RuleNotRegistered, System.Net.HttpStatusCode.BadRequest);        // 0010
            // 🆕 `PRO-001` (`W25-2`, `D-299`/`§7.6`) — map đủ `0101…0119` TRỪ `0109`/`0113` (giữ số, không đường ném).
            // Thiếu map ⇒ `BusinessException` rơi về 403, che lỗi thật (`0104`/`0119` hiện "không có quyền").
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherNotFound, System.Net.HttpStatusCode.NotFound);            // 0101
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherOutOfWindow, System.Net.HttpStatusCode.BadRequest);        // 0102
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherRevoked, System.Net.HttpStatusCode.Conflict);              // 0103
            options.Map(eCommerce.Promotions.PromotionErrorCodes.CustomerUsageLimitExceeded, System.Net.HttpStatusCode.Conflict);  // 0104
            options.Map(eCommerce.Promotions.PromotionErrorCodes.RedemptionNotReserved, System.Net.HttpStatusCode.Conflict);       // 0105
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherImmutable, System.Net.HttpStatusCode.Conflict);            // 0106
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherCodeInvalid, System.Net.HttpStatusCode.BadRequest);        // 0107
            options.Map(eCommerce.Promotions.PromotionErrorCodes.BatchSizeExceeded, System.Net.HttpStatusCode.BadRequest);         // 0108
            options.Map(eCommerce.Promotions.PromotionErrorCodes.VoucherChannelNotAllowed, System.Net.HttpStatusCode.BadRequest);  // 0110
            options.Map(eCommerce.Promotions.PromotionErrorCodes.RedemptionSumMismatch, System.Net.HttpStatusCode.InternalServerError); // 0111
            options.Map(eCommerce.Promotions.PromotionErrorCodes.MissingTenantContext, System.Net.HttpStatusCode.BadRequest);      // 0112
            options.Map(eCommerce.Promotions.PromotionErrorCodes.PromotionNotApproved, System.Net.HttpStatusCode.Conflict);        // 0114
            options.Map(eCommerce.Promotions.PromotionErrorCodes.SecondVoucherOnOrder, System.Net.HttpStatusCode.Conflict);        // 0115
            options.Map(eCommerce.Promotions.PromotionErrorCodes.OverrideLimitTooLow, System.Net.HttpStatusCode.Conflict);         // 0116
            options.Map(eCommerce.Promotions.PromotionErrorCodes.ReservationReleasedReplay, System.Net.HttpStatusCode.Conflict);   // 0117
            options.Map(eCommerce.Promotions.PromotionErrorCodes.CustomerRequiredForVoucher, System.Net.HttpStatusCode.BadRequest);// 0118
            options.Map(eCommerce.Promotions.PromotionErrorCodes.PromotionUsageLimitExceeded, System.Net.HttpStatusCode.Conflict); // 0119
            // ── 🆕 `WP-31` — ĐIỂM THƯỞNG (`LOY-001` §6.2, `W31-2c`; `0007` KHÔNG phát nên không có hằng) ──────────────
            // 🔑 Không map ⇒ ABP trả `403` cho `BusinessException` ⇒ client đọc thành *"không có quyền"* trong khi lỗi thật là
            // *"không đủ điểm"* / *"khoá bận"* / *"sai trạng thái"*. `0008`/`0013`/`0014` SRS ghi "không lộ HTTP" (log/metric); vẫn map
            // (400/500/500) để lỗi lập trình/thiếu tham chiếu của đường POS KHÔNG hiện thành `403`.
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InsufficientPoints, System.Net.HttpStatusCode.Conflict);              // 0001
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.NoEffectiveRule, System.Net.HttpStatusCode.InternalServerError);       // 0002
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidRedeemAmount, System.Net.HttpStatusCode.BadRequest);            // 0003
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.AccountNotFound, System.Net.HttpStatusCode.NotFound);                  // 0004
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.ConcurrencyConflict, System.Net.HttpStatusCode.Conflict);              // 0005
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.MissingIdempotencyKey, System.Net.HttpStatusCode.BadRequest);          // 0006
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.MissingReference, System.Net.HttpStatusCode.BadRequest);              // 0008
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.AccountNotActive, System.Net.HttpStatusCode.Conflict);                 // 0009
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidRedemptionTransition, System.Net.HttpStatusCode.Conflict);      // 0010
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidAccountTransition, System.Net.HttpStatusCode.Conflict);         // 0011
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.AccountHasUnusedPoints, System.Net.HttpStatusCode.Conflict);           // 0012
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidLedgerSign, System.Net.HttpStatusCode.InternalServerError);     // 0013
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.BalanceMismatch, System.Net.HttpStatusCode.InternalServerError);       // 0014
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidReturnParameters, System.Net.HttpStatusCode.Conflict);          // 0015
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.InvalidAdjustmentTransition, System.Net.HttpStatusCode.Conflict);      // 0016
            options.Map(eCommerce.Loyalty.LoyaltyErrorCodes.AdjustmentMissingReason, System.Net.HttpStatusCode.BadRequest);        // 0017

            // ── 🆕 `WP-20` — VẬN CHUYỂN (`SHP-001` §6.3, `W20-2f-2`; dải `eCommerce:Shipping:0101–0113`) ──────────────────
            // 🔑 Không map ⇒ ABP trả `403` cho `BusinessException` ⇒ client đọc thành *"không có quyền"* trong khi lỗi thật là *"hãng chưa cấu hình"* /
            // *"hãng từ chối"* / *"sai trạng thái"*. `0103` = hãng từ chối YÊU CẦU (tính phí / tạo / huỷ — `D-519`); `0113` = hãng không phản hồi ⇒ 502 (`D-512`).
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CarrierNotConfigured, System.Net.HttpStatusCode.BadRequest);                      // 0101
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.InvalidAddressForCarrier, System.Net.HttpStatusCode.BadRequest);                  // 0102
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CarrierRejected, System.Net.HttpStatusCode.BadRequest);                           // 0103
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.SubmitAttemptsExceeded, System.Net.HttpStatusCode.Conflict);                      // 0104
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.InvalidStatusTransition, System.Net.HttpStatusCode.Conflict);                     // 0105
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodChangeNotAllowed, System.Net.HttpStatusCode.BadRequest);                       // 0106
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.DonChuaCoDiaChiGiao, System.Net.HttpStatusCode.BadRequest);                       // 0107
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.VanDonCuChuaRoKetQua, System.Net.HttpStatusCode.Conflict);                        // 0108
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.DonChuaChotCod, System.Net.HttpStatusCode.BadRequest);                            // 0109
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.DonThieuCanNang, System.Net.HttpStatusCode.BadRequest);                           // 0110
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, System.Net.HttpStatusCode.BadRequest);                     // 0111
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CanNangVuotGioiHan, System.Net.HttpStatusCode.BadRequest);                        // 0112
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.HangKhongPhanHoi, System.Net.HttpStatusCode.BadGateway);                          // 0113
            // ── 🆕 `WP-21` — WEBHOOK / TRẠNG THÁI VẬN ĐƠN (`SHP-002` §6.2, `D-539`; dải `0201–0210`, cả 10 mã, 0 ngoại lệ) ──────────────────
            // `0204`/`0210` là mã nội bộ ("không lộ ra ngoài") ⇒ lọt ra HTTP là lỗi lập trình ⇒ `500` (khuôn `:388`/`:508`), không thành `403`.
            // `0205` = `409` cho đường Web Admin; webhook/đối soát không ném qua HTTP (D4). `0207` = `403` (ca `404 unknown_tenant` do kết quả receiver mang).
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.WebhookIpNotAllowed, System.Net.HttpStatusCode.Forbidden);                        // 0201
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.WebhookBadToken, System.Net.HttpStatusCode.Forbidden);                            // 0202
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.WebhookMalformed, System.Net.HttpStatusCode.BadRequest);                          // 0203
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.ShipmentNotMatched, System.Net.HttpStatusCode.InternalServerError);               // 0204
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, System.Net.HttpStatusCode.Conflict);             // 0205
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.ManualStatusNotAllowed, System.Net.HttpStatusCode.BadRequest);                    // 0206
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.WebhookNotConfigured, System.Net.HttpStatusCode.Forbidden);                       // 0207
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.ShipmentAlreadyTerminal, System.Net.HttpStatusCode.Conflict);                     // 0208
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.WebhookTooLarge, System.Net.HttpStatusCode.RequestEntityTooLarge);                // 0209
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.UnmappedProviderStatus, System.Net.HttpStatusCode.InternalServerError);           // 0210
            // ── 🆕 `WP-28` — ĐỔI COD (`SHP-003` §6.2; dải `0301–0315`, cả 15 mã) ──────────────────
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodShipmentNotFound, System.Net.HttpStatusCode.BadRequest);                          // 0301
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodChangeNotPermitted, System.Net.HttpStatusCode.BadRequest);                        // 0302
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodOtpInvalidOrExpired, System.Net.HttpStatusCode.BadRequest);                       // 0303
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAdjustDailyLimitExceeded, System.Net.HttpStatusCode.TooManyRequests);             // 0304
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAdjustNotPendingApproval, System.Net.HttpStatusCode.Conflict);                    // 0305
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodOtpAttemptsExceeded, System.Net.HttpStatusCode.TooManyRequests);                  // 0306
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodOtpNotSent, System.Net.HttpStatusCode.BadRequest);                                // 0307
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAmountInvalid, System.Net.HttpStatusCode.BadRequest);                             // 0308
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAdjustStateUnknown, System.Net.HttpStatusCode.Conflict);                          // 0309
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAmountMismatch, System.Net.HttpStatusCode.BadRequest);                            // 0310
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodProviderQuotaExceeded, System.Net.HttpStatusCode.TooManyRequests);                // 0311
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodReasonTooShort, System.Net.HttpStatusCode.BadRequest);                            // 0312
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAdjustInProgress, System.Net.HttpStatusCode.Conflict);                            // 0313
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodAmountChangedConcurrently, System.Net.HttpStatusCode.Conflict);                   // 0314
            options.Map(eCommerce.ShippingHub.ShippingHubErrorCodes.CodRequestKeyInvalid, System.Net.HttpStatusCode.BadRequest);                         // 0315
            options.Map(eCommerce.Kernel.Money.MoneyErrorCodes.CurrencyMismatch, System.Net.HttpStatusCode.BadRequest);           // Money 0001
            options.Map(eCommerce.Messaging.MessagingErrorCodes.PayloadConflict, System.Net.HttpStatusCode.Conflict);             // Messaging 0001
            options.Map(eCommerce.Messaging.MessagingErrorCodes.DangXuLy, System.Net.HttpStatusCode.Conflict);                    // Messaging 0002
            options.Map(eCommerce.Messaging.MessagingErrorCodes.KhoaKhongHopLe, System.Net.HttpStatusCode.BadRequest); // Messaging 0003
            // `SAL-006` — trả hàng/hoàn tiền (`D-654`: `Sales:0010` ⇒ 409, `0011` ⇒ 400). `Order:0001`/`0006`/`0010`
            // vẫn 403 ở WP-30.
            options.Map(eCommerce.Orders.SalesErrorCodes.PhieuTraKhongHopLe, System.Net.HttpStatusCode.Conflict);                  // Sales 0010
            options.Map(eCommerce.Orders.SalesErrorCodes.TraVuotSoDaMua, System.Net.HttpStatusCode.BadRequest);                    // Sales 0011
            options.Map(eCommerce.Orders.SalesErrorCodes.TraHangXungDotPhienBan, System.Net.HttpStatusCode.Conflict);              // Return 0002
            options.Map(eCommerce.Orders.SalesErrorCodes.TraHangNgoaiCuaSo, System.Net.HttpStatusCode.Conflict);                   // Return 0005
            options.Map(eCommerce.Orders.SalesErrorCodes.TraHangVuotSoHoan, System.Net.HttpStatusCode.Conflict);                   // Return 0007
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanTienKhongCoGiaoDich, System.Net.HttpStatusCode.Conflict);             // Return 0008
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanTienKhongRoKetQua, System.Net.HttpStatusCode.BadGateway);             // Return 0009
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanTienHetLanThu, System.Net.HttpStatusCode.BadRequest);                 // Return 0010
            options.Map(eCommerce.Orders.SalesErrorCodes.TienHoanChuaNgaNgu, System.Net.HttpStatusCode.Conflict);                  // Return 0012
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanTayThieuChungTu, System.Net.HttpStatusCode.BadRequest);               // Return 0013
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanQuaCongDangTat, System.Net.HttpStatusCode.Conflict);                  // Return 0015
            options.Map(eCommerce.Orders.SalesErrorCodes.HoanTienCongTuChoi, System.Net.HttpStatusCode.Conflict);                  // Return 0016
            options.Map(eCommerce.PaymentHub.Payments.PaymentErrorCodes.ConLanHoanChuaRo, System.Net.HttpStatusCode.Conflict);     // Payment 0011
            options.Map(eCommerce.PaymentHub.Payments.PaymentErrorCodes.NhieuGiaoDichDaThu, System.Net.HttpStatusCode.Conflict);   // Payment 0012
            // `PRO-002` D6 — client gửi OrderDiscount ≠ 0 (Sales).
            options.Map(eCommerce.Orders.SalesErrorCodes.KhongNhanGiamGiaNhapTay, System.Net.HttpStatusCode.BadRequest);           // Sales 0004
            // `PRO-001` `D-298` — tạo đơn có `VoucherRedemptionId` nhưng sổ giải trình không có giảm từ mã.
            options.Map(eCommerce.Orders.SalesErrorCodes.VoucherKhongCoGiam, System.Net.HttpStatusCode.BadRequest);                // Sales 0005
            // `SHP-003` (`D-626` (3)) — so-và-đặt COD theo vận đơn lệch; hiện chỉ ném trong handler sự kiện, map sẵn cho route sau này.
            options.Map(eCommerce.Orders.OrderErrorCodes.CodKhongKhopVanDon, System.Net.HttpStatusCode.Conflict);                  // Order 0013
        });

        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(eCommerceApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(ChannelHub.ChannelHubApplicationModule).Assembly);

            // 🚨 C16 — LỖI IM LẶNG NGHIÊM TRỌNG do các agent viết tài liệu phát hiện (13/10/2026).
            //
            // Nếu CHỈ đăng ký 2 assembly trên thì mọi app service của module MỚI sẽ **KHÔNG có endpoint**
            // ⇒ client nhận **404 body RỖNG** — đúng y triệu chứng đã gặp khi truy lỗi C8
            // (`/api/app/channel/shops` trả 404 dù Swagger liệt kê), và **không có lỗi biên dịch nào**.
            //
            // Từ GĐ0 trở đi sẽ có thêm nhiều module (Invoice, Signing, Shipping, Promotion, Reporting…)
            // ⇒ tự động đăng ký cho MỌI assembly `eCommerce*.Application` đã được nạp vào đồ thị module,
            // thay vì phải nhớ sửa tay ở đây mỗi lần thêm module (quên = 404 im lặng).
            var daDangKy = new HashSet<string>(StringComparer.Ordinal)
            {
                typeof(eCommerceApplicationModule).Assembly.GetName().Name!,
                typeof(ChannelHub.ChannelHubApplicationModule).Assembly.GetName().Name!
            };

            var asmModuleMoi = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic)
                .Where(a => a.GetName().Name is { } ten
                            && ten.StartsWith("eCommerce", StringComparison.Ordinal)
                            && ten.EndsWith(".Application", StringComparison.Ordinal))
                .OrderBy(a => a.GetName().Name, StringComparer.Ordinal)
                .ToList();

            foreach (var asm in asmModuleMoi)
            {
                if (daDangKy.Add(asm.GetName().Name!))
                {
                    options.ConventionalControllers.Create(asm);
                }
            }

            // Ghi ra log để vận hành THẤY được module nào đã được mở endpoint (không còn im lặng).
            Console.WriteLine(
                "[C16] ConventionalControllers đã đăng ký cho {0} assembly: {1}",
                daDangKy.Count, string.Join(", ", daDangKy.OrderBy(x => x, StringComparer.Ordinal)));
        });

        // ⚠️ OpenIddict mặc định BẮT BUỘC HTTPS cho mọi endpoint.
        // Development: cho phép HTTP để test bằng localhost (đặt trong appsettings.Development.json).
        // Production: để false (mặc định) và chạy sau HTTPS.
        var disableTransportSecurity = configuration.GetValue("AuthServer:DisableTransportSecurityRequirement", false);
        Configure<OpenIddictServerAspNetCoreOptions>(options =>
        {
            options.DisableTransportSecurityRequirement = disableTransportSecurity;
        });

        // ⚠️ BẢO MẬT: KHÔNG còn AddAlwaysAllowAuthorization().
        // Mọi API có [Authorize] giờ được bảo vệ bởi OpenIddict + permission của ABP.
        // Ở Development, ABP tự tạo chứng chỉ ký/mã hoá dev
        // (AbpOpenIddictAspNetCoreOptions.AddDevelopmentEncryptionAndSigningCertificate = true).
        // ⚠️ Production BẮT BUỘC cấu hình chứng chỉ thật và tắt tuỳ chọn dev này.

        context.Services.AddAbpSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
            {
                Title = "eCommerce API",
                Version = "v1",
                Description = "Modular monolith: Commerce core + ChannelHub + PaymentHub (auth qua OpenIddict)"
            });
            options.DocInclusionPredicate((_, _) => true);
            options.CustomSchemaIds(type => type.FullName);
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseRouting();
        app.UseCors();

        // 🚨 VÁ XC-005 (D2/BR-001/BR-002): gắn CorrelationId cho MỌI request và trả lại trong response.
        // Trước đây KHÔNG hề gọi middleware này ⇒ `CorrelationId` chỉ là cột rỗng trong bảng audit của ABP,
        // không nối được log giữa các tầng (đã kiểm chứng: 12/12 chỗ xuất hiện đều nằm trong migration).
        app.UseCorrelationId();

        // 🚨 KIỂM TRA ĐỘ PHỦ SỰ KIỆN (14/10/2026) — biến lỗi IM LẶNG thành lỗi ỒN ÀO.
        //
        // Lỗi thật: ChannelShopSyncer publish ChannelOrderPulledEto cho TỪNG đơn hàng kéo từ
        // Shopee/Lazada, nhưng KHÔNG có handler nào nhận. Đồng bộ vẫn báo THÀNH CÔNG và TIẾN CON TRỎ
        // ĐỒNG BỘ => sàn không gửi lại => đơn hàng MẤT VĨNH VIỄN mà không có lỗi nào được ghi.
        //
        // Vì sao kiểm tra lúc KHỞI ĐỘNG (không phải test): đây là bất biến về CẤU HÌNH DI của ứng dụng
        // đang chạy, không phải về logic — test không nạp cùng bộ module nên không thấy được.
        KiemTraDoPhuSuKien(context);

        // 🚨 KIỂM TRA BẤT BIẾN TÊN CLAIM (F-403, 14/10/2026) — cùng lý do: đây là bất biến về CẤU HÌNH
        // của ứng dụng đang chạy. Bật lại `MapInboundClaims` sẽ làm MỌI API gắn quyền trả 403 mà
        // KHÔNG có lỗi biên dịch và KHÔNG exception — đúng loại lỗi im lặng cần chặn.
        KiemTraBatBienTenClaim(context);

        // 🚨 `S5` — CẢNH BÁO KHI CHƯA CẤU HÌNH KHOÁ KÝ CỦA IPN (lỗi im lặng nguy hiểm: xem chú thích hàm).
        KiemTraCauHinhIpn(context);

        // 📊 Đo độ trễ request và phát http_request_duration_seconds (XC-005).
        // Đặt sớm để bao được cả thời gian xác thực/phân quyền.
        app.UseMiddleware<Observability.HttpRequestDurationMiddleware>();

        // 🔐 Bắt buộc: xác thực TRƯỚC phân quyền. OpenIddict chèn handler vào
        // AuthenticationMiddleware nên /connect/token được xử lý ở đây.
        app.UseAuthentication();
        app.UseAuthorization();

        // Lưu ý: dynamic background worker của ChannelHub được supervisor tự đăng ký lúc chạy,
        // không cần cấu hình worker nào ở đây.
        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "eCommerce API");
        });

        // 🚨 VÁ XC-005 (D8): endpoint health check. Trả 200/503, KHÔNG lộ chi tiết (BR-012).
        // ⚠️ `MapHealthChecks` là extension trên IEndpointRouteBuilder (không phải IApplicationBuilder)
        // ⇒ phải gọi qua UseEndpoints. Đặt TRƯỚC UseConfiguredEndpoints (hàm map controller của ABP).
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapHealthChecks("/health-status");
        });

        app.UseConfiguredEndpoints();
    }
    /// <summary>
    /// Báo cáo **độ phủ sự kiện** ngay khi khởi động: sự kiện nào được publish mà **không có người nhận**
    /// bị ghi log **Error** ⇒ biến lỗi **im lặng** (mất dữ liệu) thành lỗi **ồn ào ở mọi lần boot**.
    ///
    /// 🚨 Dùng **CHUNG** <see cref="IEventCoverageProbe"/> với quyết định
    /// **fail-closed** trong `ChannelShopSyncer` (lỗi #22). Trước đây chỗ này tự quét riêng ⇒ log lúc boot
    /// và hành vi lúc đồng bộ **có thể lệch nhau**; lệch theo hướng nguy hiểm nghĩa là log nói
    /// *"có người nhận"* trong khi đơn vẫn mất. Nay **một nguồn sự thật duy nhất**.
    ///
    /// ⚠️ Phạm vi quét là các assembly `eCommerce*` **ĐÃ NẠP** ⇒ log ghi rõ **số assembly đã quét** để nếu
    /// phạm vi không đầy đủ thì **nhìn thấy được**, thay vì im lặng cho ra kết quả "sạch" giả tạo
    /// (bài học C16: quét theo "assembly đã nạp" rất dễ thiếu).
    /// </summary>
    private static void KiemTraDoPhuSuKien(ApplicationInitializationContext context)
    {
        var logger = context.ServiceProvider
            .GetRequiredService<ILogger<eCommerceHttpApiHostModule>>();

        var probe = context.ServiceProvider
            .GetRequiredService<IEventCoverageProbe>();

        var ketQua = probe.KetQua.PhuSong;
        var soAssembly = probe.KetQua.SoAssemblyDaQuet;

        if (ketQua.CoSuKienBiBoQuen)
        {
            logger.LogError(
                "🚨 PHÁT HIỆN {SoLuong} SỰ KIỆN **MANG DỮ LIỆU** KHÔNG CÓ NGƯỜI NHẬN (đã quét {SoAssembly} assembly). " +
                "Sự kiện được publish nhưng không ai xử lý ⇒ DỮ LIỆU SẼ MẤT IM LẶNG.",
                ketQua.SuKienKhongCoNguoiNhan.Count, soAssembly);

            foreach (var ten in ketQua.SuKienKhongCoNguoiNhan)
            {
                logger.LogError("   • {TenSuKien} — KHÔNG có handler nào đăng ký nhận.", ten);
            }
        }

        // 🚨 SỰ KIỆN **THÔNG BÁO** (gắn `INotificationEvent`) không có người nhận ⇒ mức **Warning**, KHÔNG Error.
        // VÌ SAO TÁCH: dữ liệu của loại này **đã nằm trong DB** (ví dụ token mới đã ghi vào `ChnChannelShops`),
        // mất sự kiện chỉ khiến việc *thông báo* không xảy ra. Nếu gộp chung với loại mang dữ liệu thì log
        // boot sẽ có **dương tính giả** ở mọi lần khởi động ⇒ người đọc **bắt đầu bỏ qua** cảnh báo ⇒ và
        // **lỗi thật** (như lỗi #22) sẽ lọt qua. Đó chính là thứ cần tránh.
        if (ketQua.CoSuKienThongBaoBiBoQuen)
        {
            logger.LogWarning(
                "{SoLuong} sự kiện THÔNG BÁO chưa có người nhận (đã quét {SoAssembly} assembly) — KHÔNG mất dữ liệu " +
                "(dữ liệu đã ở trong DB), nhưng nếu bạn MONG ĐỢI ai đó xử lý thì đây là thiếu sót cần bổ sung.",
                ketQua.SuKienThongBaoKhongCoNguoiNhan.Count, soAssembly);

            foreach (var ten in ketQua.SuKienThongBaoKhongCoNguoiNhan)
            {
                logger.LogWarning("   • {TenSuKien} — chưa có handler (là sự kiện thông báo).", ten);
            }
        }

        if (!ketQua.CoSuKienBiBoQuen && !ketQua.CoSuKienThongBaoBiBoQuen)
        {
            logger.LogInformation(
                "Độ phủ sự kiện OK: {SoSuKien} hợp đồng sự kiện, tất cả đều có người nhận (đã quét {SoAssembly} assembly).",
                ketQua.SuKienCoNguoiNhan.Count, soAssembly);
        }
    }

    /// <summary>
    /// 🚨 **`S5` — CẢNH BÁO KHI CHƯA CẤU HÌNH `PaymentHub:VnPay:HashSecret`.**
    ///
    /// **VÌ SAO PHẢI LA LÊN (lỗi im lặng, mức 🔴):** `appsettings.json` của repo để `HashSecret: ""`. Với
    /// `HMACSHA512` thì **khoá rỗng vẫn tính ra hash** ⇒ nếu mã không kiểm, bất kỳ ai cũng **tự ký** được một
    /// IPN `vnp_ResponseCode=00` ⇒ hệ thống đánh dấu **đơn đã trả tiền** ⇒ **giao hàng miễn phí**
    /// (`PAY-001` §7.7.4 #1). 🔒 Guard thật nằm ở `VnPayPaymentProvider.VerifyWebhookAsync` (fail-closed);
    /// dòng log này chỉ để người vận hành **thấy ngay lúc khởi động** thay vì phát hiện qua *"IPN luôn bị từ chối"*.
    ///
    /// 📌 Ở `Development`, dòng này sẽ **luôn** xuất hiện nếu chưa đặt biến môi trường — và đó là **đúng**:
    /// `Warning` không phải lỗi, nhưng **im lặng** thì là.
    /// </summary>
    private static void KiemTraCauHinhIpn(ApplicationInitializationContext context)
    {
        var logger = context.ServiceProvider.GetRequiredService<ILogger<eCommerceHttpApiHostModule>>();
        var cauHinh = context.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();

        var biMat = cauHinh["PaymentHub:VnPay:HashSecret"];
        var tmnCode = cauHinh["PaymentHub:VnPay:TmnCode"];

        if (string.IsNullOrWhiteSpace(biMat))
        {
            logger.LogWarning(
                "CHƯA CẤU HÌNH `PaymentHub:VnPay:HashSecret` ⇒ endpoint IPN `/api/webhooks/vnpay` sẽ TỪ CHỐI " +
                "MỌI IPN (fail-closed, đúng thiết kế) và KHÔNG giao dịch thật nào được ghi nhận từ cổng. " +
                "📌 Đặt biến môi trường `PaymentHub__VnPay__HashSecret` (KHÔNG commit giá trị thật). [PAY-IPN-CHUA-CAU-HINH]");
        }
        else
        {
            // 🔑 KHÔNG in giá trị — chỉ in **độ dài** (đủ để phân biệt "rỗng" với "đã đặt", không đủ để lộ khoá).
            logger.LogInformation(
                "Cấu hình IPN: HashSecret đã đặt (độ dài {DoDai}) · TmnCode {TrangThaiTmn}. [PAY-IPN-DA-CAU-HINH]",
                biMat.Length,
                string.IsNullOrWhiteSpace(tmnCode) ? "RỖNG (không dựng được URL thanh toán)" : "đã đặt");
        }
    }

    /// <summary>
    /// 🚨 **Bất biến lúc khởi động cho tên claim (F-403).**
    ///
    /// `JwtBearer` mặc định **ĐỔI TÊN** claim của token sang khuôn WS-Federation cũ
    /// (`role` → `.../claims/role`, `sub` → `.../claims/nameidentifier`), trong khi **ABP đọc tên NGẮN OIDC**
    /// (`AbpClaimTypes`: `sub`, `role`, `email`). Bật lại ánh xạ ⇒ `ICurrentUser` **rỗng** ⇒ máy phân quyền
    /// của ABP từ chối **MỌI** người ⇒ **mọi API gắn quyền trả `403`**, mà:
    ///   • **không** lỗi biên dịch · **không** exception · app vẫn khởi động bình thường,
    ///   • endpoint **chỉ cần đăng nhập** vẫn trả `200` ⇒ tưởng hệ thống vẫn tốt.
    ///
    /// Vì vậy phải kiểm tra **lúc chạy thật** và **la ở mức Error**. Đây không phải chuyện lý thuyết: lỗi này
    /// đã tồn tại thật và được đo ra ngày 14/10/2026 (xem `docs/runtime-verification-report.md` §10).
    /// </summary>
    private static void KiemTraBatBienTenClaim(ApplicationInitializationContext context)
    {
        var logger = context.ServiceProvider
            .GetRequiredService<ILogger<eCommerceHttpApiHostModule>>();

        try
        {
            var jwt = context.ServiceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<
                    Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>>()
                .Get(JwtBearerDefaults.AuthenticationScheme);

            var loi = new List<string>();

            if (jwt.MapInboundClaims)
            {
                loi.Add(
                    "`MapInboundClaims = true` ⇒ claim `role`/`sub` bị ĐỔI TÊN sang khuôn WS-Federation, " +
                    "trong khi ABP đọc tên NGẮN OIDC ⇒ `ICurrentUser` RỖNG ⇒ MỌI API gắn quyền trả 403.");
            }

            if (!string.Equals(jwt.TokenValidationParameters.NameClaimType, "preferred_username", StringComparison.Ordinal))
            {
                loi.Add(
                    $"`NameClaimType = '{jwt.TokenValidationParameters.NameClaimType}'` (mong đợi " +
                    "'preferred_username') ⇒ `Identity.Name` có thể RỖNG dù token hợp lệ.");
            }

            if (loi.Count > 0)
            {
                foreach (var dong in loi)
                {
                    logger.LogError("🚨 BẤT BIẾN TÊN CLAIM BỊ VI PHẠM: {Dong}", dong);
                }
            }
            else
            {
                logger.LogInformation(
                    "Bất biến tên claim OK: MapInboundClaims = false · NameClaimType = '{NameClaimType}' " +
                    "(khớp tên claim NGẮN mà ABP đọc).",
                    jwt.TokenValidationParameters.NameClaimType);
            }
        }
        catch (Exception ex)
        {
            // Không đọc được cấu hình ⇒ KHÔNG được im lặng bỏ qua (đây là bất biến bảo mật).
            logger.LogError(ex, "Không kiểm tra được bất biến tên claim của JwtBearer.");
        }
    }
}
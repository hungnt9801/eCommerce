using System.Net;
using eCommerce.Application.Sales;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2f` — handler Sales `CodAdjustmentConfirmedEto` trên PostgreSQL/Redis thật, lấy từ DI của Host: tenant khác host giao lại,
/// sai thứ tự, guard và số tiền commit/rollback cùng nhau, giao đồng thời; `sal-003` TC-28 (map `eCommerce:Order:0013` ⇒ 409).
/// </summary>
[Collection("loyalty-host")]
public class SalesCodAdjustmentHostTests(LoyaltyHostFixture ha)
{
    public static TheoryData<bool> CoTenant => new() { false, true };

    private async Task<T> TrongTenantAsync<T>(Guid? tenant, Func<IServiceProvider, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(sp);
        await uow.CompleteAsync();
        return kq;
    }

    private Task<Guid> GieoDonAsync(Guid? tenant, decimal cod) => TrongTenantAsync(tenant, async sp =>
    {
        var id = Guid.NewGuid();
        var don = new Order(id, "COD-" + id.ToString("N")[..16], "web", tenant);
        don.DatVanChuyen(codAmount: cod);
        await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
        return id;
    });

    private Task<decimal?> CodAsync(Guid? tenant, Guid orderId)
        => TrongTenantAsync(tenant, async sp => (await sp.GetRequiredService<IRepository<Order, Guid>>().GetAsync(orderId, includeDetails: false)).CodAmount);

    private static CodAdjustmentConfirmedEto SuKien(Guid? tenant, Guid orderId, decimal cu, decimal moi, Guid? adjustmentId = null) => new()
    {
        EventId = Guid.NewGuid(),
        AggregateId = adjustmentId ?? Guid.NewGuid(),
        TenantId = tenant,
        OrderId = orderId,
        ShipmentId = Guid.NewGuid(),
        ProviderCode = "ghn",
        OldCodAmount = cu,
        NewCodAmount = moi,
        Currency = "VND",
    };

    private async Task GiaoAsync(CodAdjustmentConfirmedEto e)
    {
        using var scope = ha.Di.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OrderCodAdjustmentHandler>().HandleEventAsync(e);
    }

    private Task<long> DemGuardAsync(CodAdjustmentConfirmedEto e)
        => W212eGieo.DemAsync(ha.Nguon, """
            select count(*) from "MsgIdempotencyRecords" where "Scope" = 'CodAdjustConfirmed' and "KeyValue" = $1 and "TenantId" is null
            """, $"{e.TenantId?.ToString() ?? "host"}:{e.AggregateId}");

    private Task<long> DemLichSuAsync(Guid orderId)
        => W212eGieo.DemAsync(ha.Nguon, """select count(*) from "OrdStatusHistory" where "OrderId" = $1""", orderId);

    [Fact]
    public void Handler_duoc_dang_ky_voi_bus()
        => Assert.Contains(typeof(OrderCodAdjustmentHandler), ha.Di.GetRequiredService<IOptions<AbpDistributedEventBusOptions>>().Value.Handlers);

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC36_a_giao_hai_lan__doi_1_lan__ban_ghi_guard_o_host(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var orderId = await GieoDonAsync(tenant, 100_000m);
        var e = SuKien(tenant, orderId, 100_000m, 80_000m);

        await GiaoAsync(e);
        await GiaoAsync(e);   // tenant khác host: không 23505, không 0013

        Assert.Equal(80_000m, await CodAsync(tenant, orderId));
        Assert.Equal(1, await DemGuardAsync(e));
        Assert.Equal(0, await DemLichSuAsync(orderId));
    }

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC36_b_B_den_truoc_A__B_NEM_va_rollback_guard__sau_A_thi_B_ap(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var orderId = await GieoDonAsync(tenant, 100_000m);
        var a = SuKien(tenant, orderId, 100_000m, 80_000m);
        var b = SuKien(tenant, orderId, 80_000m, 70_000m);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(b));
        Assert.Equal(OrderErrorCodes.CodKhongKhopVanDon, loi.Code);
        Assert.Equal(100_000m, await CodAsync(tenant, orderId));
        Assert.Equal(0, await DemGuardAsync(b));

        await GiaoAsync(a);
        await GiaoAsync(b);
        await GiaoAsync(a);

        Assert.Equal(70_000m, await CodAsync(tenant, orderId));
    }

    [Fact]
    public async Task TC36_c_don_cua_tenant_khac_thi_0012__khong_doi_khong_de_ban_ghi()
    {
        var chu = Guid.NewGuid();
        var orderId = await GieoDonAsync(chu, 100_000m);
        var e = SuKien(Guid.NewGuid(), orderId, 100_000m, 80_000m);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(e));

        Assert.Equal(OrderErrorCodes.KhongTimThayDon, loi.Code);
        Assert.Equal(100_000m, await CodAsync(chu, orderId));
        Assert.Equal(0, await DemGuardAsync(e));
    }

    /// <summary>Bản ghi guard không chốt được (lỗi ở bước cuối, sau khi đơn đã ghi trong transaction).</summary>
    private sealed class StoreHongKhiChot(IIdempotencyStore trong) : IIdempotencyStore
    {
        public Task<IdempotencyRecord?> TimAsync(IdempotencyKey key, CancellationToken cancellationToken = default) => trong.TimAsync(key, cancellationToken);
        public Task ThemAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => trong.ThemAsync(record, cancellationToken);
        public Task CapNhatAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => throw new InvalidOperationException("chốt guard hỏng (giả)");
        public Task<int> XoaHetHanAsync(DateTime nowUtc, int toiDa, CancellationToken cancellationToken = default) => trong.XoaHetHanAsync(nowUtc, toiDa, cancellationToken);
    }

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task Guard_khong_chot_duoc_thi_COD_don_cung_khong_doi__giao_lai_ap_duoc(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var orderId = await GieoDonAsync(tenant, 100_000m);
        var e = SuKien(tenant, orderId, 100_000m, 80_000m);

        using (var scope = ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var handler = new OrderCodAdjustmentHandler(
                sp.GetRequiredService<IRepository<Order, Guid>>(),
                new IdempotencyGuard(new StoreHongKhiChot(sp.GetRequiredService<IIdempotencyStore>()), sp.GetRequiredService<IAbpDistributedLock>(), sp.GetRequiredService<IClock>()),
                sp.GetRequiredService<IUnitOfWorkManager>(),
                sp.GetRequiredService<ICurrentTenant>(),
                NullLogger<OrderCodAdjustmentHandler>.Instance);
            // Guard hiện có che lỗi gốc bằng lỗi chuyển trạng thái của chính nó ⇒ chỉ khẳng định là CÓ ném.
            Assert.NotNull(await Record.ExceptionAsync(() => handler.HandleEventAsync(e)));
        }

        Assert.Equal(100_000m, await CodAsync(tenant, orderId));
        Assert.Equal(0, await DemGuardAsync(e));

        await GiaoAsync(e);
        Assert.Equal(80_000m, await CodAsync(tenant, orderId));
    }

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task Giao_dong_thoi_cung_su_kien__doi_dung_1_lan(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        for (var i = 0; i < 5; i++)
        {
            var orderId = await GieoDonAsync(tenant, 100_000m);
            var e = SuKien(tenant, orderId, 100_000m, 80_000m);

            // Lượt thua được phép NÉM (inbox thử lại) nhưng không được ghi gì thêm.
            var luot = Enumerable.Range(0, 4).Select(_ => Task.Run(async () => await Record.ExceptionAsync(() => GiaoAsync(e)))).ToArray();
            var loi = await Task.WhenAll(luot);

            Assert.Contains(loi, x => x is null);
            Assert.Equal(80_000m, await CodAsync(tenant, orderId));
            Assert.Equal(1, await DemGuardAsync(e));
            await GiaoAsync(e);
        }
    }

    [Fact]
    public void SAL003_TC28_map_Order_0013_la_409()
    {
        using var scope = ha.Di.CreateScope();
        var finder = scope.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        Assert.Equal(HttpStatusCode.Conflict, finder.GetStatusCode(http, new BusinessException(OrderErrorCodes.CodKhongKhopVanDon)));
        Assert.NotEqual(HttpStatusCode.Conflict, finder.GetStatusCode(http, new BusinessException(OrderErrorCodes.KhongTimThayDon)));
    }
}

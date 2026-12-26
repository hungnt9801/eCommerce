using eCommerce.ShippingHub.Deliveries;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>`SHP-002` `TC-59` (`D-567`, WP-32) — <see cref="IDeliveredShipmentReader"/> lấy từ DI của Host trên PostgreSQL thật, và CHECK <c>CK_ShpShipments_ProviderDeliveredAt</c>.</summary>
[Collection("loyalty-host")]
public class ShippingHubMocGiaoHostTests(LoyaltyHostFixture ha)
{
    private static readonly DateTime Tu = new(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc);  // 30/11 00:00 giờ VN
    private static readonly DateTime Den = Tu.AddDays(1);

    private async Task<T> DocAsync<T>(Guid? tenant, Func<IDeliveredShipmentReader, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using (sp.GetRequiredService<ICurrentTenant>().Change(tenant))
        using (var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false))
        {
            var kq = await viec(sp.GetRequiredService<IDeliveredShipmentReader>());
            await uow.CompleteAsync();
            return kq;
        }
    }

    private async Task<W212eGieo.VanDon> GieoAsync(Guid? tenant, DateTime xacNhan, DateTime? moc, ShipmentStatus status = ShipmentStatus.Delivered, Guid? orderId = null, int generation = 1)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, status, tenant: tenant);
        await W212eGieo.ExecAsync(ha.Nguon,
            """update "ShpShipments" set "ConfirmedAtUtc" = $2, "ProviderDeliveredAtUtc" = $3::timestamptz, "OrderId" = $4, "Generation" = $5 where "Id" = $1""",
            v.ShipmentId, xacNhan, moc, orderId ?? v.OrderId, generation);
        return v with { OrderId = orderId ?? v.OrderId };
    }

    private async Task<List<DeliveredShipmentDto>> DocHetAsync(Guid? tenant, int pageSize)
    {
        var tat = new List<DeliveredShipmentDto>();
        for (var trang = 0; trang < 20; trang++)
        {
            var cuoi = tat.LastOrDefault();
            var p = await DocAsync(tenant, r => r.GetPageAsync(new GetDeliveredShipmentPageInput
            {
                FromUtc = Tu, ToUtc = Den, PageSize = pageSize, AfterConfirmedAtUtc = cuoi?.ConfirmedAtUtc, AfterShipmentId = cuoi?.ShipmentId,
            }));
            tat.AddRange(p.Items);
            if (!p.HasMore)
                return tat;
            Assert.Equal(pageSize, p.Items.Count);
        }

        throw new InvalidOperationException("Con trỏ không tiến: 20 trang vẫn HasMore.");
    }

    [Fact]
    public async Task TC59_cua_so_theo_moc_giao_theo_xac_nhan_ca_hai__moi_van_don_mot_lan_qua_nhieu_trang_cach_ly_tenant()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var cung = Tu.AddHours(6);
        var caHai = await GieoAsync(a, cung, Tu.AddHours(1));
        var theoMoc = await GieoAsync(a, Den.AddHours(9), Den.AddHours(-1));
        var theoXacNhan = await GieoAsync(a, cung, Tu.AddDays(-2));
        var trong = await GieoAsync(a, cung, null);
        await GieoAsync(a, Den, Den);                                              // biên phải không gồm
        await GieoAsync(a, cung, null, ShipmentStatus.Returned);
        var cuaB = await GieoAsync(b, cung, Tu.AddHours(1));

        var mot = await DocHetAsync(a, 1);                                         // trang 1 dòng ⇒ con trỏ đi giữa ba dòng cùng ConfirmedAtUtc
        Assert.Equal(4, mot.Count);
        Assert.Equal(new[] { caHai, theoMoc, theoXacNhan, trong }.Select(v => v.ShipmentId).Order(), mot.Select(i => i.ShipmentId).Order());
        Assert.Equal(mot.Select(i => i.ShipmentId), (await DocHetAsync(a, 1000)).Select(i => i.ShipmentId));
        Assert.Equal(theoMoc.ShipmentId, mot[^1].ShipmentId);                       // thứ tự theo ConfirmedAtUtc

        DeliveredShipmentDto Cua(W212eGieo.VanDon v) => mot.Single(i => i.ShipmentId == v.ShipmentId);
        Assert.Equal((caHai.OrderId, Tu.AddHours(1), cung), (Cua(caHai).OrderId, Cua(caHai).DeliveryEventAtUtc, Cua(caHai).ConfirmedAtUtc));
        Assert.Equal((cung, cung), (Cua(trong).DeliveryEventAtUtc, Cua(trong).ConfirmedAtUtc));
        Assert.All(mot, i => Assert.Equal((DateTimeKind.Utc, DateTimeKind.Utc), (i.DeliveryEventAtUtc.Kind, i.ConfirmedAtUtc.Kind)));

        Assert.Equal([cuaB.ShipmentId], (await DocHetAsync(b, 1000)).Select(i => i.ShipmentId));
        Assert.Empty(await DocHetAsync(Guid.NewGuid(), 1000));
    }

    [Fact]
    public async Task TC59_theo_don_tra_du_hai_van_don_da_giao__don_chua_giao_va_tenant_khac_vang_mat()
    {
        var a = Guid.NewGuid();
        var som = await GieoAsync(a, Tu.AddHours(1), Tu);
        var muon = await GieoAsync(a, Den.AddDays(3), null, orderId: som.OrderId, generation: 2);
        var mot = await GieoAsync(a, Tu.AddHours(2), null);
        var chua = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.OutForDelivery, tenant: a);
        var hoan = await GieoAsync(a, Tu.AddHours(2), null, ShipmentStatus.Returned);
        var khac = await GieoAsync(Guid.NewGuid(), Tu.AddHours(2), null);
        Guid[] don = [som.OrderId, mot.OrderId, chua.OrderId, hoan.OrderId, khac.OrderId];

        var kq = await DocAsync(a, r => r.GetByOrderIdsAsync(don));

        Assert.Equal([som.ShipmentId, mot.ShipmentId, muon.ShipmentId], kq.Select(i => i.ShipmentId)); // (ConfirmedAtUtc, ShipmentId)
        Assert.Equal(2, kq.Count(i => i.OrderId == som.OrderId));
    }

    /// <summary>SQL thô (i) mốc sau <c>ConfirmedAtUtc</c>, (ii) mốc trên vận đơn không <c>Delivered</c> ⇒ <c>23514</c> đúng tên CHECK; bằng <c>ConfirmedAtUtc</c> thì nhận.</summary>
    [Fact]
    public async Task TC59_SQL_tho_moc_sau_xac_nhan_hoac_khong_Delivered_bi_CHECK_chan_23514()
    {
        var giao = await GieoAsync(null, Tu, Tu);
        var hoan = await GieoAsync(null, Tu, null, ShipmentStatus.Returned);
        var dangGiao = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.OutForDelivery);

        foreach (var (id, moc) in new[] { (giao.ShipmentId, Tu.AddTicks(10)), (hoan.ShipmentId, Tu), (dangGiao.ShipmentId, Tu) })
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "ProviderDeliveredAtUtc" = $2 where "Id" = $1""", id, moc));
            Assert.Equal(("23514", "CK_ShpShipments_ProviderDeliveredAt"), (ex.SqlState, ex.ConstraintName));
        }
    }
}

using System.Security.Claims;
using eCommerce.Application.Contracts.Sales;
using eCommerce.Inventory;
using eCommerce.Orders;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` TC-48 (`D-653`, `AQ10` = (a)) — đường trả hàng cũ `IDonHangAppService.TraHangAsync` trên Host thật:
/// đơn đã giao và trả một phần bị chặn **trước** khi có chứng từ kho; đơn chưa giao trả hết vẫn như cũ.
/// </summary>
[Collection("loyalty-host")]
public class DonHangTraHangCuHostTests(LoyaltyHostFixture ha)
{
    private static readonly FulfillmentStatus[] DuongGiao =
    [
        FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
        FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
    ];

    private async Task<object?> DocAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    private async Task<(Guid DonId, string So, Guid KhoId, string Sku)> GieoDonAsync(FulfillmentStatus dungO)
    {
        var (donId, khoId) = (Guid.NewGuid(), Guid.NewGuid());
        var duoi = donId.ToString("N")[..10];
        var (so, sku) = ("W302BN2-" + duoi, "SKU-" + duoi);

        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await sp.GetRequiredService<IRepository<Warehouse, Guid>>()
            .InsertAsync(new Warehouse(khoId, "KHO-" + duoi, "Kho W302b N2"), autoSave: true);

        var don = new Order(donId, so, "web");
        don.AddLine(Guid.NewGuid(), sku, 3, 100_000m);
        foreach (var buoc in DuongGiao)
        {
            don.ChuyenThucHien(buoc, StatusActorType.Staff, Guid.NewGuid(), "X");
            if (buoc == dungO)
            {
                break;
            }
        }

        await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
        await uow.CompleteAsync();

        return (donId, so, khoId, sku);
    }

    private async Task<DonHangDto> TraHangAsync(Guid donId, TraHangInput input)
    {
        var adminId = (Guid)(await DocAsync("""select "Id" from "AbpUsers" where "NormalizedUserName" = 'ADMIN' and "TenantId" is null"""))!;
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(AbpClaimTypes.UserId, adminId.ToString()),
                new Claim(AbpClaimTypes.UserName, "admin"),
                new Claim(AbpClaimTypes.Role, "admin")
            ],
            "qa-w302b"));

        using var scope = ha.Di.CreateScope();
        using (scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi))
        {
            return await scope.ServiceProvider.GetRequiredService<IDonHangAppService>().TraHangAsync(donId, input);
        }
    }

    private async Task<long> DemChungTuAsync(string soDon)
        => (long)(await DocAsync("""select count(*) from "InvStockDocuments" where "Number" like $1""", $"TH-{soDon}%"))!;

    private async Task<int> TrucKetThucAsync(Guid donId)
        => (int)(await DocAsync("""select "ReturnStatus" from "OrdOrders" where "Id" = $1""", donId))!;

    [Theory]
    [InlineData(FulfillmentStatus.Delivered, false)]     // (i) đã giao, trả hết
    [InlineData(FulfillmentStatus.Delivered, true)]      // (i) đã giao, trả một phần
    [InlineData(FulfillmentStatus.Confirmed, true)]      // (ii) chưa giao, trả một phần
    [InlineData(FulfillmentStatus.OutForDelivery, true)] // (ii)
    public async Task TC48_i_ii__NEM_Order_0010__khong_chung_tu_kho__don_khong_doi(FulfillmentStatus trangThai, bool motPhan)
    {
        var (donId, so, khoId, sku) = await GieoDonAsync(trangThai);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TraHangAsync(donId, new TraHangInput
        {
            WarehouseId = khoId,
            Lines = motPhan ? [new TraHangLineDto { Sku = sku, Quantity = 1 }] : null
        }));

        Assert.Equal("eCommerce:Order:0010", loi.Code);
        Assert.Equal(0L, await DemChungTuAsync(so));
        Assert.Equal((int)ReturnStatus.Open, await TrucKetThucAsync(donId));
    }

    /// <summary>
    /// (iii) chưa giao + trả hết ⇒ như cũ, kể cả khi liệt kê dòng đủ số. (v) gọi lại trên đơn đã `Returned` ⇒ không NÉM,
    /// không thêm chứng từ; đúng cả khi trục giao là `Delivered`.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC48_iii_v__chua_giao_tra_het_nhu_cu__goi_lai_khong_ghi_them(bool lietKeDong)
    {
        var (donId, so, khoId, sku) = await GieoDonAsync(FulfillmentStatus.Confirmed);
        var input = new TraHangInput
        {
            WarehouseId = khoId,
            Lines = lietKeDong ? [new TraHangLineDto { Sku = sku, Quantity = 3 }] : null
        };

        Assert.Equal("Returned", (await TraHangAsync(donId, input)).Status);
        Assert.Equal(1L, await DemChungTuAsync(so));
        Assert.Equal(3L, await DocAsync(
            """select count(*) from "OrdStatusHistory" where "OrderId" = $1 and "Axis" = 'Closure'""", donId));

        await DocAsync("""update "OrdOrders" set "FulfillmentStatus" = $2 where "Id" = $1""", donId, (int)FulfillmentStatus.Delivered);
        Assert.Equal("Returned", (await TraHangAsync(donId, input)).Status);
        Assert.Equal(1L, await DemChungTuAsync(so));
    }
}

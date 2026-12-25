using eCommerce.Application.Sales;
using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using eCommerce.Settings;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.SettingManagement;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2h` trên PostgreSQL/Redis thật, lấy từ DI của Host: TC-46, TC-47 (i, v) của handler `ShipmentReturnedEto` và
/// TC-55 (i) của job quá hạn, gồm cả tenant khác host.
/// </summary>
[Collection("loyalty-host")]
public class SalesReturnShipmentHostTests(LoyaltyHostFixture ha)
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

    private Task<Guid> GieoDonAsync(Guid? tenant, params FulfillmentStatus[] duong) => TrongTenantAsync(tenant, async sp =>
    {
        var id = Guid.NewGuid();
        var don = new Order(id, "HOAN-" + id.ToString("N")[..16], "web", tenant);
        foreach (var buoc in duong)
        {
            don.ChuyenThucHien(buoc, StatusActorType.SystemJob, null, "DUNG");
        }

        await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
        return id;
    });

    private static readonly FulfillmentStatus[] ToiChoThuGom =
        [FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup];

    private static ShipmentReturnedEto SuKien(Guid? tenant, Guid orderId) => new()
    {
        TenantId = tenant,
        OrderId = orderId,
        ShipmentId = Guid.NewGuid(),
        ProviderCode = "ghn",
        TrackingCode = "H-" + orderId.ToString("N")[..12],
        ToStatus = ShipmentStatus.Returned,
        StatusSource = ShipmentStatusSource.Reconciliation,
        ConfirmedAtUtc = DateTime.UtcNow,
        CorrelationId = "corr-host-2h",
    };

    private async Task GiaoAsync(ShipmentReturnedEto e)
    {
        using var scope = ha.Di.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OrderShipmentReturnedHandler>().HandleEventAsync(e);
    }

    private Task<long> DemAsync(string sql, params object[] thamSo) => W212eGieo.DemAsync(ha.Nguon, sql, thamSo);

    private Task<long> DemGuardAsync(ShipmentReturnedEto e) => DemAsync("""
        select count(*) from "MsgIdempotencyRecords" where "Scope" = 'SHP' and "KeyValue" = $1 and "TenantId" is null
        """, $"{e.TenantId?.ToString() ?? "host"}:ghn:{e.TrackingCode}:Returned");

    private Task<long> DemLichSuAsync(Guid orderId) => DemAsync("""
        select count(*) from "OrdStatusHistory" where "OrderId" = $1 and "ReasonCode" = 'VAN_DON_HOAN'
          and "ActorType" = 'SystemJob' and "CorrelationId" = 'corr-host-2h'
        """, orderId);

    private Task<long> TrucThucHienAsync(Guid orderId) => DemAsync("""select "FulfillmentStatus" from "OrdOrders" where "Id" = $1""", orderId);

    private Task<long> DemDlqAsync(ShipmentReturnedEto e) => DemAsync("""
        select count(*) from "MsgDeadLetters" where "TenSuKien" = 'ShipmentReturnedEto' and "KhoaNghiepVu" = $1
        """, $"SHP:ghn:{e.TrackingCode}:Returned");

    [Fact]
    public void Handler_va_job_qua_han_resolve_duoc__handler_dang_ky_voi_bus()
    {
        Assert.Contains(typeof(OrderShipmentReturnedHandler), ha.Di.GetRequiredService<IOptions<AbpDistributedEventBusOptions>>().Value.Handlers);
        using var scope = ha.Di.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ReturnOverdueJob>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ReturnOverdueWorker>());
    }

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC46_i_vi__AwaitingPickup_toi_ReturnConfirmed__3_dong__giao_lai_0_dong__0_chung_tu_kho(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var orderId = await GieoDonAsync(tenant, ToiChoThuGom);
        var e = SuKien(tenant, orderId);
        var chungTu = await DemAsync("""select count(*) from "InvStockDocuments" """);

        await GiaoAsync(e);
        await GiaoAsync(e);

        Assert.Equal((long)FulfillmentStatus.ReturnConfirmed, await TrucThucHienAsync(orderId));
        Assert.Equal(3, await DemLichSuAsync(orderId));
        Assert.Equal(1, await DemGuardAsync(e));
        Assert.Equal(0, await DemDlqAsync(e));
        Assert.Equal(chungTu, await DemAsync("""select count(*) from "InvStockDocuments" """));
        Assert.Equal(0, await DemAsync("""select count(*) from "OrdReturns" where "OrderId" = $1""", orderId));
    }

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC47_i__Delivered__mot_dong_DLQ__don_khong_doi__khong_de_ban_ghi_guard(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var orderId = await GieoDonAsync(tenant, [.. ToiChoThuGom, FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered]);
        var e = SuKien(tenant, orderId);

        await GiaoAsync(e);

        Assert.Equal((long)FulfillmentStatus.Delivered, await TrucThucHienAsync(orderId));
        Assert.Equal(0, await DemLichSuAsync(orderId));
        Assert.Equal(0, await DemGuardAsync(e));
        Assert.Equal(1, await DemDlqAsync(e));
        Assert.Equal(1, await DemAsync("""
            select count(*) from "MsgDeadLetters" where "KhoaNghiepVu" = $1 and "TenantId" is not distinct from $2::uuid
              and "CorrelationId" = 'corr-host-2h'
            """, $"SHP:ghn:{e.TrackingCode}:Returned", (object?)tenant?.ToString() ?? DBNull.Value));
    }

    /// <summary>Phiếu 1 × 100.000 đã duyệt cách đây 15 ngày, trên đơn đã giao.</summary>
    private async Task<(Guid DonId, Guid PhieuId)> GieoPhieuQuaHanAsync(Guid? tenant)
    {
        var luc = DateTime.UtcNow;
        var khoId = Guid.NewGuid();
        var donId = Guid.NewGuid();
        var duoi = donId.ToString("N")[..10];
        var dongId = Guid.NewGuid();
        await TrongTenantAsync(tenant, async sp =>
        {
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>()
                .InsertAsync(new Warehouse(khoId, "KHO-" + duoi, "Kho W302h"), autoSave: true);
            var don = new Order(donId, "QH-" + duoi, "web", tenant);
            don.AddLine(dongId, "QH-" + duoi, 1, 100_000m);
            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                         FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                     })
            {
                don.ChuyenThucHien(buoc, StatusActorType.SystemJob, null, "DUNG", occurredAtUtc: luc.AddDays(-17));
            }

            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });
        // Đơn phải commit trước: tạo phiếu chạy trong UoW riêng.
        var returnId = await TrongTenantAsync(tenant, async sp => (await sp.GetRequiredService<OrderReturnService>().TaoPhieuAsync(
            donId, khoId, "HANG_LOI", null, [(dongId, 1)], "QH-" + duoi, StatusActorType.Staff, Guid.NewGuid(),
            sp.GetRequiredService<eCommerce.Inventory.ICustomerReturnGateway>().KiemKhoNhanAsync, luc.AddDays(-16))).Id);
        await TrongTenantAsync(tenant, async sp =>
            await sp.GetRequiredService<OrderReturnService>().DuyetAsync(returnId, StatusActorType.Staff, Guid.NewGuid(),
                sp.GetRequiredService<eCommerce.Inventory.ICustomerReturnGateway>().KiemKhoNhanAsync, luc.AddDays(-15)));

        return (donId, returnId);
    }

    /// <summary>
    /// Khoá `ReturnExpire:{tenant}:{ngày}` cho mỗi tenant một lượt mỗi ngày, mà job quét mọi tenant còn phiếu (kể cả phiếu ca khác để
    /// lại): không xoá thì ca chạy sau bị bỏ qua tuỳ thứ tự xUnit.
    /// </summary>
    private async Task<int> ChayJobAsync()
    {
        await using (var xoa = ha.Nguon.CreateCommand("""delete from "MsgIdempotencyRecords" where "Scope" = 'ReturnExpire' """))
        {
            await xoa.ExecuteNonQueryAsync();
        }

        using var scope = ha.Di.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ReturnOverdueJob>().ChayAsync();
    }

    private Task<long> DemPhieuAsync(Guid returnId, ReturnLifecycleStatus trangThai, ReturnGoodsStatus hang, ReturnRefundStatus tien, decimal daHoan = 0)
        => DemAsync("""
            select count(*) from "OrdReturns" where "Id" = $1 and "Status" = $2 and "GoodsStatus" = $3 and "RefundStatus" = $4
              and "RefundedAmount" = $5
            """, returnId, (int)trangThai, (int)hang, (int)tien, daHoan);

    private Task<long> DemLichSuHangAsync(Guid returnId)
        => DemAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "Axis" = 'Goods' """, returnId);

    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC55_i_iv__job_danh_dau_phieu_qua_han_dung_tenant__roi_huy_duoc(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var (donId, returnId) = await GieoPhieuQuaHanAsync(tenant);

        Assert.Equal(0, await ChayJobAsync());

        Assert.Equal(1, await DemPhieuAsync(returnId, ReturnLifecycleStatus.Approved, ReturnGoodsStatus.NotReturned, ReturnRefundStatus.Pending));
        Assert.Equal(1, await DemAsync("""
            select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "Axis" = 'Goods' and "ToStatus" = 4
              and "ActorType" = 'SystemJob' and length("CorrelationId") = 32 and "TenantId" is not distinct from $2::uuid
            """, returnId, (object?)tenant?.ToString() ?? DBNull.Value));

        await TrongTenantAsync(tenant, async sp =>
            await sp.GetRequiredService<OrderReturnService>().HuyAsync(returnId, "Khách không gửi", StatusActorType.Staff, Guid.NewGuid()));

        Assert.Equal(1, await DemPhieuAsync(returnId, ReturnLifecycleStatus.Cancelled, ReturnGoodsStatus.NotReturned, ReturnRefundStatus.NotRequired));
        Assert.Equal((long)ReturnStatus.Open, await DemAsync("""select "ReturnStatus" from "OrdOrders" where "Id" = $1""", donId));
        Assert.Equal(0, await DemAsync("""select sum("ReturnedQuantity") from "OrdOrderLines" where "OrderId" = $1""", donId));
    }

    /// <summary>TC-55 (v): hoàn tay một phần bằng đường thật khi shop không đòi nhận hàng, rồi quá hạn.</summary>
    [Theory]
    [MemberData(nameof(CoTenant))]
    public async Task TC55_v__da_hoan_tay_mot_phan__job_bo_qua__0_ghi(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var (_, returnId) = await GieoPhieuQuaHanAsync(tenant);
        await DatDoiNhanHangAsync("false");
        try
        {
            await TrongTenantAsync(tenant, async sp => await sp.GetRequiredService<OrderReturnService>().GhiNhanHoanTienAsync(
                returnId, new YeuCauHoanTay(1, 40_000m, "UNC-2H"), (_, _, _) => Task.FromResult<GiaoDichDaHoan?>(null),
                StatusActorType.Staff, Guid.NewGuid()));
        }
        finally
        {
            await DatDoiNhanHangAsync(null);
        }

        Assert.Equal(0, await ChayJobAsync());

        Assert.Equal(1, await DemPhieuAsync(returnId, ReturnLifecycleStatus.Approved, ReturnGoodsStatus.Awaiting, ReturnRefundStatus.Pending, 40_000m));
        Assert.Equal(0, await DemLichSuHangAsync(returnId));
    }

    private Task<bool> DatDoiNhanHangAsync(string? giaTri) => TrongTenantAsync(null, async sp =>
    {
        await sp.GetRequiredService<ISettingManager>().SetGlobalAsync(TenChinhSach.TraHang_DoiNhanHangMoiHoan, giaTri);
        return true;
    });

    /// <summary>Mỗi phiếu một UoW: phiếu ghi lịch sử hỏng thì rollback trọn, phiếu kia vẫn được đánh dấu.</summary>
    [Fact]
    public async Task Job__mot_phieu_hong_o_DB__phieu_do_khong_doi__phieu_kia_van_danh_dau()
    {
        Guid? tenant = Guid.NewGuid();
        var (_, hong) = await GieoPhieuQuaHanAsync(tenant);
        var (_, lanh) = await GieoPhieuQuaHanAsync(tenant);

        await using (await DatBayAsync("OrdReturnHistory", $"""new."ReturnId" = '{hong}' """))
        {
            Assert.Equal(1, await ChayJobAsync());
        }

        Assert.Equal(1, await DemPhieuAsync(hong, ReturnLifecycleStatus.Approved, ReturnGoodsStatus.Awaiting, ReturnRefundStatus.Pending));
        Assert.Equal(0, await DemLichSuHangAsync(hong));
        Assert.Equal(1, await DemPhieuAsync(lanh, ReturnLifecycleStatus.Approved, ReturnGoodsStatus.NotReturned, ReturnRefundStatus.Pending));
    }

    // ───────────────────────────── Lỗi DB thật ─────────────────────────────

    private sealed class Bay(Func<Task> go) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await go();
    }

    /// <summary>Trigger chỉ trong DB container của ca thử: INSERT khớp <paramref name="khi"/> thì NÉM.</summary>
    private async Task<IAsyncDisposable> DatBayAsync(string bang, string khi)
    {
        await LenhAsync("""create or replace function qa_w302h_no() returns trigger language plpgsql as $$ begin raise exception 'qa-w302h'; end $$""");
        await LenhAsync($"""create trigger qa_w302h before insert on "{bang}" for each row when ({khi}) execute function qa_w302h_no()""");
        return new Bay(() => LenhAsync($"""drop trigger qa_w302h on "{bang}" """));
    }

    private async Task LenhAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Lỗi ở dòng lịch sử CUỐI ⇒ cả ba bước lẫn bản ghi guard rollback, không DLQ; phát lại chạy được (`D-651` (2)(4)).</summary>
    [Fact]
    public async Task Loi_DB_giua_duong_di__NEM__0_ghi_0_guard_0_DLQ__phat_lai_duoc()
    {
        var orderId = await GieoDonAsync(null, ToiChoThuGom);
        var e = SuKien(null, orderId);

        await using (await DatBayAsync(
                         "OrdStatusHistory", $"""new."OrderId" = '{orderId}' and new."ToStatus" = {(int)FulfillmentStatus.ReturnConfirmed}"""))
        {
            var loi = await Assert.ThrowsAnyAsync<Exception>(() => GiaoAsync(e));
            Assert.Contains("qa-w302h", loi.ToString(), StringComparison.Ordinal);
        }

        Assert.Equal((long)FulfillmentStatus.AwaitingPickup, await TrucThucHienAsync(orderId));
        Assert.Equal(0, await DemLichSuAsync(orderId));
        Assert.Equal(0, await DemGuardAsync(e));
        Assert.Equal(0, await DemDlqAsync(e));

        await GiaoAsync(e);
        Assert.Equal(3, await DemLichSuAsync(orderId));
    }

    [Fact]
    public async Task TC47_iv__ghi_DLQ_hong_o_DB__NEM__0_ghi__phat_lai_duoc()
    {
        var orderId = await GieoDonAsync(null, [.. ToiChoThuGom, FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered]);
        var e = SuKien(null, orderId);

        await using (await DatBayAsync("MsgDeadLetters", $"""new."KhoaNghiepVu" = 'SHP:ghn:{e.TrackingCode}:Returned' """))
        {
            var loi = await Assert.ThrowsAnyAsync<Exception>(() => GiaoAsync(e));
            Assert.Contains("qa-w302h", loi.ToString(), StringComparison.Ordinal);
        }

        Assert.Equal(0, await DemDlqAsync(e));
        Assert.Equal(0, await DemGuardAsync(e));
        Assert.Equal(0, await DemLichSuAsync(orderId));

        await GiaoAsync(e);
        Assert.Equal(1, await DemDlqAsync(e));
    }

    [Theory]
    [InlineData(false)]     // trục 4 `Returned` (đường cũ A7)
    [InlineData(true)]      // `IsCancelled`
    public async Task TC47_v__don_da_ket_thuc_con_AwaitingPickup__mot_dong_DLQ__khong_NEM(bool daHuy)
    {
        var orderId = await GieoDonAsync(null, ToiChoThuGom);
        await LenhAsync(daHuy
            ? """update "OrdOrders" set "IsCancelled" = true where "Id" = $1"""
            : """update "OrdOrders" set "ReturnStatus" = 4 where "Id" = $1""", orderId);
        var e = SuKien(null, orderId);

        await GiaoAsync(e);

        Assert.Equal((long)FulfillmentStatus.AwaitingPickup, await TrucThucHienAsync(orderId));
        Assert.Equal(0, await DemLichSuAsync(orderId));
        Assert.Equal(1, await DemDlqAsync(e));
    }

    [Theory]
    [InlineData(FulfillmentStatus.OutForDelivery, 2)]
    [InlineData(FulfillmentStatus.DeliveryFailed, 2)]
    [InlineData(FulfillmentStatus.Returning, 1)]
    [InlineData(FulfillmentStatus.ReturnConfirmed, 0)]
    public async Task TC46_ii_toi_v__so_dong_lich_su_theo_trang_thai_cua_don(FulfillmentStatus tu, int soDong)
    {
        FulfillmentStatus[] them = tu switch
        {
            FulfillmentStatus.OutForDelivery => [FulfillmentStatus.OutForDelivery],
            FulfillmentStatus.DeliveryFailed => [FulfillmentStatus.OutForDelivery, FulfillmentStatus.DeliveryFailed],
            FulfillmentStatus.Returning => [FulfillmentStatus.OutForDelivery, FulfillmentStatus.Returning],
            _ => [FulfillmentStatus.OutForDelivery, FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed]
        };
        var orderId = await GieoDonAsync(null, [.. ToiChoThuGom, .. them]);
        var e = SuKien(null, orderId);

        await GiaoAsync(e);

        Assert.Equal((long)FulfillmentStatus.ReturnConfirmed, await TrucThucHienAsync(orderId));
        Assert.Equal(soDong, await DemLichSuAsync(orderId));
        Assert.Equal(0, await DemDlqAsync(e));
    }
}

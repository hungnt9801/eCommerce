using System.Net;
using System.Security.Claims;
using eCommerce.Inventory;
using eCommerce.Application.Sales;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Events;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2a` trên Host thật (PostgreSQL 17 + Redis, migration do `DbMigrator` áp): "không đứt giữa lát" qua
/// app service (UoW, quyền, unique/CHECK thật), huỷ phiếu + `SAL-003` CR-3, và `TC-49` (i) bản đồ mã HTTP.
/// </summary>
[Collection("loyalty-host")]
public partial class SalesOrderReturnHostTests(LoyaltyHostFixture ha)
{
    internal async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(sp);
        await uow.CompleteAsync();
        return kq;
    }

    internal async Task<object?> DocAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    /// <summary>Mỗi lời gọi một scope + UoW riêng (interceptor của ABP), dưới danh nghĩa `admin` đã seed — không stub quyền.</summary>
    internal async Task<T> GoiAsync<T>(Func<IOrderReturnAppService, Task<T>> viec)
    {
        var adminId = (Guid)(await DocAsync("""select "Id" from "AbpUsers" where "NormalizedUserName" = 'ADMIN' and "TenantId" is null"""))!;

        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(AbpClaimTypes.UserId, adminId.ToString()),
                new Claim(AbpClaimTypes.UserName, "admin"),
                new Claim(AbpClaimTypes.Role, "admin")
            ],
            "qa-w302a"));

        using (sp.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi))
        {
            return await viec(sp.GetRequiredService<IOrderReturnAppService>());
        }
    }

    /// <summary>
    /// Phiếu của ca trước không được ảnh hưởng ca sau (số phiếu cấp theo số phiếu trong ngày). Xoá phiếu thì số được cấp lại,
    /// nên phải xoá cả chứng từ kho `TH-RT-*`: còn sót thì cổng kho coi là gọi lại và bỏ qua ghi sổ.
    /// </summary>
    internal async Task DonPhieuCuAsync()
    {
        if (_giuPhieuCu)
        {
            return;
        }

        foreach (var bang in new[] { "OrdRefunds", "OrdReturnHistory", "OrdReturnLines", "OrdReturns" })
        {
            await using var cmd = ha.Nguon.CreateCommand($"""delete from "{bang}" """);
            await cmd.ExecuteNonQueryAsync();
        }

        await DocAsync("""
            with ct as (select "Id" from "InvStockDocuments" where "Number" like 'TH-RT-%'),
                 so as (delete from "InvStockLedger" where "ReferenceLineId" in
                           (select "Id" from "InvStockDocumentLines" where "StockDocumentId" in (select "Id" from ct))),
                 dong as (delete from "InvStockDocumentLines" where "StockDocumentId" in (select "Id" from ct))
            delete from "InvStockDocuments" where "Id" in (select "Id" from ct)
            """);
    }

    /// <summary>Đơn đã giao, một dòng 3 cái × 100.000, trong đó <paramref name="daTraTruoc"/> đã trả/đang giữ từ trước.</summary>
    internal async Task<(Guid DonId, Guid DongId, Guid KhoId, string Sku)> GieoDonDaGiaoAsync(int daTraTruoc = 0)
    {
        await DonPhieuCuAsync();

        var donId = Guid.NewGuid();
        var dongId = Guid.NewGuid();
        var khoId = Guid.NewGuid();
        var duoi = donId.ToString("N")[..10];
        var sku = "W302A-" + duoi;
        var nguoi = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>()
                .InsertAsync(new Warehouse(khoId, "KHO-" + duoi, "Kho W302a"), autoSave: true);

            var don = new Order(donId, "W302A-" + duoi, "web");
            var dong = don.AddLine(dongId, sku, 3, 100_000m);
            if (daTraTruoc > 0)
            {
                dong.TangTra(daTraTruoc);
            }

            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                         FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                     })
            {
                don.ChuyenThucHien(buoc, StatusActorType.Staff, nguoi, "X");
            }

            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });

        return (donId, dongId, khoId, sku);
    }

    internal static CreateOrderReturnInput YeuCau(Guid donId, Guid dongId, Guid khoId, int soLuong) => new()
    {
        OrderId = donId,
        WarehouseId = khoId,
        ReasonCode = "HANG_LOI",
        IdempotencyKey = "W302A-" + Guid.NewGuid().ToString("N"),
        Lines = [new CreateOrderReturnLineInput { OrderLineId = dongId, Quantity = soLuong }]
    };

    /// <summary>
    /// Tạo phiếu thẳng qua dịch vụ miền trong một UoW thật — cho các ca **không** đo đường tạo, để mỗi ca đỏ đúng vì điều nó kiểm.
    /// Đường tạo qua app service do ca "không đứt" đo.
    /// </summary>
    internal Task<(Guid Id, string ReturnNumber)> TaoQuaDichVuAsync(
        Guid donId, Guid dongId, Guid khoId, int soLuong, DateTime? atUtc = null)
        => TrongUowAsync(async sp =>
        {
            var phieu = await sp.GetRequiredService<OrderReturnService>().TaoPhieuAsync(
                donId, khoId, "HANG_LOI", null, [(dongId, soLuong)], "W302A-" + Guid.NewGuid().ToString("N"),
                StatusActorType.Staff, Guid.NewGuid(), KiemKho(sp), atUtc);
            return (phieu.Id, phieu.ReturnNumber);
        });

    /// <summary>Phép kiểm kho thật của `Inventory`, như app service truyền vào dịch vụ miền.</summary>
    private static Func<Guid, Task> KiemKho(IServiceProvider sp)
        => sp.GetRequiredService<ICustomerReturnGateway>().KiemKhoNhanAsync;

    /// <summary>`Status|GoodsStatus|RefundStatus|RefundedAmount|Version`.</summary>
    internal async Task<string> PhieuAsync(Guid returnId)
        => (string)(await DocAsync("""
            select concat_ws('|', "Status", "GoodsStatus", "RefundStatus", "RefundedAmount"::bigint, "Version")
            from "OrdReturns" where "Id" = $1
            """, returnId))!;

    private async Task<int> TrucKetThucAsync(Guid donId)
        => (int)(await DocAsync("""select "ReturnStatus" from "OrdOrders" where "Id" = $1""", donId))!;

    internal async Task<int> DaGiuAsync(Guid dongId)
        => (int)(await DocAsync("""select "ReturnedQuantity" from "OrdOrderLines" where "Id" = $1""", dongId))!;

    private async Task<long> DemLichSuAsync(Guid returnId, string truc)
        => (long)(await DocAsync(
            """select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "Axis" = $2""", returnId, truc))!;

    // ── Không đứt giữa lát ───────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task W302a_tao_duyet_nhan_du__dong_khi_chua_hoan_du_NEM_Return_0012__hoan_du_thi_Closed()
    {
        var (donId, dongId, khoId, sku) = await GieoDonDaGiaoAsync(daTraTruoc: 1);

        var phieu = await GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khoId, 2)));

        Assert.Equal("3|1", await DocAsync(
            """select concat_ws('|', "OrderLineQuantitySnapshot", "ReturnedBeforeQuantity") from "OrdReturnLines" where "ReturnId" = $1""",
            phieu.Id));
        Assert.Equal("0|0|1|0|0", await PhieuAsync(phieu.Id));

        await GoiAsync(s => s.DuyetAsync(phieu.Id));
        await GoiAsync(s => s.NhanHangAsync(phieu.Id, new ReceiveOrderReturnInput
        {
            ReceiptRevision = 1,
            Lines = [new ReceiveOrderReturnLineInput { ReturnLineId = phieu.Lines[0].Id, ReceivedQuantity = 2, Disposition = "Restock" }]
        }));
        Assert.Equal(1L, await DocAsync("""select count(*) from "InvStockLedger" where "Sku" = $1""", sku));

        var chuaHoan = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.DongAsync(phieu.Id)));
        Assert.Equal("eCommerce:Return:0012", chuaHoan.Code);

        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, Hoan(1, 50_000m)));
        var conThieu = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.DongAsync(phieu.Id)));
        Assert.Equal("eCommerce:Return:0012", conThieu.Code);
        Assert.StartsWith("4|2|1|50000|", await PhieuAsync(phieu.Id), StringComparison.Ordinal);

        var vuot = await Assert.ThrowsAsync<BusinessException>(
            () => GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, Hoan(2, 150_001m))));
        Assert.Equal("eCommerce:Return:0007", vuot.Code);

        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, Hoan(2, 150_000m)));
        var dong = await GoiAsync(s => s.DongAsync(phieu.Id));

        Assert.Equal("Closed", dong.Status);
        Assert.StartsWith("5|2|3|200000|", await PhieuAsync(phieu.Id), StringComparison.Ordinal);
        Assert.Equal(4L, await DemLichSuAsync(phieu.Id, "Refund"));
        Assert.Equal((int)ReturnStatus.Returned, await TrucKetThucAsync(donId));
    }

    // ── Từ chối / huỷ + SAL-003 CR-3 ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CR3_huy_phieu__don_ve_Open__nha_giu_cho__tien_NotRequired(bool daDuyet)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 2);
        if (daDuyet)
        {
            await GoiAsync(s => s.DuyetAsync(phieu.Id));
        }

        await GoiAsync(s => s.HuyAsync(phieu.Id, new LyDoTraHangInput { LyDo = "Khách đổi ý" }));

        Assert.StartsWith("3|0|0|0|", await PhieuAsync(phieu.Id), StringComparison.Ordinal);
        Assert.Equal((int)ReturnStatus.Open, await TrucKetThucAsync(donId));
        Assert.Equal(0, await DaGiuAsync(dongId));
        Assert.Equal(1L, await DemLichSuAsync(phieu.Id, "Refund"));      // Pending → NotRequired: đúng một dòng
    }

    /// <summary>Đích của CR-3: huỷ xong tạo lại được — đo trên unique `ReturnNumber` thật.</summary>
    [Fact]
    public async Task CR3_huy_roi_tao_lai_phieu_trong_cung_ngay__duoc()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var dau = await TaoQuaDichVuAsync(donId, dongId, khoId, 2);
        await GoiAsync(s => s.HuyAsync(dau.Id, new LyDoTraHangInput { LyDo = "Khách đổi ý" }));

        var sau = await TaoQuaDichVuAsync(donId, dongId, khoId, 1);

        Assert.NotEqual(dau.ReturnNumber, sau.ReturnNumber);
        Assert.Equal((int)ReturnStatus.ReturnRequested, await TrucKetThucAsync(donId));
    }

    /// <summary>
    /// Phiếu xoá mềm vẫn chiếm số trên unique `ReturnNumber` ⇒ bộ cấp số phải đếm cả nó (nếu không: cấp lại `-1`, 23505).
    /// </summary>
    [Fact]
    public async Task Phieu_xoa_mem_van_giu_so__tao_tiep_ra_hau_to_ke_tiep()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var luc = new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);
        var dau = await TaoQuaDichVuAsync(donId, dongId, khoId, 2, luc);
        await GoiAsync(s => s.HuyAsync(dau.Id, new LyDoTraHangInput { LyDo = "Khách đổi ý" }));
        await DocAsync("""update "OrdReturns" set "IsDeleted" = true where "Id" = $1""", dau.Id);
        Assert.Equal(1L, await DocAsync("""select count(*) from "OrdReturns" where "Id" = $1 and "IsDeleted" """, dau.Id));

        var sau = await TaoQuaDichVuAsync(donId, dongId, khoId, 1, luc);

        Assert.Equal("RT-20261224-1", dau.ReturnNumber);
        Assert.Equal("RT-20261224-2", sau.ReturnNumber);
    }

    [Fact]
    public async Task Tu_choi__hai_dong_lich_su_cung_Version__qua_unique_that()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 2);

        await GoiAsync(s => s.TuChoiAsync(phieu.Id, new LyDoTraHangInput { LyDo = "Không đủ điều kiện" }));

        Assert.Equal("2|0|0|0|1", await PhieuAsync(phieu.Id));
        Assert.Equal(2L, await DocAsync(
            """select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "VersionAfter" = 1""", phieu.Id));
        Assert.Equal((int)ReturnStatus.ReturnRejected, await TrucKetThucAsync(donId));
    }

    /// <summary>`D-135` — phiếu `Requested` mà đơn đã `ReturnApproved`: NÉM `Order:0001` và **không ghi gì** (UoW thật).</summary>
    [Fact]
    public async Task CR3_huy_lech_voi_don__NEM_Order_0001__rollback_het()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 2);
        await DocAsync("""update "OrdOrders" set "ReturnStatus" = $2 where "Id" = $1""", donId, (int)ReturnStatus.ReturnApproved);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => GoiAsync(s => s.HuyAsync(phieu.Id, new LyDoTraHangInput { LyDo = "Khách đổi ý" })));

        Assert.Equal(OrderErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
        Assert.Equal("0|0|1|0|0", await PhieuAsync(phieu.Id));
        Assert.Equal(2, await DaGiuAsync(dongId));
        Assert.Equal((int)ReturnStatus.ReturnApproved, await TrucKetThucAsync(donId));
        Assert.Equal(1L, await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id));
    }

    // ── Lát `W30-2b`: tạo phiếu đúng ─────────────────────────────────────────────────────────────

    internal async Task<long> DemPhieuAsync(Guid donId)
        => (long)(await DocAsync("""select count(*) from "OrdReturns" where "OrderId" = $1""", donId))!;

    /// <summary>TC-09 — hai request cùng khoá, cùng nội dung, chạy song song: một phiếu, đúng một bên báo `AlreadyExists`.</summary>
    [Fact]
    public async Task TC09_hai_request_cung_khoa_song_song__mot_phieu__mot_ben_AlreadyExists()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var yeuCau = YeuCau(donId, dongId, khoId, 2);

        var kq = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(() => GoiAsync(s => s.TaoPhieuAsync(yeuCau)))));

        Assert.Equal(kq[0].Id, kq[1].Id);
        Assert.Equal([false, true], kq.Select(x => x.AlreadyExists).OrderBy(x => x));
        Assert.Equal(1L, await DemPhieuAsync(donId));
        Assert.Equal(2, await DaGiuAsync(dongId));
        Assert.Equal("0|0", await DocAsync("""
            select concat_ws('|', "OrderDiscountAllocatedSnapshot"::bigint, "OrderTaxAllocatedSnapshot"::bigint)
            from "OrdReturnLines" where "ReturnId" = $1
            """, kq[0].Id));
    }

    /// <summary>Hai khoá khác nhau cho cùng đơn, song song: khoá theo đơn giữ tới sau commit nên bên sau thấy phiếu của bên trước.</summary>
    [Fact]
    public async Task Hai_yeu_cau_khac_khoa_cung_don_song_song__mot_ben_NEM_Order_0001()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();

        var ma = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            try
            {
                await GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khoId, 2)));
                return "ok";
            }
            catch (BusinessException ex)
            {
                return ex.Code;
            }
        })));

        Assert.Equal([OrderErrorCodes.ChuyenTrangThaiKhongHopLe, "ok"], ma.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(1L, await DemPhieuAsync(donId));
        Assert.Equal(2, await DaGiuAsync(dongId));
    }

    [Theory]
    [InlineData("chua-giao", "eCommerce:Return:0005")]
    [InlineData("qua-cua-so", "eCommerce:Return:0005")]
    [InlineData("khac-noi-dung", "eCommerce:Messaging:0001")]
    public async Task TC44_guard_tao_phieu__khong_phieu_moi__khong_giu_cho(string ca, string ma)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var yeuCau = YeuCau(donId, dongId, khoId, 1);
        var (soPhieu, daGiu) = (0L, 0);

        switch (ca)
        {
            case "chua-giao":
                await DocAsync("""update "OrdOrders" set "FulfillmentStatus" = $2 where "Id" = $1""", donId, (int)FulfillmentStatus.OutForDelivery);
                break;
            case "qua-cua-so":
                await DocAsync("""update "OrdStatusHistory" set "OccurredAtUtc" = now() - interval '7 days 1 minute' where "OrderId" = $1""", donId);
                break;
            default:
                await GoiAsync(s => s.TaoPhieuAsync(yeuCau));
                yeuCau.Lines[0].Quantity = 2;
                (soPhieu, daGiu) = (1L, 1);
                break;
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.TaoPhieuAsync(yeuCau)));

        Assert.Equal(ma, loi.Code);
        Assert.Equal(soPhieu, await DemPhieuAsync(donId));
        Assert.Equal(daGiu, await DaGiuAsync(dongId));
    }

    /// <summary>
    /// N7 — transaction khác đang giữ đúng số phiếu sắp cấp (chưa commit). Lần đầu ra `23505`, lần hai cấp số kế tiếp.
    /// Dựng tất định: đợi tới khi INSERT của app **đang chờ khoá** rồi mới commit bên kia.
    /// </summary>
    [Fact]
    public async Task N7_trung_so_phieu_voi_giao_dich_khac__thu_lai__ra_so_ke_tiep()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var luc = DateTime.UtcNow;
        var so = $"RT-{luc:yyyyMMdd}-";

        await using var ket = await ha.Nguon.OpenConnectionAsync();
        await using var tx = await ket.BeginTransactionAsync();
        await using (var cmd = ket.CreateCommand())
        {
            cmd.CommandText = """
                insert into "OrdReturns" ("Id","OrderId","ReturnNumber","ChannelCode","Status","GoodsStatus","ReasonCode","WarehouseId",
                    "RefundMethod","RefundedAmount","RefundCurrency","RefundStatus","TaxRefundedAmount","RequestedByActorType",
                    "IdempotencyKey","PayloadHash","Version","CorrelationId","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
                values (gen_random_uuid(), gen_random_uuid(), $1, 'web', 0, 0, 'X', $2, 2, 0, 'VND', 1, 0, 'Staff',
                    'DUA-SO', 'x', 0, '', '{}', 'x', now(), false)
                """;
            cmd.Parameters.AddWithValue(so + "1");
            cmd.Parameters.AddWithValue(khoId);
            cmd.Transaction = tx;
            await cmd.ExecuteNonQueryAsync();
        }

        var tao = Task.Run(() => TaoQuaDichVuAsync(donId, dongId, khoId, 1, luc));
        var dangCho = false;
        for (var i = 0; i < 200 && !dangCho && !tao.IsCompleted; i++)
        {
            await Task.Delay(50);
            dangCho = (long)(await DocAsync("""
                select count(*) from pg_stat_activity
                where datname = current_database() and wait_event_type = 'Lock' and query ilike '%OrdReturns%'
                """))! > 0;
        }

        Assert.True(dangCho, "INSERT của app không chờ khoá ⇒ ca này không dựng được cuộc đua.");
        await tx.CommitAsync();
        var phieu = await tao;

        Assert.Equal(so + "2", phieu.ReturnNumber);
        Assert.Equal(1L, await DemPhieuAsync(donId));
        Assert.Equal(1, await DaGiuAsync(dongId));       // lần hỏng đã rollback, không giữ chỗ hai lần
    }

    /// <summary>
    /// TC-08 (i) — bên thắng đã duyệt nhưng **chưa commit**: bên thua phải chờ khoá theo phiếu (không chờ ở DB), đọc sau
    /// commit và nhận `Sales:0010`. Bỏ khoá thì nó đọc bản cũ rồi vướng khoá dòng của PostgreSQL và ra `Return:0002`.
    /// </summary>
    [Fact]
    public async Task TC08_i_hai_luong_cung_duyet__ben_thua_cho_khoa__NEM_Sales_0010__mot_lan_duyet()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 2);
        var benThangDaDuyet = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Khởi chạy **ngoài** UoW bên thắng: UoW là `AsyncLocal`, mở bên trong thì bên thua dùng chung nó.
        var benThua = Task.Run(async () =>
        {
            await benThangDaDuyet.Task;
            return await GoiAsync(s => s.DuyetAsync(phieu.Id));
        });

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<OrderReturnService>().DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid(), KiemKho(sp));
            benThangDaDuyet.SetResult();

            await Task.Delay(TimeSpan.FromSeconds(3));
            Assert.False(benThua.IsCompleted, "Bên thua xong khi bên thắng chưa commit ⇒ không có khoá nào giữ nó lại.");
            Assert.Equal(0L, await DocAsync("""
                select count(*) from pg_stat_activity
                where datname = current_database() and wait_event_type = 'Lock' and query ilike '%Ord%'
                """));
            return true;
        });

        var loi = await Assert.ThrowsAsync<BusinessException>(() => benThua);

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal("1|0|1|0|1", await PhieuAsync(phieu.Id));
        Assert.Equal(1L, await DocAsync(
            """select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "ReasonCode" = 'DUYET_TRA'""", phieu.Id));
        Assert.Equal(1L, await DocAsync(
            """select count(*) from "OrdStatusHistory" where "OrderId" = $1 and "Axis" = 'Closure' and "ToStatus" = $2""",
            donId, (int)ReturnStatus.ReturnApproved));
        Assert.Equal(2, await DaGiuAsync(dongId));
    }

    /// <summary>
    /// TC-08 (ii) — hàng rào DB khi khoá không che được: phiếu đã nạp vào UoW này **trước** lúc người khác duyệt và commit.
    /// Hai đường DB báo xung đột: cùng trục thì INSERT lịch sử vướng unique `VersionAfter` trước (`23505`), khác trục thì
    /// UPDATE phiếu lệch `ConcurrencyStamp`. Cả hai phải ra cùng một mã.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC08_thao_tac_tren_ban_cu__NEM_Return_0002__khong_ghi_de(bool khacTruc)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<OrderReturn, Guid>>().GetAsync(phieu.Id);
            await sp.GetRequiredService<IRepository<Order, Guid>>().GetAsync(donId);       // không nạp thì máy trạng thái đơn chặn trước
            // UoW **riêng**: gọi app service ở đây sẽ dùng chung UoW ngoài và tự chặn mình bằng khoá phiếu.
            await TrongUowAsync(sp2 => sp2.GetRequiredService<OrderReturnService>()
                .DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid(), KiemKho(sp2)));
            var sut = sp.GetRequiredService<OrderReturnService>();
            await (khacTruc
                ? sut.ChotTienHoanAsync(phieu.Id, "Khách bỏ", StatusActorType.Staff, Guid.NewGuid())
                : sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid(), KiemKho(sp)));
            return true;
        }));

        Assert.Equal("eCommerce:Return:0002", loi.Code);
        Assert.Equal("1|0|1|0|1", await PhieuAsync(phieu.Id));
        Assert.Equal(1L, await DocAsync(
            """select count(*) from "OrdReturnHistory" where "ReturnId" = $1 and "ReasonCode" = 'DUYET_TRA'""", phieu.Id));
    }

    /// <summary>TC-40 (viii) trên DB thật: trả hết đơn có giảm và thuế cấp đơn ⇒ đề nghị hoàn = tiền hàng − giảm + thuế.</summary>
    [Fact]
    public async Task TC40_viii_giam_va_thue_cap_don__luu_dung_phan_bo_va_TaxRefundedAmount()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        await DocAsync("""update "OrdOrders" set "DiscountTotal" = 10000, "TaxTotal" = 29000 where "Id" = $1""", donId);

        var phieu = await GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khoId, 3)));

        Assert.False(phieu.AlreadyExists);
        Assert.Equal(319_000m, Assert.Single(phieu.Lines).RefundAmount);
        Assert.Equal("29000|10000|29000", await DocAsync("""
            select concat_ws('|', r."TaxRefundedAmount"::bigint, l."OrderDiscountAllocatedSnapshot"::bigint, l."OrderTaxAllocatedSnapshot"::bigint)
            from "OrdReturns" r join "OrdReturnLines" l on l."ReturnId" = r."Id" where r."Id" = $1
            """, phieu.Id));
    }

    // ── Lát `W30-2c`: nhận hàng nhiều đợt ────────────────────────────────────────────────────────

    /// <summary>Phiếu đã duyệt, mỗi phần tử của <paramref name="soLuong"/> là một dòng trả **cùng SKU** (hai dòng đơn khác nhau).</summary>
    internal async Task<(Guid DonId, Guid PhieuId, string So, List<Guid> Dong, Guid KhoId, string Sku)> GieoPhieuDaDuyetAsync(params int[] soLuong)
    {
        var (donId, dongId, khoId, sku) = await GieoDonDaGiaoAsync();
        var dongDon = new List<Guid> { dongId };
        for (var i = 1; i < soLuong.Length; i++)
        {
            var them = Guid.NewGuid();
            await DocAsync("""
                insert into "OrdOrderLines" ("Id","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount","CreationTime","IsDeleted","ReturnedQuantity")
                values ($1, $2, $3, 3, 100000, 0, 0, now(), false, 0)
                """, them, donId, sku);
            dongDon.Add(them);
        }

        var yeuCau = YeuCau(donId, dongId, khoId, soLuong[0]);
        yeuCau.Lines = dongDon.Select((x, i) => new CreateOrderReturnLineInput { OrderLineId = x, Quantity = soLuong[i] }).ToList();
        var phieu = await GoiAsync(s => s.TaoPhieuAsync(yeuCau));
        await GoiAsync(s => s.DuyetAsync(phieu.Id));

        return (donId, phieu.Id, phieu.ReturnNumber,
            dongDon.Select(x => phieu.Lines.Single(l => l.OrderLineId == x).Id).ToList(), khoId, sku);
    }

    private Task<OrderReturnDto> NhanAsync(Guid phieuId, int dot, params (Guid Dong, int SoLuong, string XuLy)[] dong)
        => GoiAsync(s => s.NhanHangAsync(phieuId, DotNhan(dot, dong)));

    internal static ReceiveOrderReturnInput DotNhan(int dot, params (Guid Dong, int SoLuong, string XuLy)[] dong) => new()
    {
        ReceiptRevision = dot,
        Lines = dong.Select(x => new ReceiveOrderReturnLineInput
        {
            ReturnLineId = x.Dong, ReceivedQuantity = x.SoLuong, Disposition = x.XuLy
        }).ToList()
    };

    /// <summary>`OnHand|Damaged|Available` cộng mọi dòng tồn của SKU, kèm số dòng tồn (phải là 1); rỗng = chưa có dòng nào.</summary>
    private async Task<string> TonAsync(string sku)
        => (string)(await DocAsync("""
            select coalesce(concat_ws('|', sum("OnHand")::int, sum("Damaged")::int,
                sum("OnHand" - "Reserved" - "Transferring" - "Holding" - "Damaged")::int, nullif(count(*), 0)), '')
            from "InvItems" where "Sku" = $1
            """, sku))!;

    /// <summary>Mỗi bút toán một mục `{hậu tố chứng từ}:{MovementType}:{số lượng}`, sắp theo tên.</summary>
    private async Task<string> SoCaiAsync(string soPhieu, string sku)
        => (string)(await DocAsync("""
            select coalesce(string_agg(x, ' ' order by x), '') from (
                select replace(d."Number", 'TH-' || $1, '') || ':' || l."MovementType" || ':' || l."QuantityDelta"::int as x
                from "InvStockLedger" l
                join "InvStockDocumentLines" n on n."Id" = l."ReferenceLineId"
                join "InvStockDocuments" d on d."Id" = n."StockDocumentId"
                where l."Sku" = $2) t
            """, soPhieu, sku))!;

    /// <summary>TC-05, BR-SAL-006-004 (ADR-11): hàng rào DB, ghi thẳng SQL vượt số đã bán thì CHECK chặn.</summary>
    [Fact]
    public async Task TC05_ReturnedQuantity_vuot_so_da_ban__DB_chan_bang_CHECK()
    {
        var (_, dongId, _, _) = await GieoDonDaGiaoAsync();

        foreach (var bieuThuc in new[] { "\"Quantity\" + 1", "-1" })
        {
            var loi = await Assert.ThrowsAsync<Npgsql.PostgresException>(
                () => DocAsync($"""update "OrdOrderLines" set "ReturnedQuantity" = {bieuThuc} where "Id" = $1""", dongId));
            Assert.Equal(
                (Npgsql.PostgresErrorCodes.CheckViolation, "CK_OrdOrderLines_ReturnedQuantity_HopLe"),
                (loi.SqlState, loi.ConstraintName));
        }

        await DocAsync("""update "OrdOrderLines" set "ReturnedQuantity" = "Quantity" where "Id" = $1""", dongId);
    }

    private async Task<long> DemChungTuAsync(string soPhieu)
        => (long)(await DocAsync("""select count(*) from "InvStockDocuments" where "Number" like 'TH-' || $1 || '%'""", soPhieu))!;

    /// <summary>`Σ ReceivedQuantity|LastReceiptRevision` (`-` = null).</summary>
    private async Task<string> DaNhanAsync(Guid phieuId)
        => (string)(await DocAsync("""
            select concat_ws('|', (select sum("ReceivedQuantity") from "OrdReturnLines" where "ReturnId" = r."Id"), coalesce(r."LastReceiptRevision"::text, '-'))
            from "OrdReturns" r where r."Id" = $1
            """, phieuId))!;

    /// <summary>
    /// TC-41 + `sal-003` TC-37: nhận 1 rồi luỹ kế 2 ⇒ kho +1 rồi +1, hai chứng từ; nhận đủ ⇒ đơn `Returned` dù chưa hoàn đồng nào.
    /// </summary>
    [Fact]
    public async Task TC41_hai_dot__kho_tang_dung_phan_them__TC37_don_Returned_khong_cho_tien()
    {
        var p = await GieoPhieuDaDuyetAsync(2);
        var tienTruoc = await DocAsync("""select "PaymentStatus" from "OrdOrders" where "Id" = $1""", p.DonId);

        var dot1 = await NhanAsync(p.PhieuId, 1, (p.Dong[0], 1, "Restock"));
        Assert.Equal(1, dot1.LastReceiptRevision);
        Assert.Equal("1|0|1|1", await TonAsync(p.Sku));
        Assert.Equal((int)ReturnStatus.PartiallyReturned, await TrucKetThucAsync(p.DonId));

        var dot2 = await NhanAsync(p.PhieuId, 2, (p.Dong[0], 2, "Restock"));
        Assert.Equal(("Received", 2), (dot2.Status, dot2.LastReceiptRevision));
        Assert.Equal("2|0|2|1", await TonAsync(p.Sku));
        Assert.Equal("-1:4:1 -2:4:1", await SoCaiAsync(p.So, p.Sku));

        Assert.Equal((int)ReturnStatus.Returned, await TrucKetThucAsync(p.DonId));
        Assert.Equal(tienTruoc, await DocAsync("""select "PaymentStatus" from "OrdOrders" where "Id" = $1""", p.DonId));
        Assert.StartsWith("4|2|1|0|", await PhieuAsync(p.PhieuId), StringComparison.Ordinal);
        Assert.Equal(1L, await DocAsync("""
            select count(*) from "OrdReturnLines" l join "InvStockDocuments" d on d."Id" = l."LedgerEntryId"
            where l."Id" = $1 and d."Number" = 'TH-' || $2 || '-2'
            """, p.Dong[0], p.So));
    }

    /// <summary>TC-20 / NFR-005 — gọi lại cùng đợt 100 lần, kể cả sau khi phiếu đã `Received`: một bút toán mỗi (dòng, loại), 0 thay đổi.</summary>
    [Fact]
    public async Task TC20_goi_lai_cung_dot_100_lan__mot_but_toan__phieu_khong_doi()
    {
        var p = await GieoPhieuDaDuyetAsync(2, 1);
        (Guid, int, string)[] dot = [(p.Dong[0], 2, "Restock"), (p.Dong[1], 1, "Damaged")];

        await NhanAsync(p.PhieuId, 1, dot);
        var phieuSauDot = await PhieuAsync(p.PhieuId);

        for (var i = 1; i < 100; i++)
        {
            Assert.Equal(1, (await NhanAsync(p.PhieuId, 1, dot)).LastReceiptRevision);
        }

        Assert.Equal("-1-L:13:1 -1-L:4:1 -1:4:2", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal("3|1|2|1", await TonAsync(p.Sku));
        Assert.Equal(phieuSauDot, await PhieuAsync(p.PhieuId));
    }

    /// <summary>TC-20 — cùng đợt gửi **song song**: khoá theo phiếu giữ tới sau commit nên bên sau thấy đợt đã áp.</summary>
    [Fact]
    public async Task TC20_cung_dot_song_song__mot_ben_ghi__ben_kia_phat_lai()
    {
        var p = await GieoPhieuDaDuyetAsync(2);

        var kq = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => Task.Run(() => NhanAsync(p.PhieuId, 1, (p.Dong[0], 1, "Restock")))));

        Assert.All(kq, x => Assert.Equal(1, x.LastReceiptRevision));
        Assert.Equal("-1:4:1", await SoCaiAsync(p.So, p.Sku));
    }

    /// <summary>TC-34 (i)(ii)(iii) trên SKU **chưa có dòng tồn**: cặp bút toán không được tạo hai dòng tồn.</summary>
    [Theory]
    [InlineData("Damaged", "2|2|0|1", "-1-L:13:2 -1-L:4:2")]
    [InlineData("ReturnToSupplier", "2|2|0|1", "-1-L:13:2 -1-L:4:2")]
    [InlineData("Restock", "2|0|2|1", "-1:4:2")]
    public async Task TC34_hang_loi_vao_kho_nhung_khong_ban_duoc(string xuLy, string ton, string soCai)
    {
        var p = await GieoPhieuDaDuyetAsync(2);

        await NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, xuLy));

        Assert.Equal(ton, await TonAsync(p.Sku));
        Assert.Equal(soCai, await SoCaiAsync(p.So, p.Sku));
        Assert.Equal(1L, await DemChungTuAsync(p.So));          // TC-45 (v): không chứng từ rỗng
    }

    /// <summary>TC-34 (iv) — DB từ chối đúng bút toán `DamagedIn`: `CustomerReturn` cùng dòng cũng không còn.</summary>
    [Fact]
    public async Task TC34_iv_DamagedIn_hong__rollback_ca_dot()
    {
        var p = await GieoPhieuDaDuyetAsync(2);
        await DocAsync($"""
            create function chan_damaged_in() returns trigger language plpgsql as $$ begin
                if new."MovementType" = 13 and new."Sku" = '{p.Sku}' then raise exception 'chan DamagedIn'; end if;
                return new; end $$
            """);
        await DocAsync("""create trigger chan_damaged_in before insert on "InvStockLedger" for each row execute function chan_damaged_in()""");

        try
        {
            var loi = await Assert.ThrowsAnyAsync<Exception>(() => NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, "Damaged")));

            // Phải đỏ đúng vì trigger: lỗi khác xảy ra trước ghi sổ cũng cho "0 ghi".
            Assert.Contains("chan DamagedIn", loi.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            await DocAsync("drop function chan_damaged_in() cascade");
        }

        Assert.Equal("", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal("", await TonAsync(p.Sku));
        Assert.Equal(0L, await DemChungTuAsync(p.So));
        Assert.Equal("0|-", await DaNhanAsync(p.PhieuId));
        Assert.Equal((int)ReturnStatus.ReturnApproved, await TrucKetThucAsync(p.DonId));
    }

    /// <summary>TC-45 (i) — hai dòng cùng SKU khác nhánh trong một đợt: hai chứng từ, không nhánh nào bị cổng nuốt.</summary>
    [Fact]
    public async Task TC45_i_dot_tron_cung_SKU__hai_chung_tu__hai_dong_phieu_gan_dung_nhanh()
    {
        var p = await GieoPhieuDaDuyetAsync(2, 1);

        await NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, "Restock"), (p.Dong[1], 1, "Damaged"));

        Assert.Equal("-1-L:13:1 -1-L:4:1 -1:4:2", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal("3|1|2|1", await TonAsync(p.Sku));
        Assert.Equal("-1 -1-L", await DocAsync("""
            select string_agg(replace(d."Number", 'TH-' || $2, ''), ' ' order by length(d."Number"))
            from "OrdReturnLines" l join "InvStockDocuments" d on d."Id" = l."LedgerEntryId" where l."ReturnId" = $1
            """, p.PhieuId, p.So));
    }

    /// <summary>TC-45 (ii) — hai dòng `Restock` cùng SKU: gộp thành một dòng chứng từ (unique `(StockDocumentId, Sku)` thật).</summary>
    [Fact]
    public async Task TC45_ii_hai_dong_cung_SKU_cung_nhanh__gop_mot_dong_chung_tu()
    {
        var p = await GieoPhieuDaDuyetAsync(2, 1);

        await NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, "Restock"), (p.Dong[1], 1, "Restock"));

        Assert.Equal("-1:4:3", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal(1L, await DocAsync("""select count(distinct "LedgerEntryId") from "OrdReturnLines" where "ReturnId" = $1""", p.PhieuId));
    }

    /// <summary>
    /// TC-45 (iii) — lời gọi nhánh `-L` NÉM sau khi nhánh `Restock` đã ghi: cả đợt rollback. Dựng bằng dữ liệu thật: số `…-1-L` đã
    /// thuộc một chứng từ **không** phải hàng lỗi, cổng phải từ chối thay vì coi là gọi lại.
    /// </summary>
    [Fact]
    public async Task TC45_iii_nhanh_hang_loi_NEM__chung_tu_Restock_cung_rollback()
    {
        var p = await GieoPhieuDaDuyetAsync(2, 1);
        await TrongUowAsync(sp => sp.GetRequiredService<ICustomerReturnGateway>()
            .NhapHangKhachTraAsync(p.KhoId, $"TH-{p.So}-1-L", [("SKU-KHAC", 1)], DateTime.UtcNow));

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, "Restock"), (p.Dong[1], 1, "Damaged")));

        Assert.Equal(InventoryErrorCodes.KieuPhieuKhongKhopLoai, loi.Code);
        Assert.Equal(1L, await DemChungTuAsync(p.So));          // chỉ còn chứng từ gieo sẵn
        Assert.Equal("", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal("0|-", await DaNhanAsync(p.PhieuId));
    }

    /// <summary>TC-41 (i)–(iv), (viii) qua app service: mọi nhánh sai ra `Sales:0010` và 0 ghi.</summary>
    [Fact]
    public async Task TC41_dot_sai__NEM_Sales_0010__khong_ghi_gi()
    {
        var p = await GieoPhieuDaDuyetAsync(3);
        await NhanAsync(p.PhieuId, 1, (p.Dong[0], 2, "Restock"));
        var phieu = await PhieuAsync(p.PhieuId);

        foreach (var (dot, soLuong, xuLy) in new[]
                 {
                     (0, 3, "Restock"), (1, 3, "Restock"), (1, 2, "Damaged"), (3, 3, "Restock"),
                     (2, 3, "Damaged"), (2, 2, "Restock"), (2, 1, "Restock"), (2, 3, "7")
                 })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => NhanAsync(p.PhieuId, dot, (p.Dong[0], soLuong, xuLy)));
            Assert.Equal("eCommerce:Sales:0010", loi.Code);
        }

        Assert.Equal(phieu, await PhieuAsync(p.PhieuId));
        Assert.Equal("2|1", await DaNhanAsync(p.PhieuId));
        Assert.Equal("-1:4:2", await SoCaiAsync(p.So, p.Sku));
    }

    /// <summary>Phiếu đã nhận một đợt trước `D-137` (`LastReceiptRevision` null, chứng từ `TH-{số}`): đợt kế tiếp là 1 và chỉ nhập phần thiếu.</summary>
    [Fact]
    public async Task Phieu_da_nhan_mot_dot_kieu_cu__dot_ke_tiep_la_1__chi_nhap_phan_them()
    {
        var p = await GieoPhieuDaDuyetAsync(3);
        await DocAsync("""update "OrdReturnLines" set "ReceivedQuantity" = 1, "Disposition" = 1 where "Id" = $1""", p.Dong[0]);
        await TrongUowAsync(sp => sp.GetRequiredService<ICustomerReturnGateway>()
            .NhapHangKhachTraAsync(p.KhoId, $"TH-{p.So}", [(p.Sku, 1)], DateTime.UtcNow));

        await NhanAsync(p.PhieuId, 1, (p.Dong[0], 3, "Restock"));

        Assert.Equal("-1:4:2 :4:1", await SoCaiAsync(p.So, p.Sku));
        Assert.Equal("3|0|3|1", await TonAsync(p.Sku));
    }

    /// <summary>
    /// Ranh giới `Orders.Return.Receive` (quyền thật, không stub): chỉ có `Orders.Manage` ⇒ bị từ chối; có quyền nhận ⇒ qua lớp quyền
    /// và ghi được kho dù **không** có quyền `Inventory` nào.
    /// </summary>
    [Theory]
    [InlineData("eCommerce.Orders.Manage", false)]
    [InlineData("eCommerce.Orders.Return.Approve", false)]
    [InlineData("eCommerce.Orders.Return.Receive", true)]
    public async Task Quyen_nhan_hang__chi_Return_Receive(string quyen, bool duoc)
    {
        var p = await GieoPhieuDaDuyetAsync(2);
        var nguoiId = Guid.NewGuid();
        foreach (var q in new[] { "eCommerce.Orders", quyen })
        {
            await DocAsync("""
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)
                """, q, nguoiId.ToString());
        }

        using var scope = ha.Di.CreateScope();
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, nguoiId.ToString())], "qa-w302c"));
        using var _ = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi);
        Task<OrderReturnDto> Nhan() => scope.ServiceProvider.GetRequiredService<IOrderReturnAppService>()
            .NhanHangAsync(p.PhieuId, DotNhan(1, (p.Dong[0], 1, "Restock")));

        if (duoc)
        {
            Assert.Equal(1, (await Nhan()).LastReceiptRevision);
        }
        else
        {
            await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(Nhan);
        }

        Assert.Equal(duoc ? "-1:4:1" : "", await SoCaiAsync(p.So, p.Sku));
    }

    // ── Lát `W30-2e`: hoàn tay có chứng từ ───────────────────────────────────────────────────────

    internal static GhiNhanHoanTienInput Hoan(int lan, decimal soTien, string? chungTu = "UNC-1")
        => new() { AttemptNo = lan, SoTien = soTien, EvidenceReference = chungTu };

    /// <summary>Phiếu trả 2 cái (200.000) đã nhận đủ; <paramref name="daThu"/> khác `null` ⇒ đơn có giao dịch VNPay đã thu chừng đó.</summary>
    internal async Task<(Guid DonId, Guid PhieuId, Guid? GiaoDichId)> GieoPhieuDaNhanDuAsync(decimal? daThu = null, int soLuong = 2)
    {
        var p = await GieoPhieuDaDuyetAsync(soLuong);
        await GoiAsync(s => s.NhanHangAsync(p.PhieuId, DotNhan(1, (p.Dong[0], soLuong, "Restock"))));

        if (daThu is not { } tien)
        {
            return (p.DonId, p.PhieuId, null);
        }

        var gdId = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var gd = new PaymentTransaction(gdId, "vnpay", "MR-" + gdId.ToString("N")[..12], tien) { OrderId = p.DonId };
            Assert.True(gd.MarkSucceeded("VNP-" + gdId.ToString("N")[..10], "K-" + gdId, "{}", DateTime.UtcNow));
            await sp.GetRequiredService<IRepository<PaymentTransaction, Guid>>().InsertAsync(gd, autoSave: true);
            return true;
        });
        return (p.DonId, p.PhieuId, gdId);
    }

    /// <summary>`số dòng OrdRefunds|RefundedAmount phiếu|số dòng PayRefunds|RefundedAmount giao dịch|số RefundIssuedEto|số PaymentRefundedEto`.</summary>
    private async Task<string> TienAsync(Guid phieuId, Guid? giaoDichId)
        => (string)(await DocAsync("""
            select concat_ws('|',
                (select count(*) from "OrdRefunds" where "ReturnId" = $1),
                (select "RefundedAmount"::bigint from "OrdReturns" where "Id" = $1),
                (select count(*) from "PayRefunds" where "PaymentTransactionId" = $2),
                coalesce((select "RefundedAmount"::bigint from "PayTransactions" where "Id" = $2), 0),
                (select count(*) from "AbpEventOutbox" where "EventName" like '%.RefundIssuedEto' and convert_from("EventData", 'UTF8') ilike '%' || $1::text || '%'),
                (select count(*) from "AbpEventOutbox" where "EventName" like '%.PaymentRefundedEto' and convert_from("EventData", 'UTF8') ilike '%' || $2::text || '%'))
            """, phieuId, giaoDichId ?? Guid.Empty))!;

    /// <summary>TC-01 (phần tiền), TC-52 (i)(ii): đơn đã thu tiền ⇒ sổ phiếu và sổ giao dịch cùng tăng; gửi lại không ghi thêm.</summary>
    [Fact]
    public async Task TC01_TC52_don_da_thu__hoan_tay_ghi_ca_hai_so__gui_lai_0_ghi__dong_duoc()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);

        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 200_000m, "UNC-77")));
        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 200_000m, "UNC-77")));

        Assert.Equal("1|200000|1|200000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal("1|1|1|UNC-77|vnpay", await DocAsync("""
            select concat_ws('|', f."AttemptNo", f."Status", f."Method", f."EvidenceReference", f."ProviderCode")
            from "OrdRefunds" f join "PayRefunds" r on r."Id" = f."PaymentRefundId" and r."PaymentTransactionId" = f."PaymentTransactionId"
            where f."ReturnId" = $1
            """, p.PhieuId));
        Assert.Equal("1", await DocAsync("""
            select concat_ws('|', r."Status") from "PayRefunds" r join "OrdReturns" p on p."Id" = $1
            where r."PaymentTransactionId" = $2 and r."Reason" = 'MANUAL:' || p."ReturnNumber" || ':UNC-77' and r."PerformedBy" = 'admin'
            """, p.PhieuId, p.GiaoDichId!));
        Assert.Equal("Closed", (await GoiAsync(s => s.DongAsync(p.PhieuId))).Status);
        Assert.Equal((int)ReturnStatus.Returned, await TrucKetThucAsync(p.DonId));
        // TC-01: đúng một bút toán kho `CustomerReturn` (+2), phiếu mới ghi hai cột phân bổ `= 0` chứ không `NULL` (TC-54 (vi)).
        Assert.Equal("1|4|2|0|0", await DocAsync("""
            select concat_ws('|',
                (select count(*) from "InvStockLedger" where "Sku" = l."Sku"),
                (select max("MovementType") from "InvStockLedger" where "Sku" = l."Sku"),
                (select sum("QuantityDelta")::int from "InvStockLedger" where "Sku" = l."Sku"),
                l."OrderDiscountAllocatedSnapshot"::bigint, l."OrderTaxAllocatedSnapshot"::bigint)
            from "OrdReturnLines" l where l."ReturnId" = $1
            """, p.PhieuId));
    }

    /// <summary>Hai người bấm cùng lần hoàn, song song: đúng một lần được ghi, khoá phiếu giữ tới sau commit.</summary>
    [Fact]
    public async Task TC52_hai_nguoi_cung_lan_song_song__mot_dong()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);

        await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(
            () => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 50_000m))))));

        Assert.Equal("1|50000|1|50000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>TC-13 trên DB thật: giao dịch thu ít hơn số đề nghị hoàn.</summary>
    [Fact]
    public async Task TC13_vuot_so_da_thu__NEM_Return_0007__0_ghi()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 150_000m);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 150_001m))));

        Assert.Equal("eCommerce:Return:0007", loi.Code);
        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>TC-56 (i): dòng `PayRefunds` chưa rõ không thuộc phiếu nào (0 = chờ xác nhận, 3 = không xác định).</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task TC56_i_giao_dich_con_lan_hoan_chua_ro__NEM_Payment_0011__0_ghi(int trangThai)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await DocAsync("""
            insert into "PayRefunds" ("Id","PaymentTransactionId","RefundRequestId","Amount","Reason","PerformedBy","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values (gen_random_uuid(), $1, 'RF001', 10000, 'goi thang', 'qa', $2, '{}', 'x', now(), false)
            """, p.GiaoDichId!, trangThai);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 1_000m))));

        Assert.Equal("eCommerce:Payment:0011", loi.Code);
        Assert.Equal("0|0|1|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>TC-50 (iv): đơn COD chưa thu ⇒ trục thanh toán của đơn không đổi.</summary>
    [Fact]
    public async Task TC50_iv_don_COD__hoan_toi_tran__truc_thanh_toan_khong_doi()
    {
        var p = await GieoPhieuDaNhanDuAsync();

        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 200_000m)));

        Assert.Equal("1|200000|0|0|1|0", await TienAsync(p.PhieuId, null));
        Assert.Equal((int)PaymentStatus.Unpaid, await DocAsync("""select "PaymentStatus" from "OrdOrders" where "Id" = $1""", p.DonId));
    }

    /// <summary>TC-25: rollback sau khi phát ⇒ 0 dòng outbox; commit ⇒ có, `EventId` trùng dòng lịch sử.</summary>
    [Fact]
    public async Task TC25_su_kien_cung_UoW__rollback_thi_0_dong_outbox()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        const string demOutbox = """
            select count(*) from "AbpEventOutbox" o join "OrdReturnHistory" h on convert_from(o."EventData", 'UTF8') ilike '%' || h."EventId"::text || '%'
            where h."ReturnId" = $1 and o."EventName" like 'eCommerce.Sales.Events.%'
            """;
        var truoc = await DocAsync(demOutbox, p.PhieuId);
        Assert.Equal(3L, truoc);        // Requested, Approved, Received

        using (var scope = ha.Di.CreateScope())
        using (scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true))
        {
            await scope.ServiceProvider.GetRequiredService<OrderReturnService>().GhiNhanHoanTienAsync(
                p.PhieuId, new YeuCauHoanTay(1, 1_000m, "UNC-1"), (_, _, _) => Task.FromResult<GiaoDichDaHoan?>(null),
                StatusActorType.Staff, Guid.NewGuid());
        }

        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));

        // Ngoài HTTP không có middleware đặt correlation id.
        using (ha.Di.GetRequiredService<ICorrelationIdProvider>().Change("corr-tc25"))
        {
            await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 200_000m)));
            await GoiAsync(s => s.DongAsync(p.PhieuId));
        }

        Assert.Equal(5L, await DocAsync(demOutbox, p.PhieuId));
        var json = (string)(await DocAsync("""
            select convert_from("EventData", 'UTF8') from "AbpEventOutbox"
            where "EventName" like '%.OrderReturnedEto' and convert_from("EventData", 'UTF8') ilike '%' || $1::text || '%'
            """, p.PhieuId))!;
        Assert.Contains("\"RefundedAmount\":200000", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"AggregateVersion\":0", json, StringComparison.Ordinal);
        Assert.Contains("\"CorrelationId\":\"corr-tc25\"", json, StringComparison.Ordinal);
        Assert.Equal("corr-tc25", await DocAsync("""select "CorrelationId" from "OrdRefunds" where "ReturnId" = $1""", p.PhieuId));
    }

    /// <summary>Quyền thật: `Return.Approve` không hoàn tay được nữa, `Return.RefundManual` thì được cả hai thao tác tiền.</summary>
    [Theory]
    [InlineData("eCommerce.Orders.Return.Approve", false)]
    [InlineData("eCommerce.Orders.Return.RefundManual", true)]
    public async Task Quyen_hoan_tay_va_chot_tien__chi_RefundManual(string quyen, bool duoc)
    {
        var p = await GieoPhieuDaNhanDuAsync();
        var nguoiId = Guid.NewGuid();
        foreach (var q in new[] { "eCommerce.Orders", quyen })
        {
            await DocAsync("""
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)
                """, q, nguoiId.ToString());
        }

        using var scope = ha.Di.CreateScope();
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, nguoiId.ToString())], "qa-w302e"));
        using var _ = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi);
        var sut = scope.ServiceProvider.GetRequiredService<IOrderReturnAppService>();
        Task<OrderReturnDto> HoanMotPhan() => sut.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 1_000m));
        Task<OrderReturnDto> Chot() => sut.ChotTienHoanAsync(p.PhieuId, new ChotTienHoanInput { LyDo = "Khách bỏ" });

        if (duoc)
        {
            Assert.Equal("Pending", (await HoanMotPhan()).RefundStatus);
            Assert.Equal("Succeeded", (await Chot()).RefundStatus);
        }
        else
        {
            await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(HoanMotPhan);
            await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(Chot);
            Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, null));
        }
    }

    /// <summary>TC-16: hoàn 60 % rồi 40 % tổng đơn ⇒ giao dịch và trục thanh toán của đơn đi `PartiallyRefunded` rồi `Refunded`.</summary>
    [Fact]
    public async Task TC16_hoan_60_roi_40__giao_dich_va_don_PartiallyRefunded_roi_Refunded()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m, soLuong: 3);
        await DocAsync("""update "OrdOrders" set "PaymentStatus" = $2 where "Id" = $1""", p.DonId, (int)PaymentStatus.Paid);

        // Outbox không chạy trong fixture ⇒ đưa đúng sự kiện đã ghi vào handler thật.
        async Task<int> DuaVaoDonAsync(string maHoan)
        {
            var json = (string)(await DocAsync("""
                select convert_from("EventData", 'UTF8') from "AbpEventOutbox"
                where "EventName" like '%.PaymentRefundedEto' and convert_from("EventData", 'UTF8') ilike '%' || $1::text || '%'
                  and convert_from("EventData", 'UTF8') like '%"' || $2 || '"%'
                """, p.GiaoDichId!, maHoan))!;
            var eto = System.Text.Json.JsonSerializer.Deserialize<PaymentRefundedEto>(
                json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            await TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<OrderPaymentStatusHandler>().HandleEventAsync(eto);
                return true;
            });
            return (int)(await DocAsync("""select "PaymentStatus" from "OrdOrders" where "Id" = $1""", p.DonId))!;
        }

        const string giaoDich = """select concat_ws('|', "Status", "RefundedAmount"::bigint) from "PayTransactions" where "Id" = $1""";

        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 180_000m, "UNC-60")));
        Assert.Equal($"{(int)PaymentTransactionStatus.PartiallyRefunded}|180000", await DocAsync(giaoDich, p.GiaoDichId!));
        Assert.Equal((int)PaymentStatus.PartiallyRefunded, await DuaVaoDonAsync("RF001"));

        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(2, 120_000m, "UNC-40")));
        Assert.Equal($"{(int)PaymentTransactionStatus.Refunded}|300000", await DocAsync(giaoDich, p.GiaoDichId!));
        Assert.Equal((int)PaymentStatus.Refunded, await DuaVaoDonAsync("RF002"));

        Assert.Equal("2|300000|2|300000|2|2", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>TC-33, TC-43 qua app service thật: thiếu chứng từ (kể cả toàn tab) và cộng dồn vượt trần ⇒ 0 ghi.</summary>
    [Fact]
    public async Task TC33_TC43_thieu_chung_tu_hoac_vuot_tran__NEM__0_ghi()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        async Task NemAsync(string ma, GhiNhanHoanTienInput input)
            => Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, input)))).Code);

        foreach (var chungTu in new[] { null, "\t", "   ", "\r\n" })
        {
            await NemAsync("eCommerce:Return:0013", Hoan(1, 1_000m, chungTu));
        }

        await NemAsync("eCommerce:Return:0007", Hoan(1, 200_001m));
        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));

        var lan1 = await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 150_000m)));
        Assert.Equal(("Pending", 1, 200_000m), (lan1.RefundStatus, lan1.LastRefundAttemptNo, lan1.RefundProposedAmount));
        await NemAsync("eCommerce:Return:0007", Hoan(2, 50_001m));
        Assert.Equal("1|150000|1|150000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>TC-52 (iii)(iv): cùng số khác nội dung, hoặc nhảy số ⇒ `Sales:0010`, sổ không đổi.</summary>
    [Fact]
    public async Task TC52_iii_iv_cung_lan_khac_noi_dung_hoac_nhay_so__NEM_Sales_0010()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 50_000m)));

        foreach (var input in new[] { Hoan(1, 60_000m), Hoan(1, 50_000m, "UNC-KHAC"), Hoan(3, 50_000m) })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, input)));
            Assert.Equal("eCommerce:Sales:0010", loi.Code);
        }

        Assert.Equal("1|50000|1|50000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>
    /// Hoàn tay trên bản phiếu cũ (khoá không che được): đã ghi `PayRefunds` trong UoW rồi mới đụng phiên bản phiếu ⇒
    /// `Return:0002` và rollback **cả** sổ giao dịch.
    /// </summary>
    [Fact]
    public async Task TC08_hoan_tay_tren_ban_cu__NEM_Return_0002__so_giao_dich_rollback()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        var gdId = p.GiaoDichId!.Value;

        Task<OrderReturn> HoanAsync(IServiceProvider sp, int lan)
            => sp.GetRequiredService<OrderReturnService>().GhiNhanHoanTienAsync(
                p.PhieuId, new YeuCauHoanTay(lan, 50_000m, "UNC-" + lan),
                async (_, soTien, chungTu) =>
                {
                    var kq = await sp.GetRequiredService<IPaymentRefundPort>().RecordManualAsync(new ManualRefundRequest
                    {
                        PaymentTransactionId = gdId, Amount = soTien, Currency = "VND", Reason = "MANUAL:" + chungTu, PerformedBy = "qa"
                    });
                    return new GiaoDichDaHoan(gdId, kq.PaymentRefundId, "vnpay");
                },
                StatusActorType.Staff, Guid.NewGuid());

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<OrderReturn, Guid>>().GetAsync(p.PhieuId);
            await TrongUowAsync(sp2 => HoanAsync(sp2, 1));
            await HoanAsync(sp, 2);
            return true;
        }));

        Assert.Equal("eCommerce:Return:0002", loi.Code);
        Assert.Equal("1|50000|1|50000|1|1", await TienAsync(p.PhieuId, p.GiaoDichId));
        // Tên index mà `LaXungDotPhienBan` dò phải có thật trong DB.
        Assert.Equal(3L, await DocAsync(
            "select count(*) from pg_indexes where indexname = any($1)", (object)SalesConsts.IndexLanHoanTien));
    }

    /// <summary>TC-50 (iii)(a): chốt khi chưa hoàn đồng nào ⇒ `NotRequired`, một dòng lịch sử có lý do, đóng được (CHECK DB).</summary>
    [Fact]
    public async Task TC50_iii_a_chot_tien__NotRequired__dong_duoc__khong_ghi_so_tien()
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);

        var thieuLyDo = await Assert.ThrowsAsync<BusinessException>(
            () => GoiAsync(s => s.ChotTienHoanAsync(p.PhieuId, new ChotTienHoanInput { LyDo = "  " })));
        Assert.Equal("eCommerce:Sales:0010", thieuLyDo.Code);

        var dto = await GoiAsync(s => s.ChotTienHoanAsync(p.PhieuId, new ChotTienHoanInput { LyDo = " Khách bỏ " }));

        Assert.Equal("NotRequired", dto.RefundStatus);
        Assert.Equal("1|0|Khách bỏ", await DocAsync("""
            select concat_ws('|', "FromStatus", "ToStatus", "ReasonText") from "OrdReturnHistory"
            where "ReturnId" = $1 and "ReasonCode" = 'CHOT_TIEN_HOAN'
            """, p.PhieuId));
        Assert.Equal("Closed", (await GoiAsync(s => s.DongAsync(p.PhieuId))).Status);
        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
    }

    /// <summary>
    /// TC-54 (i)(iii) phiếu cũ sai tiền (cột phân bổ `NULL`), TC-55 (iii) phiếu `NotReturned`, TC-50 (vii) hàng chưa về:
    /// hoàn tay NÉM `Sales:0010`, 0 ghi.
    /// </summary>
    [Theory]
    [InlineData("""update "OrdReturnLines" set "OrderDiscountAllocatedSnapshot" = null where "ReturnId" = $1""", true)]
    [InlineData("""update "OrdReturnLines" set "OrderTaxAllocatedSnapshot" = null where "ReturnId" = $1""", true)]
    [InlineData("""update "OrdReturns" set "GoodsStatus" = 4 where "Id" = $1""", false)]
    [InlineData("""update "OrdReturns" set "GoodsStatus" = 0 where "Id" = $1""", false)]
    [InlineData("""update "OrdReturns" set "GoodsStatus" = 1 where "Id" = $1""", false)]
    public async Task TC54_TC55_iii_TC50_vii__NEM_Sales_0010__0_ghi(string sua, bool camCaChot)
    {
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await DocAsync(sua, p.PhieuId);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 1_000m))));
        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        if (camCaChot)
        {
            var chot = await Assert.ThrowsAsync<BusinessException>(
                () => GoiAsync(s => s.ChotTienHoanAsync(p.PhieuId, new ChotTienHoanInput { LyDo = "Khách bỏ" })));
            Assert.Equal("eCommerce:Sales:0010", chot.Code);
        }

        Assert.Equal("0|0|0|0|0|0", await TienAsync(p.PhieuId, p.GiaoDichId));
        Assert.Equal(1, await DocAsync("""select "RefundStatus" from "OrdReturns" where "Id" = $1""", p.PhieuId));
    }

    /// <summary>TC-54 (v): phiếu cũ sai tiền chưa nhận hàng vẫn từ chối/huỷ được; từ chối phát `OrderReturnRejectedEto`.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC54_v_phieu_cu_chua_nhan__tu_choi_hoac_huy_duoc__NotRequired(bool tuChoi)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await TaoQuaDichVuAsync(donId, dongId, khoId, 1);
        await DocAsync("""
            update "OrdReturnLines" set "OrderDiscountAllocatedSnapshot" = null, "OrderTaxAllocatedSnapshot" = null where "ReturnId" = $1
            """, phieu.Id);
        var lyDo = new LyDoTraHangInput { LyDo = "Khách đổi ý" };

        var dto = await GoiAsync(s => tuChoi ? s.TuChoiAsync(phieu.Id, lyDo) : s.HuyAsync(phieu.Id, lyDo));

        Assert.Equal("NotRequired", dto.RefundStatus);
        Assert.Equal(tuChoi ? 1L : 0L, await DocAsync("""
            select count(*) from "AbpEventOutbox"
            where "EventName" like '%.OrderReturnRejectedEto' and convert_from("EventData", 'UTF8') ilike '%' || $1::text || '%'
            """, phieu.Id));
    }

    // ── TC-49 (i) + bảng mã `SAL-006-arch` §3.6 ──────────────────────────────────────────────────

    [Theory]
    [InlineData("eCommerce:Sales:0010", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Sales:0011", HttpStatusCode.BadRequest)]
    [InlineData("eCommerce:Return:0002", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0005", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0007", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0008", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0009", HttpStatusCode.BadGateway)]
    [InlineData("eCommerce:Return:0010", HttpStatusCode.BadRequest)]
    [InlineData("eCommerce:Return:0012", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0013", HttpStatusCode.BadRequest)]
    [InlineData("eCommerce:Return:0015", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Return:0016", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Payment:0011", HttpStatusCode.Conflict)]
    [InlineData("eCommerce:Payment:0012", HttpStatusCode.Conflict)]
    // `D-665`: `Payment:0010` cố ý không map.
    [InlineData("eCommerce:Payment:0010", HttpStatusCode.Forbidden)]
    // `D-667`: `Payment:0002` giữ nguyên, không map; phiếu trả đổi nó thành `Return:0007` trước khi ra client.
    [InlineData("eCommerce:Payment:0002", HttpStatusCode.Forbidden)]
    // `D-654` (4): `Order:*` cố ý chưa map ở WP-30.
    [InlineData("eCommerce:Order:0001", HttpStatusCode.Forbidden)]
    [InlineData("eCommerce:Order:0010", HttpStatusCode.Forbidden)]
    // `D-682`: kho nhận không dùng được giữ `403` như `Order:*`, không map.
    [InlineData("eCommerce:Inventory:0002", HttpStatusCode.Forbidden)]
    public void TC49_i_ban_do_ma_loi_cua_Host(string ma, HttpStatusCode http)
    {
        using var scope = ha.Di.CreateScope();
        var finder = scope.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var ctx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        Assert.Equal(http, finder.GetStatusCode(ctx, new BusinessException(ma)));
    }
}

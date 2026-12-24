using System.Net;
using System.Security.Claims;
using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2a` trên Host thật (PostgreSQL 17 + Redis, migration do `DbMigrator` áp): "không đứt giữa lát" qua
/// app service (UoW, quyền, unique/CHECK thật), huỷ phiếu + `SAL-003` CR-3, và `TC-49` (i) bản đồ mã HTTP.
/// </summary>
[Collection("loyalty-host")]
public class SalesOrderReturnHostTests(LoyaltyHostFixture ha)
{
    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(sp);
        await uow.CompleteAsync();
        return kq;
    }

    private async Task<object?> DocAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    /// <summary>Mỗi lời gọi một scope + UoW riêng (interceptor của ABP), dưới danh nghĩa `admin` đã seed — không stub quyền.</summary>
    private async Task<T> GoiAsync<T>(Func<IOrderReturnAppService, Task<T>> viec)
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
    /// Phiếu của ca trước không được ảnh hưởng ca sau (số phiếu cấp theo số phiếu trong ngày). Chỉ xoá bảng phiếu trả.
    /// </summary>
    private async Task DonPhieuCuAsync()
    {
        foreach (var bang in new[] { "OrdRefunds", "OrdReturnHistory", "OrdReturnLines", "OrdReturns" })
        {
            await using var cmd = ha.Nguon.CreateCommand($"""delete from "{bang}" """);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Đơn đã giao, một dòng 3 cái × 100.000, trong đó <paramref name="daTraTruoc"/> đã trả/đang giữ từ trước.</summary>
    private async Task<(Guid DonId, Guid DongId, Guid KhoId, string Sku)> GieoDonDaGiaoAsync(int daTraTruoc = 0)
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

    private static CreateOrderReturnInput YeuCau(Guid donId, Guid dongId, Guid khoId, int soLuong) => new()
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
    private Task<(Guid Id, string ReturnNumber)> TaoQuaDichVuAsync(
        Guid donId, Guid dongId, Guid khoId, int soLuong, DateTime? atUtc = null)
        => TrongUowAsync(async sp =>
        {
            var phieu = await sp.GetRequiredService<OrderReturnService>().TaoPhieuAsync(
                donId, khoId, "HANG_LOI", null, [(dongId, soLuong)], "W302A-" + Guid.NewGuid().ToString("N"),
                StatusActorType.Staff, Guid.NewGuid(), atUtc);
            return (phieu.Id, phieu.ReturnNumber);
        });

    /// <summary>`Status|GoodsStatus|RefundStatus|RefundedAmount|Version`.</summary>
    private async Task<string> PhieuAsync(Guid returnId)
        => (string)(await DocAsync("""
            select concat_ws('|', "Status", "GoodsStatus", "RefundStatus", "RefundedAmount"::bigint, "Version")
            from "OrdReturns" where "Id" = $1
            """, returnId))!;

    private async Task<int> TrucKetThucAsync(Guid donId)
        => (int)(await DocAsync("""select "ReturnStatus" from "OrdOrders" where "Id" = $1""", donId))!;

    private async Task<int> DaGiuAsync(Guid dongId)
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
            Lines = [new ReceiveOrderReturnLineInput { ReturnLineId = phieu.Lines[0].Id, ReceivedQuantity = 2, Disposition = "Restock" }]
        }));
        Assert.Equal(1L, await DocAsync("""select count(*) from "InvStockLedger" where "Sku" = $1""", sku));

        var chuaHoan = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.DongAsync(phieu.Id)));
        Assert.Equal("eCommerce:Return:0012", chuaHoan.Code);

        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, new GhiNhanHoanTienInput { SoTien = 50_000m }));
        var conThieu = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.DongAsync(phieu.Id)));
        Assert.Equal("eCommerce:Return:0012", conThieu.Code);
        Assert.StartsWith("4|2|1|50000|", await PhieuAsync(phieu.Id), StringComparison.Ordinal);

        var vuot = await Assert.ThrowsAsync<BusinessException>(
            () => GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, new GhiNhanHoanTienInput { SoTien = 150_001m })));
        Assert.Equal("eCommerce:Return:0007", vuot.Code);

        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieu.Id, new GhiNhanHoanTienInput { SoTien = 150_000m }));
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

    private async Task<long> DemPhieuAsync(Guid donId)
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
            await sp.GetRequiredService<OrderReturnService>().DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid());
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
                .DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid()));
            var sut = sp.GetRequiredService<OrderReturnService>();
            await (khacTruc
                ? sut.GhiNhanHoanTienAsync(phieu.Id, 1_000m, StatusActorType.Staff, Guid.NewGuid())
                : sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Guid.NewGuid()));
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
    // `D-654` (4): `Order:*` cố ý chưa map ở WP-30.
    [InlineData("eCommerce:Order:0001", HttpStatusCode.Forbidden)]
    [InlineData("eCommerce:Order:0010", HttpStatusCode.Forbidden)]
    public void TC49_i_ban_do_ma_loi_cua_Host(string ma, HttpStatusCode http)
    {
        using var scope = ha.Di.CreateScope();
        var finder = scope.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var ctx = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        Assert.Equal(http, finder.GetStatusCode(ctx, new BusinessException(ma)));
    }
}

using System.Security.Claims;
using eCommerce.Application.Contracts.Pos;
using eCommerce.Application.Contracts.Sales;
using eCommerce.Application.Pos;
using eCommerce.Customers;
using eCommerce.Inventory;
using eCommerce.Loyalty;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2d` trên Host thật (PostgreSQL 17 + Redis, quyền thật): TC-38, `LOY-001` TC-14, TC-54 (iv), TC-55 (ii) và quyền
/// đóng phiếu. Đi qua đúng app service mà API và màn MVC gọi.
/// </summary>
[Collection("loyalty-host")]
public class SalesSoKhachHostTests(LoyaltyHostFixture ha)
{
    private sealed record DonThu(Guid Id, string So, Guid DongId, Guid KhoId, Guid? KhachId);

    private async Task<object?> DocAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        using var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(scope.ServiceProvider);
        await uow.CompleteAsync();
        return kq;
    }

    /// <summary>Mỗi lời gọi một scope + UoW riêng (interceptor của ABP), dưới danh nghĩa `admin` đã seed.</summary>
    private async Task<T> GoiAsync<TSvc, T>(Func<TSvc, Task<T>> viec) where TSvc : notnull
    {
        var adminId = (Guid)(await DocAsync("""select "Id" from "AbpUsers" where "NormalizedUserName" = 'ADMIN' and "TenantId" is null"""))!;
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(AbpClaimTypes.UserId, adminId.ToString()),
                new Claim(AbpClaimTypes.UserName, "admin"),
                new Claim(AbpClaimTypes.Role, "admin")
            ],
            "qa-w302d"));

        using var scope = ha.Di.CreateScope();
        using (scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi))
        {
            return await viec(scope.ServiceProvider.GetRequiredService<TSvc>());
        }
    }

    private async Task DatRuleAsync(decimal? tiLe = 0.0001m)
    {
        await DocAsync("""delete from "LoyProgramRules" """);
        if (tiLe is { } t)
        {
            await TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                    new LoyaltyProgramRule(Guid.NewGuid(), "qa-w302d", t, 10m, 50, null, new DateOnly(2026, 1, 1)), autoSave: true);
                return true;
            });
        }
    }

    /// <summary>Đơn 3 × 100.000 giảm 30.000, thuế 24.000 ⇒ tiền hàng 270.000; đang ở `OutForDelivery`.</summary>
    private async Task<DonThu> GieoDonDangGiaoAsync(bool coKhach = true)
    {
        var (donId, dongId, khoId) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid? khachId = coKhach ? Guid.NewGuid() : null;
        var duoi = donId.ToString("N")[..10];

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>()
                .InsertAsync(new Warehouse(khoId, "KHO-" + duoi, "Kho W302d"), autoSave: true);
            if (khachId is { } id)
            {
                var khach = new Customer(id, "QA W302d", $"{id:N}@example.com", "0912345678");
                khach.KichHoat();
                await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            }

            var don = new Order(donId, "W302D-" + duoi, "web") { CustomerId = khachId };
            don.AddLine(dongId, "SKU-" + duoi, 3, 100_000m);
            don.SetDiscount(30_000m);
            don.SetTotals(24_000m, 0m);
            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup, FulfillmentStatus.OutForDelivery
                     })
            {
                don.ChuyenThucHien(buoc, StatusActorType.Staff, Guid.NewGuid(), "X");
            }

            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });

        return new DonThu(donId, "W302D-" + duoi, dongId, khoId, khachId);
    }

    private async Task<OrderStatusDto> GiaoAsync(DonThu don)
    {
        var version = (long)(await DocAsync("""select "FulfillmentVersion" from "OrdOrders" where "Id" = $1""", don.Id))!;
        return await GoiAsync<IOrderStatusAppService, OrderStatusDto>(s => s.ChangeFulfillmentStatusAsync(new ChangeFulfillmentStatusDto
        {
            OrderId = don.Id, ToStatus = FulfillmentStatus.Delivered, ReasonCode = "DA_GIAO", ExpectedVersion = version
        }));
    }

    /// <summary>`FulfillmentStatus|có dấu|số dòng lịch sử giao`.</summary>
    private async Task<string> DonAsync(DonThu don)
        => (string)(await DocAsync("""
            select concat_ws('|', o."FulfillmentStatus", (o."CustomerLedgerPostedAtUtc" is not null)::int,
                (select count(*) from "OrdStatusHistory" h where h."OrderId" = o."Id" and h."Axis" = 'Fulfillment' and h."ToStatus" = o."FulfillmentStatus"))
            from "OrdOrders" o where o."Id" = $1
            """, don.Id))!;

    /// <summary>`Points|AccumulatedAmount|Σ lô còn lại`.</summary>
    private async Task<string> SoKhachAsync(DonThu don)
        => (string)(await DocAsync("""
            select concat_ws('|', c."Points"::numeric(18,0), c."AccumulatedAmount"::bigint,
                (select coalesce(sum(l."RemainingAmount"), 0)::numeric(18,0) from "LoyCreditLots" l join "LoyAccounts" a on a."Id" = l."AccountId"
                 where a."CustomerId" = c."Id"))
            from "CusCustomers" c where c."Id" = $1
            """, don.KhachId!.Value))!;

    private Task<DoiChieuSoDuDto> DoiChieuAsync(DonThu don)
        => GoiAsync<ICustomerAppService, DoiChieuSoDuDto>(s => s.GetDoiChieuSoDuAsync(don.KhachId!.Value));

    /// <summary>Tạo → duyệt → nhận đủ → hoàn đủ tiền; phiếu sẵn sàng đóng.</summary>
    private async Task<OrderReturnDto> PhieuSanSangAsync(DonThu don, int soLuong)
    {
        var phieu = await GoiAsync<IOrderReturnAppService, OrderReturnDto>(s => s.TaoPhieuAsync(new CreateOrderReturnInput
        {
            OrderId = don.Id, WarehouseId = don.KhoId, ReasonCode = "HANG_LOI", IdempotencyKey = "W302D-" + Guid.NewGuid().ToString("N"),
            Lines = [new CreateOrderReturnLineInput { OrderLineId = don.DongId, Quantity = soLuong }]
        }));
        await GoiAsync<IOrderReturnAppService, OrderReturnDto>(s => s.DuyetAsync(phieu.Id));
        // Số phiếu cấp lại sau khi ca khác dọn dữ liệu sẽ trùng số chứng từ kho cũ ⇒ hàng lỗi/tốt không quan trọng ở đây, chỉ cần nhận đủ.
        await GoiAsync<IOrderReturnAppService, OrderReturnDto>(s => s.NhanHangAsync(phieu.Id, new ReceiveOrderReturnInput
        {
            ReceiptRevision = 1,
            Lines = [new ReceiveOrderReturnLineInput { ReturnLineId = phieu.Lines[0].Id, ReceivedQuantity = soLuong, Disposition = "Restock" }]
        }));
        return await GoiAsync<IOrderReturnAppService, OrderReturnDto>(
            s => s.GhiNhanHoanTienAsync(phieu.Id, new GhiNhanHoanTienInput { AttemptNo = 1, SoTien = phieu.Lines[0].RefundAmount, EvidenceReference = "UNC-1" }));
    }

    private Task<OrderReturnDto> DongAsync(Guid phieuId)
        => GoiAsync<IOrderReturnAppService, OrderReturnDto>(s => s.DongAsync(phieuId));

    private async Task<int> TrangThaiPhieuAsync(Guid id)
        => (int)(await DocAsync("""select "Status" from "OrdReturns" where "Id" = $1""", id))!;

    // ── TC-38: vào `Delivered` ───────────────────────────────────────────────────────────────────

    /// <summary>TC-38 (i) + đảo: 270.000 ⇒ 27 điểm; trả 1/3 ⇒ trừ 90.000 và 9 điểm; đối chiếu khớp ở mọi mốc.</summary>
    [Fact]
    public async Task TC38_i_giao_ghi_so_khach__dong_phieu_dao_dung_phan__doi_chieu_khop()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();

        await GiaoAsync(don);

        Assert.Equal("5|1|1", await DonAsync(don));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));
        var sauGiao = await DoiChieuAsync(don);
        Assert.Equal((270_000m, 0m, true), (sauGiao.TongDonHang, sauGiao.TongTraDonHang, sauGiao.TienTichLuyKhop));

        var phieu = await PhieuSanSangAsync(don, 1);
        Assert.Equal("27|270000|27", await SoKhachAsync(don));              // chưa đóng ⇒ chưa đảo

        Assert.Equal("Closed", (await DongAsync(phieu.Id)).Status);

        Assert.Equal("18|180000|18", await SoKhachAsync(don));
        Assert.Equal(1L, await DocAsync(
            """select count(*) from "LoyLedgerEntries" where "ReferenceType" = 'OrderReturn' and "ReferenceId" = $1 and "AmountDelta" = -9""",
            phieu.Id.ToString("D")));
        var sauTra = await DoiChieuAsync(don);
        Assert.Equal((270_000m, 90_000m, true), (sauTra.TongDonHang, sauTra.TongTraDonHang, sauTra.TienTichLuyKhop));

        await Assert.ThrowsAsync<BusinessException>(() => DongAsync(phieu.Id));     // `Closed` hấp thụ
        Assert.Equal("18|180000|18", await SoKhachAsync(don));
    }

    [Fact]
    public async Task TC38_ii_don_khong_khach__giao_duoc_ca_khi_khong_co_luat_diem()
    {
        await DatRuleAsync(null);
        var don = await GieoDonDangGiaoAsync(coKhach: false);

        await GiaoAsync(don);

        Assert.Equal("5|0|1", await DonAsync(don));
        Assert.Equal("Closed", (await DongAsync((await PhieuSanSangAsync(don, 3)).Id)).Status);
    }

    /// <summary>TC-38 (iii), `D-133` (5): không ghi được điểm ⇒ đơn không sang "đã giao", không còn dấu vết; có luật thì giao lại được.</summary>
    [Fact]
    public async Task TC38_iii_B1_NEM__rollback_ca_buoc_chuyen__sua_xong_giao_lai_duoc()
    {
        await DatRuleAsync(null);
        var don = await GieoDonDangGiaoAsync();

        Assert.Equal("eCommerce:Loyalty:0002", (await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(don))).Code);

        Assert.Equal("4|0|1", await DonAsync(don));
        Assert.Equal(0L, await DocAsync(
            """select count(*) from "OrdStatusHistory" where "OrderId" = $1 and "ToStatus" = 5 and "Axis" = 'Fulfillment'""", don.Id));
        Assert.Equal("0|0|0", await SoKhachAsync(don));

        await DatRuleAsync();
        await GiaoAsync(don);
        Assert.Equal("5|1|1", await DonAsync(don));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));
    }

    /// <summary>
    /// `D-664`: đơn USD có khách ⇒ `400` `Money:0001`, đơn và sổ khách không đổi; không khách thì giao được; `vnd` chữ thường ghi sổ
    /// như thường.
    /// </summary>
    [Theory]
    [InlineData("USD", true, "4|0|1")]
    [InlineData("USD", false, "5|0|1")]
    [InlineData("vnd", true, "5|1|1")]
    public async Task D664_tien_te_khi_giao(string tien, bool coKhach, string sauDo)
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync(coKhach);
        await DocAsync("""update "OrdOrders" set "Currency" = $2 where "Id" = $1""", don.Id, tien);
        var phienBan = await DocAsync("""select concat_ws('|', "RowVersion", "ConcurrencyStamp") from "OrdOrders" where "Id" = $1""", don.Id);

        if (sauDo[0] == '4')
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(don));

            Assert.Equal("eCommerce:Money:0001", loi.Code);
            using var scope = ha.Di.CreateScope();
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, scope.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>()
                .GetStatusCode(new DefaultHttpContext { RequestServices = scope.ServiceProvider }, loi));
            Assert.Equal(phienBan, await DocAsync("""select concat_ws('|', "RowVersion", "ConcurrencyStamp") from "OrdOrders" where "Id" = $1""", don.Id));
            Assert.Equal(0L, await DocAsync("""select count(*) from "LoyLedgerEntries" where "ReferenceId" = $1""", don.Id.ToString("D")));
        }
        else
        {
            await GiaoAsync(don);
        }

        Assert.Equal(sauDo, await DonAsync(don));
        if (coKhach)
        {
            Assert.Equal(sauDo[0] == '4' ? "0|0|0" : "27|270000|27", await SoKhachAsync(don));
        }
    }

    /// <summary>`LOY-001` TC-14: hai người cùng bấm "đã giao" ⇒ một lần ghi sổ; người thua nhận mã của **đơn**, không phải của điểm.</summary>
    [Fact]
    public async Task TC14_hai_luong_cung_giao__mot_lan_ghi_so()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();

        var kq = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            try
            {
                await GiaoAsync(don);
                return "ok";
            }
            catch (BusinessException ex)
            {
                return ex.Code;
            }
        }));

        Assert.Single(kq, x => x == "ok");
        Assert.All(kq.Where(x => x != "ok"), x => Assert.Contains(x, new[]
        {
            "eCommerce:Order:0001", "eCommerce:Order:0002", "eCommerce:Order:0003"
        }));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));
        Assert.Equal(1L, await SoButToanCuaDonAsync(don));
    }

    private async Task<long> SoButToanCuaDonAsync(DonThu don)
        => (long)(await DocAsync(
            """select count(*) from "LoyLedgerEntries" where "ReferenceType" = 'Order' and "ReferenceId" = $1""", don.Id.ToString("D")))!;

    /// <summary>
    /// `LOY-001` TC-14 + TC-38 (iv): gửi lại "đã giao" bị từ chối; đơn đi lại rồi giao lại 100 lần (đã có dấu) vẫn **một** lần ghi sổ.
    /// </summary>
    [Fact]
    public async Task TC14_gui_lai_va_giao_lai_100_lan__mot_lan_ghi_so()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await GiaoAsync(don);

        Assert.StartsWith("eCommerce:Order:", (await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(don))).Code);

        for (var i = 0; i < 100; i++)
        {
            await DocAsync("""update "OrdOrders" set "FulfillmentStatus" = 4 where "Id" = $1""", don.Id);
            await GiaoAsync(don);
        }

        Assert.Equal(1L, await SoButToanCuaDonAsync(don));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));
    }

    /// <summary>TC-38 (vi): hoá đơn POS 100.000 + đơn giao 270.000 + trả 90.000 của đơn ⇒ đối chiếu vẫn khớp.</summary>
    [Fact]
    public async Task TC38_vi_hoa_don_POS_va_don_giao_va_phieu_tra__doi_chieu_khop()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await BanLeAsync(don.KhachId!.Value, 100_000m);
        await GiaoAsync(don);
        await DongAsync((await PhieuSanSangAsync(don, 1)).Id);

        var kq = await DoiChieuAsync(don);

        Assert.Equal((100_000m, 270_000m, 90_000m, 280_000m, true),
            (kq.TongHoaDon, kq.TongDonHang, kq.TongTraDonHang, kq.AccumulatedAmount, kq.TienTichLuyKhop));
        Assert.Equal("28|280000|28", await SoKhachAsync(don));
    }

    private sealed class KhoPosGia : IPosStockGateway
    {
        public Task<Guid> XuatBanLeAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
            => Task.FromResult(Guid.NewGuid());

        public Task<Guid> NhapHangTraAsync(Guid warehouseId, string number, string retailBillNumber, IReadOnlyCollection<PosStockLine> lines, DateTime atUtc, string? note = null)
            => Task.FromResult(Guid.NewGuid());
    }

    /// <summary>Hoá đơn bán lẻ thật (một dòng, trả đủ tiền mặt); chỉ kho là bản giả — cùng khuôn `PostgreSqlLoyaltyPosCrTests`.</summary>
    private async Task BanLeAsync(Guid khachId, decimal tien)
    {
        var kho = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<CashSession, Guid>>().InsertAsync(
                new CashSession(Guid.NewGuid(), "CA-" + kho.ToString("N")[..10], kho, null, 0m, DateTime.UtcNow), autoSave: true);
            return true;
        });
        await TrongUowAsync(async sp =>
        {
            var ban = new RetailBillAppService(
                sp.GetRequiredService<IRepository<RetailBill, Guid>>(),
                sp.GetRequiredService<IRepository<RetailBillLine, Guid>>(),
                sp.GetRequiredService<IRepository<RetailBillPayment, Guid>>(),
                sp.GetRequiredService<IRepository<CashSession, Guid>>(),
                new KhoPosGia(),
                sp.GetRequiredService<IRepository<RetailReturn, Guid>>(),
                sp.GetRequiredService<ILoyaltyEarnGateway>(),
                sp.GetRequiredService<IDataScopeResolver>())
            {
                LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>()
            };
            await ban.CreateAsync(new CreateRetailBillDto
            {
                ClientBillId = Guid.NewGuid(), WarehouseId = kho, CustomerId = khachId,
                Lines = [new CreateRetailBillLineDto { Sku = "POS-1", Quantity = 1m, UnitPrice = tien }],
                Payments = [new CreateRetailBillPaymentDto { Method = RetailPaymentMethod.Cash, Amount = tien }]
            });
            return true;
        });
    }

    // ── Đóng phiếu ───────────────────────────────────────────────────────────────────────────────

    /// <summary>TC-38 (v): đơn "đã giao" nhưng chưa từng ghi sổ (nhập từ Nhanh) ⇒ đóng phiếu không trừ gì của khách.</summary>
    [Fact]
    public async Task TC38_v_don_khong_co_dau__dong_phieu_khong_dao()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await GiaoAsync(don);
        await DocAsync("""update "OrdOrders" set "CustomerLedgerPostedAtUtc" = null where "Id" = $1""", don.Id);

        await DongAsync((await PhieuSanSangAsync(don, 3)).Id);

        Assert.Equal("27|270000|27", await SoKhachAsync(don));
    }

    /// <summary>`B2` NÉM ⇒ phiếu không đóng (cùng UoW). Dựng bằng khách bị xoá khỏi bảng: cổng không tìm thấy khách.</summary>
    [Fact]
    public async Task B2_NEM__phieu_khong_dong()
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await GiaoAsync(don);
        var phieu = await PhieuSanSangAsync(don, 1);
        await DocAsync("""update "CusCustomers" set "IsDeleted" = true where "Id" = $1""", don.KhachId!.Value);
        var lichSu = await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id);

        // Phiếu đã được lưu trong UoW **trước** khi cổng ném ⇒ các phép đọc dưới đây đo đúng việc rollback.
        Assert.Equal("eCommerce:Loyalty:0008", (await Assert.ThrowsAsync<BusinessException>(() => DongAsync(phieu.Id))).Code);

        Assert.Equal((int)ReturnLifecycleStatus.Received, await TrangThaiPhieuAsync(phieu.Id));
        Assert.Equal(lichSu, await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));

        await DocAsync("""update "CusCustomers" set "IsDeleted" = false where "Id" = $1""", don.KhachId!.Value);
        Assert.Equal("Closed", (await DongAsync(phieu.Id)).Status);
    }

    [Theory]
    [InlineData("""with t as (update "OrdReturns" set "RefundStatus" = 0 where "Id" = $1) update "OrdReturnLines" set "OrderTaxAllocatedSnapshot" = null where "ReturnId" = $1""", 4)] // TC-54 (iv)
    [InlineData("""update "OrdReturns" set "GoodsStatus" = 4, "Status" = 1, "ReceivedAtUtc" = null where "Id" = $1""", 1)]          // TC-55 (ii)
    public async Task TC54_iv_TC55_ii_khong_dong_duoc__0_ghi(string sua, int trangThai)
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await GiaoAsync(don);
        var phieu = await PhieuSanSangAsync(don, 1);
        await DocAsync(sua, phieu.Id);
        var lichSu = await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id);

        Assert.Equal("eCommerce:Sales:0010", (await Assert.ThrowsAsync<BusinessException>(() => DongAsync(phieu.Id))).Code);

        Assert.Equal(trangThai, await TrangThaiPhieuAsync(phieu.Id));
        Assert.Equal(lichSu, await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id));
        Assert.Equal("27|270000|27", await SoKhachAsync(don));
    }

    /// <summary>Quyền thật: `Orders.Manage` không còn đóng được phiếu; `Return.Approve` thì được dù không có quyền nào của điểm thưởng.</summary>
    [Theory]
    [InlineData("eCommerce.Orders.Manage", false)]
    [InlineData("eCommerce.Orders.Return.Receive", false)]
    [InlineData("eCommerce.Orders.Return.Approve", true)]
    public async Task Quyen_dong_phieu__chi_Return_Approve(string quyen, bool duoc)
    {
        await DatRuleAsync();
        var don = await GieoDonDangGiaoAsync();
        await GiaoAsync(don);
        var phieu = await PhieuSanSangAsync(don, 1);
        var nguoiId = Guid.NewGuid();
        foreach (var q in new[] { "eCommerce.Orders", quyen })
        {
            await DocAsync("""
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)
                """, q, nguoiId.ToString());
        }

        using var scope = ha.Di.CreateScope();
        var nguoi = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AbpClaimTypes.UserId, nguoiId.ToString())], "qa-w302d"));
        using var _ = scope.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(nguoi);
        Task<OrderReturnDto> Dong() => scope.ServiceProvider.GetRequiredService<IOrderReturnAppService>().DongAsync(phieu.Id);

        if (duoc)
        {
            Assert.Equal("Closed", (await Dong()).Status);
        }
        else
        {
            await Assert.ThrowsAsync<Volo.Abp.Authorization.AbpAuthorizationException>(Dong);
        }

        Assert.Equal(duoc ? "18|180000|18" : "27|270000|27", await SoKhachAsync(don));
    }
}

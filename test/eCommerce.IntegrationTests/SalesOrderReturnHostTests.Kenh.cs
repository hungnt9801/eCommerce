using System.Reflection;
using eCommerce.ChannelHub.Directory;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003-arch` §9.1 lát 7a trên PostgreSQL thật: cổng tiền hoàn hỏng dữ liệu, bộ ghi kênh từ DI của Host, mức cô lập.</summary>
public partial class SalesOrderReturnHostTests
{
    private Task<IReadOnlyList<OrderRefundReportDto>> HoanNgayAsync(DateTime tu)
        => CongDonAsync(c => c.GetRefundsAsync(tu, tu.AddDays(1)));

    private Task<object?> DatGioHoanAsync(Guid phieu, DateTime luc)
        => DocAsync("""update "OrdRefunds" set "OccurredAtUtc" = $2, "CreationTime" = $2 where "ReturnId" = $1""", phieu, luc);

    private Task<object?> DatGioKetQuaAsync(Guid phieu, DateTime luc)
        => DocAsync("""update "OrdReturnHistory" set "OccurredAtUtc" = $2, "CreationTime" = $2 where "ReturnId" = $1 and "ReasonCode" = 'KET_QUA_CONG'""",
            phieu, luc);

    /// <summary>Ghi ô kênh của ngày bằng bộ ghi đăng ký trong Host, dưới khoá kỳ chốt như khung.</summary>
    private Task<long> GhiOKenhAsync(DateOnly ngay, Func<IServiceProvider, IBoGhiO>? boGhi = null)
        => TrongUowAsync(async sp =>
        {
            var ghi = boGhi?.Invoke(sp) ?? sp.GetServices<IBoGhiO>().Single(x => x.Projection == RepProjection.HieuSuatKenh);
            var ky = await sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync();
            return await ghi.GhiNgayAsync(ngay, ky, Guid.NewGuid(), default);
        });

    private async Task<string> OKenhAsync(DateOnly ngay)
        => (string)(await DocAsync("""
            select coalesce(string_agg(concat_ws('|', "ChannelCode", coalesce("ChannelShopId"::text, '-'), "RefundAmount"::bigint), ';'
                       order by "ChannelCode", "ChannelShopId"), '')
            from "RptChannelDailyPerformance" where "BusinessDate" = $1 and "TenantId" is null
            """, ngay))!;

    /// <summary>`D-749` ⑥ (i)(ii) và `D-748` ⑥ (ii).</summary>
    [Fact]
    public async Task REP003_L7a_cong__phieu_xoa_mem_va_mat_lan_hoan()
    {
        var w = MocUtc(2013, 3, 10);
        var tay = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(tay.PhieuId, Hoan(1, 10_000m, "UNC-7A1")));
        _giuPhieuCu = true;
        var qua = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using (await BatCongAsync())
        {
            await GoiAsync(s => s.HoanQuaCongAsync(qua.PhieuId, QuaCong(1, 20_000m)));
        }

        await DatGioHoanAsync(tay.PhieuId, w.AddHours(1));
        await DatGioHoanAsync(qua.PhieuId, w.AddDays(2).AddHours(1));
        await DatGioKetQuaAsync(qua.PhieuId, w.AddDays(4).AddHours(1));
        await DocAsync("""update "OrdReturns" set "IsDeleted" = true where "Id" in ($1, $2)""", tay.PhieuId, qua.PhieuId);

        foreach (var (ngay, phieu, soTien) in new[] { (0, tay.PhieuId, 10_000m), (4, qua.PhieuId, 20_000m) })
        {
            var x = Assert.Single(await HoanNgayAsync(w.AddDays(ngay)));
            Assert.Equal((phieu, (Guid?)null, (string?)null, soTien, (DateTime?)null, (DateTime?)null),
                (x.ReturnId, x.OrderId, x.ChannelCode, x.Amount, x.OccurredAtUtc, x.RecordedAtUtc));
        }

        Assert.Empty(await HoanNgayAsync(w.AddDays(1)));
        Assert.Empty(await HoanNgayAsync(w.AddDays(2))); // ngày gửi lệnh không phải mốc

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiOKenhAsync(DateOnly.FromDateTime(w)));
        Assert.Equal((ReportingErrorCodes.DongMoCoi, (object)"không đọc được phiếu trả"), (loi.Code, loi.Data["lyDo"]));
        Assert.Equal(string.Empty, await OKenhAsync(DateOnly.FromDateTime(w)));

        await DocAsync("""delete from "OrdRefunds" where "ReturnId" = $1""", qua.PhieuId);
        var khongLan = Assert.Single(await HoanNgayAsync(w.AddDays(4)));
        Assert.Equal(((Guid?)null, 0m, (string?)null, (Guid?)null), (khongLan.RefundId, khongLan.Amount, khongLan.Currency, khongLan.OrderId));

        await DocAsync("""update "OrdReturns" set "IsDeleted" = false where "Id" = $1""", qua.PhieuId);
        var conPhieu = Assert.Single(await HoanNgayAsync(w.AddDays(4)));
        Assert.Equal(((Guid?)null, (Guid?)qua.DonId, "web", "VND", (DateTime?)null),
            (conPhieu.RefundId, conPhieu.OrderId, conPhieu.ChannelCode, conPhieu.Currency, conPhieu.RecordedAtUtc));
    }

    /// <summary>
    /// `D-729` ⑥ (i)(iii)(v) trên PostgreSQL thật: gửi lệnh ngày D, có kết quả ngày D+2 ⇒ tiền vào ô D+2; mất dòng kết quả ⇒ `0005`.
    /// BR-REP-003-011.
    /// </summary>
    [Fact]
    public async Task REP003_L7b_hoan_qua_cong__tien_vao_ngay_co_ket_qua__mat_dong_ket_qua_thi_0005()
    {
        var w = MocUtc(2013, 11, 10);
        var d = DateOnly.FromDateTime(w);
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using (await BatCongAsync())
        {
            await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 40_000m)));
        }

        await DatGioHoanAsync(p.PhieuId, w.AddHours(1));
        await DatGioKetQuaAsync(p.PhieuId, w.AddDays(2).AddHours(1));

        await GhiOKenhAsync(d);
        await GhiOKenhAsync(d.AddDays(2));

        Assert.Equal(string.Empty, await OKenhAsync(d));
        Assert.Equal("web|-|40000", await OKenhAsync(d.AddDays(2)));

        await DocAsync("""delete from "OrdReturnHistory" where "ReturnId" = $1 and "ReasonCode" = 'KET_QUA_CONG'""", p.PhieuId);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiOKenhAsync(d));
        Assert.Equal((ReportingErrorCodes.DongMoCoi, (object)"không ghép được kết quả hoàn"), (loi.Code, loi.Data["lyDo"]));
    }

    /// <summary>`D-750` ⑥ (i)(ii)(iii): ba cách mất đơn; đơn không có shop không phải lỗi; khôi phục ⇒ đúng shop.</summary>
    [Fact]
    public async Task REP003_L7a_bo_ghi__mat_don_thi_0005__khoi_phuc_thi_dung_shop()
    {
        var w = MocUtc(2013, 6, 10);
        var ngay = DateOnly.FromDateTime(w);
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 30_000m, "UNC-7A2")));
        await DatGioHoanAsync(p.PhieuId, w.AddHours(1));

        var khongShop = Assert.Single(await HoanNgayAsync(w));
        Assert.Null(khongShop.ChannelShopId);
        Assert.NotNull(khongShop.RecordedAtUtc);
        await GhiOKenhAsync(ngay);
        Assert.Equal("web|-|30000", await OKenhAsync(ngay));

        var shop = Guid.NewGuid();
        await DocAsync("""update "OrdOrders" set "ChannelShopId" = $2 where "Id" = $1""", p.DonId, shop);
        await GhiOKenhAsync(ngay);
        Assert.Equal($"web|{shop}|30000", await OKenhAsync(ngay));

        foreach (var (hong, khoiPhuc) in new[]
                 {
                     ("""update "OrdOrders" set "IsDeleted" = true where "Id" = $1""",
                         """update "OrdOrders" set "IsDeleted" = false where "Id" = $1"""),
                     ("""update "OrdOrders" set "TenantId" = gen_random_uuid() where "Id" = $1""",
                         """update "OrdOrders" set "TenantId" = null where "Id" = $1"""),
                 })
        {
            await DocAsync(hong, p.DonId);

            var x = Assert.Single(await HoanNgayAsync(w));
            Assert.Equal(((Guid?)p.DonId, (string?)null, 30_000m, (DateTime?)null), (x.OrderId, x.ChannelCode, x.Amount, x.RecordedAtUtc));
            var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiOKenhAsync(ngay));
            Assert.Equal((ReportingErrorCodes.DongMoCoi, (object)"không đọc được đơn"), (loi.Code, loi.Data["lyDo"]));
            Assert.Equal($"web|{shop}|30000", await OKenhAsync(ngay));

            await DocAsync(khoiPhuc, p.DonId);
            await GhiOKenhAsync(ngay);
            Assert.Equal($"web|{shop}|30000", await OKenhAsync(ngay));
        }

        // Xoá thật (không có khoá ngoại từ phiếu tới đơn).
        await DocAsync("""delete from "OrdStatusHistory" where "OrderId" = $1""", p.DonId);
        await DocAsync("""delete from "OrdOrderLines" where "OrderId" = $1""", p.DonId);
        await DocAsync("""delete from "OrdOrders" where "Id" = $1""", p.DonId);
        var mat = await Assert.ThrowsAsync<BusinessException>(() => GhiOKenhAsync(ngay));
        Assert.Equal((object)"không đọc được đơn", mat.Data["lyDo"]);
    }

    private async Task<Order> GieoDonKenhAsync(string kenh, Guid? shop, DateTime taoLuc, Action<Order>? lam = null)
    {
        var don = new Order(Guid.NewGuid(), "K7A-" + Guid.NewGuid().ToString("N")[..12], kenh) { ChannelShopId = shop };
        don.AddLine(Guid.NewGuid(), "K7A-SKU", 1, 100_000m);
        lam?.Invoke(don);
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });
        await DatGioDonAsync(don.Id, taoLuc);
        return don;
    }

    private Task<List<RptChannelDailyPerformance>> DongKenhAsync(DateOnly ngay)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().GetListAsync(x => x.BusinessDate == ngay));

    private Task<long> GhiBanHangAsync(DateOnly ngay)
        => GhiOKenhAsync(ngay, sp => sp.GetServices<IBoGhiO>().Single(x => x.Projection == RepProjection.BanHang));

    /// <summary>
    /// TC-50 (iii), TC-41 (ii), TC-43, TC-32, TC-31, TC-49: cờ mốc giao tắt, bộ ghi `BanHang` rồi `HieuSuatKenh` của Host trên
    /// PostgreSQL thật ⇒ hai báo cáo cùng số; chạy lại không nhân dòng.
    /// </summary>
    [Fact]
    public async Task REP003_L7a_BanHang_roi_HieuSuatKenh__lech_0_dong()
    {
        var w = MocUtc(2012, 3, 10, 3);
        var ngay = DateOnly.FromDateTime(w);
        var shop = Guid.NewGuid();
        await GieoDonKenhAsync("web", null, w, d =>
        {
            d.SetDiscount(10_000m);
            d.SetTotals(0m, 30_000m);
            d.Lines.Single().TaxAmount = 1_234.5m;
        });
        await GieoDonKenhAsync("web", null, w, d => d.DatVanChuyen(phiShipThucTe: 0m, codAmount: 0m));
        await GieoDonKenhAsync("shopee", shop, w, d =>
        {
            d.ChannelFeeAmount = 5_000m;
            d.DatVanChuyen(phiShipThucTe: 1_000m, codAmount: 0m);
        });
        await GieoDonKenhAsync("shopee", Guid.NewGuid(), w);

        var co = await TrongUowAsync(sp =>
        {
            var o = sp.GetRequiredService<IOptions<ReportingOptions>>().Value;
            var cu = o.DonHangTheoMocGiao;
            o.DonHangTheoMocGiao = false;
            return Task.FromResult((o, cu));
        });

        try
        {
            await GhiBanHangAsync(ngay);
            Assert.Equal(3, await GhiOKenhAsync(ngay));
            Assert.Equal(3, await GhiOKenhAsync(ngay));
        }
        finally
        {
            co.o.DonHangTheoMocGiao = co.cu;
        }

        var gop = Assert.Single(await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>()
            .GetListAsync(x => x.BusinessDate == ngay && x.Nguon == NguonBaoCao.DonHang)));
        var o3 = await DongKenhAsync(ngay);

        Assert.Equal(3, o3.Count);
        Assert.Equal(390_000m, gop.Revenue);
        Assert.Equal(
            (gop.Revenue, gop.VatTotal, gop.ChannelFeeAmount ?? 0m, gop.ShippingFeeMissingCount, gop.ChannelFeeMissingCount),
            (o3.Sum(x => x.NetRevenueAmount), o3.Sum(x => x.TaxAmount), o3.Sum(x => x.ChannelFeeEstimatedAmount ?? 0m),
                (int?)o3.Sum(x => x.ShippingFeeMissingCount), (int?)o3.Sum(x => x.ChannelFeeMissingCount)));

        var web = Assert.Single(o3, x => x.ChannelCode == "web");
        Assert.Equal(((Guid?)null, 2, 2, (decimal?)null, (decimal?)null, false),
            (web.ChannelShopId, web.GrossOrders, web.RevenueOrderCount, web.ChannelFeeEstimatedAmount, web.ChannelFeeActualAmount,
                web.SettlementPending));
        var san = Assert.Single(o3, x => x.ChannelShopId == shop);
        Assert.Equal(((decimal?)5_000m, (decimal?)null, true), (san.ChannelFeeEstimatedAmount, san.ChannelFeeActualAmount, san.SettlementPending));
    }

    /// <summary>TC-41 (i): đơn tạo 23:30 giờ VN ngày D, fact ghi ở D+2 ⇒ số đếm ở D, nhóm tiền ở D+2.</summary>
    [Fact]
    public async Task REP003_L7a_hai_nhom_hai_moc()
    {
        var w = MocUtc(2012, 6, 10, 16).AddMinutes(30);
        var d = new DateOnly(2012, 6, 10);
        var don = await GieoDonKenhAsync("web", null, w);
        await TrongUowAsync(async sp =>
        {
            var nguon = AnhXaNguonBanHang.TuDonHang(don, don.Lines.ToList(), d.AddDays(2), w.AddDays(2));
            var ket = TongHopDoanhThu.TinhNgay([nguon.ChungTu], nguon.Dong);
            await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>()
                .InsertManyAsync(ket.Dong.Select(x => RptFactSalesLine.TuSuKien(Guid.NewGuid(), x)).ToList(), autoSave: true);
            return true;
        });

        await GhiOKenhAsync(d);
        await GhiOKenhAsync(d.AddDays(2));

        var tao = Assert.Single(await DongKenhAsync(d));
        var tien = Assert.Single(await DongKenhAsync(d.AddDays(2)));
        Assert.Equal((1, 0, 0m, (decimal?)null), (tao.GrossOrders, tao.RevenueOrderCount, tao.NetRevenueAmount, tao.AovAmount));
        Assert.Equal((0, 1, 100_000m, (decimal?)100_000m), (tien.GrossOrders, tien.RevenueOrderCount, tien.NetRevenueAmount, tien.AovAmount));
    }

    /// <summary>
    /// `REP-003-arch` §5.5: kết quả cổng commit XEN GIỮA câu đọc lần hoàn và câu đọc lịch sử ⇒ ô ghi được, không `0005` giả. Đối chứng
    /// âm: bỏ mức `RepeatableRead` ở `DocTienHoan` ⇒ đỏ.
    /// </summary>
    [Fact]
    public async Task REP003_L7a_ket_qua_cong_commit_xen_giua__o_ghi_duoc()
    {
        var w = MocUtc(2013, 9, 10);
        var ngay = DateOnly.FromDateTime(w);
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using (await BatCongAsync())
        {
            await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 50_000m)));
            ha.CongHoan.Dat(CongTra(daHoan: true, "00", "VNP-" + Guid.NewGuid().ToString("N")[..12]));
            await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(2, 150_000m)));
        }

        await DatGioHoanAsync(p.PhieuId, w.AddHours(1));
        await DatGioKetQuaAsync(p.PhieuId, w.AddHours(2));
        var thanhCong = (int)OrderRefundStatus.Succeeded;
        var dangXuLy = (int)OrderRefundStatus.Processing;

        // Đưa lần 2 về "đang chờ kết quả": cất dòng kết quả cuối, trả lại trong một lệnh (một giao dịch).
        await DocAsync("drop table if exists qa_n332_ls");
        await DocAsync($"""
            create table qa_n332_ls as select * from "OrdReturnHistory"
            where "ReturnId" = '{p.PhieuId}' and "ReasonCode" = 'KET_QUA_CONG' order by "VersionAfter" desc limit 1
            """);
        await DocAsync("""delete from "OrdReturnHistory" where "Id" in (select "Id" from qa_n332_ls)""");
        await DocAsync("""update "OrdRefunds" set "Status" = $2 where "ReturnId" = $1 and "AttemptNo" = 2""", p.PhieuId, dangXuLy);

        var daChen = false;

        async Task ChenAsync()
        {
            daChen = true;
            await DocAsync($"""
                insert into "OrdReturnHistory" select * from qa_n332_ls;
                update "OrdRefunds" set "Status" = {thanhCong} where "ReturnId" = '{p.PhieuId}' and "AttemptNo" = 2;
                """);
        }

        IBoGhiO DungBoGhi(IServiceProvider sp)
        {
            var chen = DispatchProxy.Create<IAsyncQueryableExecuter, ChenSauCauDocLanHoan>();
            ((ChenSauCauDocLanHoan)(object)chen).That = sp.GetRequiredService<IAsyncQueryableExecuter>();
            ((ChenSauCauDocLanHoan)(object)chen).Chen = ChenAsync;
            var cong = new OrderReportReader(
                sp.GetRequiredService<IRepository<Order, Guid>>(), sp.GetRequiredService<IRepository<OrderStatusHistory, Guid>>(),
                sp.GetRequiredService<IRepository<OrderReturn, Guid>>(), sp.GetRequiredService<IRepository<OrderReturnHistory, Guid>>(),
                sp.GetRequiredService<IRepository<OrderRefund, Guid>>(), chen, NullLogger<OrderReportReader>.Instance);
            var nguon = new DocOKenh(
                sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>(), sp.GetRequiredService<IAsyncQueryableExecuter>(), cong,
                new DocTienHoan(cong, sp.GetRequiredService<IUnitOfWorkManager>(), NullLogger<DocTienHoan>.Instance),
                sp.GetRequiredService<IChannelDirectory>(), sp.GetRequiredService<IUnclassifiedTaxSkuLookup>(),
                sp.GetRequiredService<IOptions<ReportingOptions>>(), NullLogger<DocOKenh>.Instance);

            return new BoGhiHieuSuatKenh(
                nguon, sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>(), sp.GetRequiredService<IKhoaBaoCao>(),
                sp.GetRequiredService<IGuidGenerator>(), sp.GetRequiredService<ICurrentTenant>(), sp.GetRequiredService<IClock>());
        }

        await GhiOKenhAsync(ngay, DungBoGhi);

        Assert.True(daChen, "không chen được giữa hai câu đọc");
        Assert.Equal("web|-|50000", await OKenhAsync(ngay));
        await GhiOKenhAsync(ngay);
        Assert.Equal("web|-|200000", await OKenhAsync(ngay));
        await DocAsync("drop table qa_n332_ls");
    }

    /// <summary>Chạy hành động ngay sau câu đọc lần hoàn qua cổng (lần thứ hai chiếu ra `LanHoanDoc`).</summary>
    public class ChenSauCauDocLanHoan : DispatchProxy
    {
        private int _lan;

        public IAsyncQueryableExecuter That { get; set; } = default!;

        public Func<Task> Chen { get; set; } = default!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            var kq = targetMethod!.Invoke(That, args);

            if (targetMethod.Name != "ToListAsync" || targetMethod.GetGenericArguments()[0].Name != "LanHoanDoc" || ++_lan != 2)
            {
                return kq;
            }

            return typeof(ChenSauCauDocLanHoan).GetMethod(nameof(SauAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(targetMethod.ReturnType.GetGenericArguments()[0])
                .Invoke(this, [kq]);
        }

        private async Task<T> SauAsync<T>(Task<T> truoc)
        {
            var kq = await truoc;
            await Chen();
            return kq;
        }
    }
}

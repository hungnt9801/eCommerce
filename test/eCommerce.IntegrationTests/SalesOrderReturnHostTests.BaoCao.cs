using eCommerce.Catalog;
using eCommerce.ChannelHub.Channels;
using eCommerce.ChannelHub.Directory;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.DynamicProxy;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §6.3, lát 6 — ba cổng đọc lấy từ DI của Host trên PostgreSQL thật. Mỗi ca đặt mốc giờ vào một khoảng quá khứ riêng
/// bằng SQL nên không thấy dữ liệu của ca khác.
/// </summary>
public partial class SalesOrderReturnHostTests
{
    private Task<T> CongDonAsync<T>(Func<IOrderReportReader, Task<T>> viec)
        => TrongUowAsync(sp => viec(sp.GetRequiredService<IOrderReportReader>()));

    private static DateTime MocUtc(int nam, int thang, int ngay, int gio = 0) => new(nam, thang, ngay, gio, 0, 0, DateTimeKind.Utc);

    private Task<object?> DatGioDonAsync(Guid don, DateTime luc)
        => DocAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""", don, luc);

    private Task<object?> DatGioDongAsync(Guid don, string truc, int den, DateTime ghiLuc, DateTime xayRa)
        => DocAsync("""
            update "OrdStatusHistory" set "CreationTime" = $4, "OccurredAtUtc" = $5 where "OrderId" = $1 and "Axis" = $2 and "ToStatus" = $3
            """, don, truc, den, ghiLuc, xayRa);

    private async Task<Guid> GieoDonAsync(DateTime taoLuc, Action<Order>? lam = null)
    {
        var don = new Order(Guid.NewGuid(), "R6-" + Guid.NewGuid().ToString("N")[..12], "shopee") { ChannelShopId = Guid.NewGuid() };
        don.AddLine(Guid.NewGuid(), "R6-SKU", 1, 100_000m);
        lam?.Invoke(don);
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });
        await DatGioDonAsync(don.Id, taoLuc);
        return don.Id;
    }

    private static void Huy(Order don) => don.HuyDonNhanh(FulfillmentStatus.CustomerCancelled, StatusActorType.Staff, Guid.NewGuid(), "X");

    private static void Tra(Order don)
    {
        foreach (var buoc in new[] { ReturnStatus.ReturnRequested, ReturnStatus.ReturnApproved, ReturnStatus.Returned })
        {
            don.ChuyenKetThuc(buoc, StatusActorType.Staff, Guid.NewGuid(), "X");
        }
    }

    private async Task<List<OrderCountEventDto>> SuKienAsync(DateTime tu, DateTime den, int trang = 5000)
    {
        var ds = new List<OrderCountEventDto>();
        OrderCountEventDto? cuoi = null;
        while (true)
        {
            var p = await CongDonAsync(c => c.GetCountEventsAsync(new GetOrderCountEventsInput
            {
                FromUtc = tu, ToUtc = den, PageSize = trang,
                AfterRecordedAtUtc = cuoi?.RecordedAtUtc, AfterOrderId = cuoi?.OrderId, AfterKind = cuoi?.Kind,
            }));
            ds.AddRange(p.Items);
            if (!p.HasMore)
            {
                return ds;
            }

            cuoi = p.Items[^1];
            Assert.True(ds.Count < 100, "con trỏ không tiến");
        }
    }

    [Fact]
    public async Task REP003_L6_resolve_ba_cong_tu_DI_cua_Host()
        => Assert.Equal(
            "eCommerce.Sales.Reporting.OrderReportReader|eCommerce.ChannelHub.Directory.ChannelHubChannelDirectory|eCommerce.Tax.UnclassifiedTaxSkuLookup",
            await TrongUowAsync(sp => Task.FromResult(string.Join('|',
                ProxyHelper.UnProxy(sp.GetRequiredService<IOrderReportReader>()).GetType().FullName,
                ProxyHelper.UnProxy(sp.GetRequiredService<IChannelDirectory>()).GetType().FullName,
                ProxyHelper.UnProxy(sp.GetRequiredService<IUnclassifiedTaxSkuLookup>()).GetType().FullName))));

    [Fact]
    public async Task REP003_L6_su_kien__dong_dau_theo_CreationTime__khong_theo_gio_nghiep_vu()
    {
        var w = MocUtc(2016, 3, 10);
        var huy = await GieoDonAsync(w.AddHours(1), Huy);
        await DatGioDongAsync(huy, "Fulfillment", 14, w.AddHours(2), w.AddHours(2));
        await DatGioDongAsync(huy, "Closure", 5, w.AddDays(2), w.AddHours(-20)); // ghi sau, giờ sớm hơn
        var tra = await GieoDonAsync(w.AddHours(3), Tra);
        await DatGioDongAsync(tra, "Closure", 1, w.AddHours(4), w.AddHours(4));
        await DatGioDongAsync(tra, "Closure", 2, w.AddHours(4), w.AddHours(4));
        await DatGioDongAsync(tra, "Closure", 4, w.AddHours(5), w.AddHours(4.5));

        var kq = await SuKienAsync(w.AddDays(-5), w.AddDays(5));

        Assert.Equal(
            [
                (huy, OrderCountKind.Created, w.AddHours(1), w.AddHours(1)),
                (huy, OrderCountKind.Cancelled, w.AddHours(2), w.AddHours(2)),
                (tra, OrderCountKind.Created, w.AddHours(3), w.AddHours(3)),
                (tra, OrderCountKind.Returned, w.AddHours(4.5), w.AddHours(5)),
            ],
            kq.Select(x => (x.OrderId, x.Kind, x.OccurredAtUtc, x.RecordedAtUtc)));
        Assert.All(kq, x => Assert.Equal("shopee", x.ChannelCode));
        Assert.All(kq, x => Assert.NotNull(x.ChannelShopId));
        // Cửa sổ chỉ chạm dòng thứ hai (giờ nghiệp vụ hôm trước, hoặc giờ ghi hai ngày sau): không có sự kiện.
        Assert.Empty(await SuKienAsync(w.AddDays(-1), w));
        Assert.Empty(await SuKienAsync(w.AddDays(2), w.AddDays(3)));
    }

    [Fact]
    public async Task REP003_L6_su_kien__keyset_cung_moc__khong_sot_khong_lap()
    {
        var w = MocUtc(2016, 6, 10);
        foreach (var i in Enumerable.Range(0, 4))
        {
            var huy = i % 2 == 0;
            var don = await GieoDonAsync(w, huy ? Huy : Tra);
            await DocAsync("""update "OrdStatusHistory" set "CreationTime" = $2, "OccurredAtUtc" = $2 where "OrderId" = $1""", don, w);
        }

        var motTrang = await SuKienAsync(w, w.AddDays(1));
        Assert.Equal(8, motTrang.Count);

        foreach (var co in new[] { 1, 3 })
        {
            var nhieuTrang = await SuKienAsync(w, w.AddDays(1), co);
            Assert.Equal(motTrang.Select(x => (x.OrderId, x.Kind)), nhieuTrang.Select(x => (x.OrderId, x.Kind)));
        }
    }

    [Fact]
    public async Task REP003_L6_don_theo_id__doi_soat__thieu_lich_su__va_loc_tenant()
    {
        var w = MocUtc(2016, 9, 10);
        var a = await GieoDonAsync(w, d =>
        {
            d.SetTotals(0m, 30_000m);
            d.ChannelFeeAmount = 5_000m;
            d.ChuyenDoiSoat(ReconciliationStatus.Matched, StatusActorType.Reconciliation, null, "X");
        });
        await DocAsync("""update "OrdStatusHistory" set "CreationTime" = $2 where "OrderId" = $1""", a, w.AddDays(3));
        var huy = await GieoDonAsync(w.AddHours(1), Huy);
        var tra = await GieoDonAsync(w.AddHours(2), Tra);

        var doc = Assert.Single(await CongDonAsync(c => c.GetByIdsAsync([a, Guid.NewGuid()])));
        Assert.Equal(
            (a, "shopee", "VND", 30_000m, (decimal?)5_000m, (decimal?)null, (decimal?)null, ReconciliationStatus.Matched),
            (doc.OrderId, doc.ChannelCode, doc.Currency, doc.ShippingTotal, doc.ChannelFeeAmount, doc.ShippingFeeActual, doc.CodAmount,
                doc.ReconciliationStatus));

        Assert.Equal([a], await CongDonAsync(c => c.GetReconciliationChangedOrderIdsAsync(w.AddDays(3), w.AddDays(4))));
        Assert.Empty(await CongDonAsync(c => c.GetReconciliationChangedOrderIdsAsync(w, w.AddDays(3))));

        Assert.Equal(0, await CongDonAsync(c => c.CountEndedWithoutHistoryAsync(w, w.AddDays(1))));
        await DocAsync("""delete from "OrdStatusHistory" where "OrderId" in ($1, $2)""", huy, tra);
        Assert.Equal(2, await CongDonAsync(c => c.CountEndedWithoutHistoryAsync(w, w.AddDays(1))));

        await TrongUowAsync(async sp =>
        {
            using (sp.GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
            {
                var cong = sp.GetRequiredService<IOrderReportReader>();
                Assert.Empty(await cong.GetByIdsAsync([a]));
                Assert.Empty((await cong.GetCountEventsAsync(new GetOrderCountEventsInput { FromUtc = w, ToUtc = w.AddDays(9) })).Items);
                Assert.Equal(0, await cong.CountEndedWithoutHistoryAsync(w, w.AddDays(1)));
            }

            return true;
        });
    }

    /// <summary>Hai tenant cùng có dữ liệu trong CÙNG cửa sổ: mỗi phương thức chỉ thấy phần của tenant đang đứng.</summary>
    [Fact]
    public async Task REP003_L6_hai_tenant__moi_phuong_thuc_chi_thay_cua_minh()
    {
        var w = MocUtc(2018, 3, 10);
        var tenantB = Guid.NewGuid();

        // Tạo cả hai phiếu khi còn ở host (số phiếu và chứng từ kho cấp theo số đang có), rồi mới chuyển bộ B sang tenant B.
        var phieuA = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieuA.PhieuId, Hoan(1, 10_000m, "UNC-A")));
        _giuPhieuCu = true;
        var phieuB = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(phieuB.PhieuId, Hoan(1, 20_000m, "UNC-B")));

        async Task<(Guid DoiSoat, Guid ThieuLichSu)> BoDonAsync()
        {
            var doiSoat = await GieoDonAsync(w.AddHours(1), d => d.ChuyenDoiSoat(ReconciliationStatus.Matched, StatusActorType.Reconciliation, null, "X"));
            await DocAsync("""update "OrdStatusHistory" set "CreationTime" = $2 where "OrderId" = $1""", doiSoat, w.AddHours(2));
            var thieu = await GieoDonAsync(w.AddHours(3), Huy);
            await DocAsync("""delete from "OrdStatusHistory" where "OrderId" = $1""", thieu);
            return (doiSoat, thieu);
        }

        var a = await BoDonAsync();
        var b = await BoDonAsync();

        foreach (var phieu in new[] { phieuA, phieuB })
        {
            await DatGioDonAsync(phieu.DonId, w);
            await DocAsync("""update "OrdRefunds" set "OccurredAtUtc" = $2, "CreationTime" = $2 where "ReturnId" = $1""", phieu.PhieuId, w.AddHours(4));
        }

        var shopA = Guid.NewGuid();
        await DocAsync("""update "OrdOrders" set "ChannelShopId" = $2 where "Id" = $1""", phieuA.DonId, shopA);

        foreach (var don in new[] { phieuB.DonId, b.DoiSoat, b.ThieuLichSu })
        {
            await DocAsync("""update "OrdOrders" set "TenantId" = $2 where "Id" = $1""", don, tenantB);
            await DocAsync("""update "OrdStatusHistory" set "TenantId" = $2 where "OrderId" = $1""", don, tenantB);
        }

        await DocAsync("""update "OrdReturns" set "TenantId" = $2 where "Id" = $1""", phieuB.PhieuId, tenantB);
        await DocAsync("""update "OrdReturnHistory" set "TenantId" = $2 where "ReturnId" = $1""", phieuB.PhieuId, tenantB);
        await DocAsync("""update "OrdRefunds" set "TenantId" = $2 where "ReturnId" = $1""", phieuB.PhieuId, tenantB);

        var moiDon = new[] { phieuA.DonId, a.DoiSoat, a.ThieuLichSu, phieuB.DonId, b.DoiSoat, b.ThieuLichSu };

        async Task KiemAsync(Guid? tenant, Guid[] cua, Guid doiSoat, Guid donPhieu, decimal soHoan, Guid? shop)
        {
            await TrongUowAsync(async sp =>
            {
                using (sp.GetRequiredService<ICurrentTenant>().Change(tenant))
                {
                    var cong = sp.GetRequiredService<IOrderReportReader>();
                    Assert.Equal(cua.Order(), (await cong.GetByIdsAsync(moiDon)).Select(x => x.OrderId).Order());
                    var su = await cong.GetCountEventsAsync(new GetOrderCountEventsInput { FromUtc = w, ToUtc = w.AddDays(1) });
                    Assert.Equal(cua.Order(), su.Items.Select(x => x.OrderId).Order());
                    Assert.All(su.Items, x => Assert.Equal(OrderCountKind.Created, x.Kind));
                    Assert.Equal([doiSoat], await cong.GetReconciliationChangedOrderIdsAsync(w, w.AddDays(1)));
                    Assert.Equal(1, await cong.CountEndedWithoutHistoryAsync(w, w.AddDays(1)));
                    var hoan = Assert.Single(await cong.GetRefundsAsync(w, w.AddDays(1)));
                    Assert.Equal((soHoan, donPhieu, shop), (hoan.Amount, hoan.OrderId, hoan.ChannelShopId));
                }

                return true;
            });
        }

        await KiemAsync(null, [phieuA.DonId, a.DoiSoat, a.ThieuLichSu], a.DoiSoat, phieuA.DonId, 10_000m, shopA);
        await KiemAsync(tenantB, [phieuB.DonId, b.DoiSoat, b.ThieuLichSu], b.DoiSoat, phieuB.DonId, 20_000m, null);
    }

    /// <summary>`D-729` ⑥ (iv) và "xoá dòng lịch sử ⇒ hai mốc trống, tìm thấy từ ngày gửi lệnh".</summary>
    [Fact]
    public async Task REP003_L6_hoan_qua_cong__mot_phan_tu_choi_hoan_not__roi_mat_dong_lich_su()
    {
        var w = MocUtc(2017, 3, 10);
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using (await BatCongAsync())
        {
            await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(1, 50_000m)));
            ha.CongHoan.Dat(CongTra(daHoan: false, "94"));
            await Assert.ThrowsAsync<Volo.Abp.BusinessException>(() => GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(2, 150_000m))));
            ha.CongHoan.Dat(CongTra(daHoan: true, "00", "VNP-" + Guid.NewGuid().ToString("N")[..12]));
            await GoiAsync(s => s.HoanQuaCongAsync(p.PhieuId, QuaCong(3, 150_000m)));
        }

        // (gửi lệnh, có kết quả) theo ngày sau w. Ngày gửi của lần 3 (w+4) CỐ Ý không chứa dòng kết quả nào: sau khi mất dòng lịch sử,
        // chỉ nhánh "phiếu có lần hoàn GỬI trong khoảng" tìm ra được. Trạng thái dòng: 1 = Pending (một phần), 4 = Failed, 3 = Succeeded.
        foreach (var (lan, trangThai, gui, ketQua) in new[] { (1, 1, 0, 1), (2, 4, 2, 2), (3, 3, 4, 5) })
        {
            await DocAsync("""update "OrdRefunds" set "OccurredAtUtc" = $3, "CreationTime" = $3 where "ReturnId" = $1 and "AttemptNo" = $2""",
                p.PhieuId, lan, w.AddDays(gui).AddHours(1));
            Assert.Equal(1L, await DocAsync("""
                with sua as (update "OrdReturnHistory" set "OccurredAtUtc" = $3, "CreationTime" = $4
                             where "ReturnId" = $1 and "ReasonCode" = 'KET_QUA_CONG' and "ToStatus" = $2 returning 1)
                select count(*) from sua
                """, p.PhieuId, trangThai, w.AddDays(ketQua).AddHours(2), w.AddDays(ketQua).AddHours(3)));
        }

        Task<IReadOnlyList<OrderRefundReportDto>> NgayAsync(int i) => CongDonAsync(c => c.GetRefundsAsync(w.AddDays(i), w.AddDays(i + 1)));
        static IEnumerable<(decimal, DateTime?, DateTime?)> Gon(IEnumerable<OrderRefundReportDto> ds)
            => ds.Select(x => (x.Amount, x.OccurredAtUtc, x.RecordedAtUtc)).OrderBy(x => x.Amount);

        Assert.Empty(await NgayAsync(0));
        Assert.Equal([(50_000m, w.AddDays(1).AddHours(2), w.AddDays(1).AddHours(3))], Gon(await NgayAsync(1)));
        Assert.Empty(await NgayAsync(2)); // lần bị từ chối không phải khoản hoàn
        Assert.Empty(await NgayAsync(4)); // ngày gửi lệnh không bao giờ là mốc
        var cuoi = Assert.Single(await NgayAsync(5));
        Assert.Equal((150_000m, p.PhieuId, p.DonId, "web", "VND"), (cuoi.Amount, cuoi.ReturnId, cuoi.OrderId, cuoi.ChannelCode, cuoi.Currency));
        Assert.Equal((w.AddDays(5).AddHours(2), w.AddDays(5).AddHours(3)), (cuoi.OccurredAtUtc, cuoi.RecordedAtUtc));

        await DocAsync("""delete from "OrdReturnHistory" where "ReturnId" = $1 and "ReasonCode" = 'KET_QUA_CONG' and "ToStatus" = 3""",
            p.PhieuId);

        // Cả phiếu mất mốc, và được trả dù khoảng nào.
        Assert.Equal([(50_000m, null, null), (150_000m, null, null)], Gon(await NgayAsync(4)));
        Assert.Empty(await NgayAsync(5));
    }

    [Fact]
    public async Task REP003_L6_hoan_tay__moc_cua_chinh_dong_hoan()
    {
        var w = MocUtc(2017, 6, 10);
        var p = await GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await GoiAsync(s => s.GhiNhanHoanTienAsync(p.PhieuId, Hoan(1, 200_000m, "UNC-R6")));
        await DocAsync("""update "OrdRefunds" set "OccurredAtUtc" = $2, "CreationTime" = $3 where "ReturnId" = $1""",
            p.PhieuId, w.AddHours(1), w.AddDays(2).AddHours(1));

        foreach (var ngay in new[] { 0, 2 }) // theo ngày gốc HOẶC theo mốc hệ thống
        {
            var x = Assert.Single(await CongDonAsync(c => c.GetRefundsAsync(w.AddDays(ngay), w.AddDays(ngay + 1))));
            Assert.Equal((200_000m, w.AddHours(1), w.AddDays(2).AddHours(1)), (x.Amount, x.OccurredAtUtc, x.RecordedAtUtc));
        }

        Assert.Empty(await CongDonAsync(c => c.GetRefundsAsync(w.AddDays(1), w.AddDays(2))));
    }

    [Fact]
    public async Task REP003_L6_danh_muc_kenh_va_thue_chay_duoc_tren_PostgreSQL()
    {
        var shopId = Guid.NewGuid();
        var sku = "R6T-" + shopId.ToString("N")[..10];
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<ChannelShop, Guid>>()
                .InsertAsync(new ChannelShop(shopId, "shopee", "R6-" + shopId.ToString("N"), "Shop R6"), autoSave: true);
            var sanPham = new Product(Guid.NewGuid(), sku, "Hàng R6");
            var coPhanLoai = sanPham.AddVariant(Guid.NewGuid(), sku + "-A", 1m);
            sanPham.AddVariant(Guid.NewGuid(), sku + "-B", 1m);
            await sp.GetRequiredService<IRepository<Product, Guid>>().InsertAsync(sanPham, autoSave: true);
            var phanLoai = new TaxClassification(
                Guid.NewGuid(), TaxClassificationTargetType.Sku, coPhanLoai.Id, "VAT10", false, new DateOnly(2026, 1, 1));
            phanLoai.Approve(Guid.NewGuid(), DateTime.UtcNow);
            await sp.GetRequiredService<IRepository<TaxClassification, Guid>>().InsertAsync(phanLoai, autoSave: true);
            return true;
        });

        await TrongUowAsync(async sp =>
        {
            var danhMuc = sp.GetRequiredService<IChannelDirectory>();
            Assert.Contains(await danhMuc.GetChannelsAsync(), x => x is { Code: "shopee", Type: ChannelType.Marketplace });
            Assert.Equal("Shop R6", Assert.Single(await danhMuc.GetShopsAsync([shopId])).ShopName);
            using (sp.GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
            {
                Assert.Empty(await danhMuc.GetShopsAsync([shopId]));
            }

            var chua = await sp.GetRequiredService<IUnclassifiedTaxSkuLookup>()
                .GetUnclassifiedAsync([sku + "-A", sku + "-B", sku + "-C"], new DateOnly(2026, 11, 1));
            Assert.Equal([sku + "-B", sku + "-C"], chua.Order(StringComparer.Ordinal));
            using (sp.GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
            {
                // Phân loại và biến thể của tenant khác không được dùng.
                var khac = await sp.GetRequiredService<IUnclassifiedTaxSkuLookup>()
                    .GetUnclassifiedAsync([sku + "-A", sku + "-B"], new DateOnly(2026, 11, 1));
                Assert.Equal([sku + "-A", sku + "-B"], khac.Order(StringComparer.Ordinal));
            }

            return true;
        });
    }
}

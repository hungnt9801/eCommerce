using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Permissions;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` (`WP-32` lát 2e) — `GetGrossMarginAsync`, `GetDataQualityAsync` trên repo giả, và quyền của hai route (`D-568`).
/// Quyền thật qua HTTP và câu `GroupBy` trên PostgreSQL: `ReportingCongKyChotHostTests.LaiGopDoc`.
/// </summary>
public class LaiGopDocAppServiceTests
{
    private static readonly DateTime Luc = new(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly D = new(2026, 12, 1);
    private static readonly DateOnly E = new(2026, 12, 2);
    private static readonly DateOnly F = new(2026, 12, 3);

    private sealed record Sp(
        string Ma, decimal ThanhTien, decimal? GiaVon, decimal SoLuong = 1m, decimal? Vat = null, decimal TienVat = 0m);

    private sealed class KyGia : ICongKyChot
    {
        public List<KyDaChot> Ky { get; } = [];

        public Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<KyDaChot>>(Ky);

        // Đường đọc không giành khoá nào (`REP-002-arch` §6.4).
        public Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeChotAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeGhiDonHangAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeDoiChieuAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public KyGia Ky { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        private readonly ReportAppService _doc;

        public Bo()
        {
            _doc = new ReportAppService(
                Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(), new RepoBaoCaoGia<RptWatermark>(), new RepoBaoCaoGia<Order>(),
                new RepoBaoCaoGia<OrderLine>(), tongHop: null!, Options.Create(new ReportingOptions()))
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddSingleton<IClock>(new DongHoBaoCaoGia(Luc))
                        .AddSingleton<ICongKyChot>(Ky)
                        .AddSingleton<IUnitOfWorkManager>(Uow)
                        .AddSingleton<IRepository<RptFactSalesLine, Guid>>(Fact)
                        .AddSingleton<IAsyncQueryableExecuter>(new AsyncQueryableExecuter([]))
                        .BuildServiceProvider())
            };
        }

        /// <summary>Một chứng từ của ngày, gộp bằng đúng hàm của job.</summary>
        public void Gieo(DateOnly ngay, NguonBaoCao nguon, params Sp[] dong) => Gieo(ngay, nguon, 0m, null, null, false, dong);

        public void Gieo(
            DateOnly ngay, NguonBaoCao nguon, decimal chietKhau, decimal? phiSan, decimal? phiShip, bool laDonSan, params Sp[] dong)
        {
            var chungTu = new ChungTuBanHangNguon(
                nguon, Guid.NewGuid(), "CT", ngay, Luc, null, null, null, chietKhau, phiSan, phiShip, laDonSan);
            var nguonDong = dong
                .Select(x => new DongBanHangNguon(
                    Guid.NewGuid(), chungTu.ChungTuId, x.Ma, null, x.SoLuong, x.ThanhTien, 0m, x.ThanhTien, x.Vat, x.TienVat))
                .ToList();
            var kq = TongHopDoanhThu.TinhNgay([chungTu], nguonDong);
            var moi = kq.TongHop.Single();
            var cu = Agg.TatCa.SingleOrDefault(x => x.BusinessDate == ngay && x.Nguon == nguon);

            if (cu is not null)
            {
                // Một ô một bản ghi: cộng chứng từ mới vào ô đã có.
                moi = moi with
                {
                    SoChungTu = moi.SoChungTu + cu.DocumentCount,
                    DoanhThu = moi.DoanhThu + cu.Revenue,
                    ChietKhauChungTu = moi.ChietKhauChungTu + cu.DocumentDiscountTotal,
                    PhiSan = moi.PhiSan + cu.ChannelFeeAmount!.Value,
                    PhiShipThucTe = moi.PhiShipThucTe + cu.ShippingFeeActualAmount!.Value,
                    SoDonCoPhiSan = moi.SoDonCoPhiSan + cu.SettlementPendingCount!.Value,
                    SoDonThieuPhiShip = moi.SoDonThieuPhiShip + cu.ShippingFeeMissingCount!.Value,
                    SoDonThieuPhiSan = moi.SoDonThieuPhiSan + cu.ChannelFeeMissingCount!.Value
                };
                Agg.DeleteAsync(x => x.Id == cu.Id).Wait();
            }

            Agg.Them(RptAggDailySales.TuTongHop(Guid.NewGuid(), moi, Luc));

            var giaVon = dong.Select(x => x.GiaVon).ToList();

            foreach (var (suKien, gia) in kq.Dong.Zip(giaVon))
            {
                Fact.Them(RptFactSalesLine.TuSuKien(Guid.NewGuid(), suKien with { DonGiaVon = gia }));
            }
        }

        /// <summary>Ô tổng hợp trước khi có cột phí: năm cột phí trống, fact mang `CostMissing` mặc định.</summary>
        public void GieoOCu(DateOnly ngay, NguonBaoCao nguon, params Sp[] dong)
        {
            Gieo(ngay, nguon, dong);
            var o = Agg.TatCa.Single(x => x.BusinessDate == ngay && x.Nguon == nguon);

            foreach (var ten in new[]
                     {
                         nameof(RptAggDailySales.ChannelFeeAmount), nameof(RptAggDailySales.ShippingFeeActualAmount),
                         nameof(RptAggDailySales.SettlementPendingCount), nameof(RptAggDailySales.ShippingFeeMissingCount),
                         nameof(RptAggDailySales.ChannelFeeMissingCount)
                     })
            {
                typeof(RptAggDailySales).GetProperty(ten)!.SetValue(o, null);
            }
        }

        public Task<BaoCaoDoanhThuDto> DoanhThuAsync(DateOnly tu, DateOnly den, bool theoThang)
            => _doc.GetDoanhThuAsync(new DoanhThuInput { TuNgay = tu, DenNgay = den, TheoThang = theoThang });

        public Task<GrossMarginReportDto> LaiGopAsync(
            DateOnly? tu = null, DateOnly? den = null, string? sku = null, bool batBuoc = false, NguonBaoCao? nguon = null,
            bool theoThang = false, int skip = 0, int max = 100)
            => _doc.GetGrossMarginAsync(new GrossMarginInput
            {
                TuNgay = tu ?? D,
                DenNgay = den ?? F,
                Sku = sku,
                BatBuocCoGiaVon = batBuoc,
                Nguon = nguon,
                TheoThang = theoThang,
                SkipCount = skip,
                MaxResultCount = max
            });

        public Task<DataQualityReportDto> ChatLuongAsync(DateOnly? tu = null, DateOnly? den = null)
            => _doc.GetDataQualityAsync(new DataQualityInput { TuNgay = tu ?? D, DenNgay = den ?? F });
    }

    /// <summary>
    /// BR-REP-002-003, `REP-002-b-review` #1: các câu đọc chung một ảnh dữ liệu, trong UoW riêng không giữ khoá (cổng khoá của
    /// `KyGia` ném).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Doc_chung_mot_anh__mot_UoW_rieng_RepeatableRead_da_hoan_tat(bool chatLuong)
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 60_000m, 30_000m));

        if (chatLuong)
        {
            await bo.ChatLuongAsync();
        }
        else
        {
            await bo.LaiGopAsync();
        }

        Assert.Equal((true, true), Assert.Single(bo.Uow.LanBegin));
        var uow = Assert.Single(bo.Uow.Uows);
        Assert.Equal((IsolationLevel.RepeatableRead, true), (uow.Options.IsolationLevel!.Value, uow.IsCompleted));
    }

    // ═════════════════════════ happy, dữ liệu sai (K-06) ═════════════════════════

    [Fact]
    public async Task TC68_TC70_happy__tong_ky__diem_ngay__hang_SKU__cau_noi()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, 4_000m, 5_000m, 15_000m, true, new Sp("A", 60_000m, 30_000m), new Sp("B", 40_000m, 30_000m));

        var kq = await bo.LaiGopAsync();

        Assert.Equal((D, F, true), (kq.TuNgay, kq.DenNgay, kq.DaTongHop));
        Assert.Equal(
            (96_000m, 4_000m, 60_000m, 5_000m, 15_000m, 16_000m),
            (kq.RevenueNet, kq.DocumentDiscountTotal, kq.CostAmount!.Value, kq.ChannelFeeAmount!.Value,
                kq.ShippingFeeActualAmount!.Value, kq.GrossProfitAmount!.Value));
        Assert.Equal(16_000m / 96_000m, kq.GrossMarginPercent);
        Assert.Equal((true, false, 1), (kq.SettlementPending, kq.CostMissing, kq.OrderDocumentCount));

        Assert.Equal(["2026-12-01", "2026-12-02", "2026-12-03"], kq.Diem.Select(x => x.Nhan));
        Assert.Equal((96_000m, 16_000m), (kq.Diem[0].RevenueNet, kq.Diem[0].GrossProfitAmount!.Value));
        Assert.Equal((0m, 0m), (kq.Diem[1].RevenueNet, kq.Diem[1].GrossProfitAmount!.Value));

        Assert.Equal(["A", "B"], kq.HangSku.Select(x => x.Sku));
        Assert.Equal(2, kq.TongSoSku);
        Assert.All(kq.HangSku, x =>
        {
            Assert.Null(x.GrossProfitAmount);
            Assert.True(x.OrderLevelFeesNotAllocated);
        });
        Assert.Equal(
            (40_000m, 4_000m, 5_000m, 15_000m, 16_000m),
            (kq.CauNoi!.TongLineGrossMarginAmount, kq.CauNoi.DocumentDiscountTotal, kq.CauNoi.ChannelFeeAmount,
                kq.CauNoi.ShippingFeeActualAmount, kq.CauNoi.GrossProfitAmount));
    }

    [Fact]
    public async Task Loc_nguon__ca_o_lan_dong_deu_loc()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, new Sp("A", 60_000m, null));
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("B", 40_000m, 10_000m));

        var kq = await bo.LaiGopAsync(nguon: NguonBaoCao.BanLe);

        Assert.Equal((40_000m, false, 30_000m), (kq.RevenueNet, kq.CostMissing, kq.GrossProfitAmount!.Value));
        Assert.Equal(["B"], kq.HangSku.Select(x => x.Sku));
    }

    [Fact]
    public async Task TheoThang__moi_thang_mot_diem__cong_cac_ngay_cua_thang()
    {
        var bo = new Bo();
        bo.Gieo(new DateOnly(2026, 11, 30), NguonBaoCao.BanLe, new Sp("A", 10_000m, 1_000m));
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 20_000m, 2_000m));
        bo.Gieo(E, NguonBaoCao.BanLe, new Sp("A", 30_000m, 3_000m));

        var kq = await bo.LaiGopAsync(new DateOnly(2026, 11, 30), F, theoThang: true);

        Assert.Equal(["2026-11", "2026-12"], kq.Diem.Select(x => x.Nhan));
        Assert.Equal([9_000m, 45_000m], kq.Diem.Select(x => x.GrossProfitAmount!.Value));
        Assert.Equal(54_000m, kq.GrossProfitAmount);
    }

    /// <summary>`TC-04`, `BR-REP-002-004`: điểm tháng của báo cáo doanh thu = tổng các điểm ngày của tháng đó, ở mọi cột.</summary>
    [Fact]
    public async Task TC04_doanh_thu_diem_thang_bang_tong_cac_diem_ngay_cua_thang()
    {
        var bo = new Bo();
        bo.Gieo(new DateOnly(2026, 11, 30), NguonBaoCao.BanLe, new Sp("A", 10_000m, 1_000m, TienVat: 800m));
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 20_000m, 2_000m, TienVat: 1_600m));
        bo.Gieo(D, NguonBaoCao.DonHang, new Sp("B", 5_000m, 500m, TienVat: 400m));
        bo.Gieo(E, NguonBaoCao.DonHang, new Sp("B", 30_000m, 3_000m, TienVat: 2_400m));

        var ngay = await bo.DoanhThuAsync(new DateOnly(2026, 11, 30), F, theoThang: false);
        var thang = await bo.DoanhThuAsync(new DateOnly(2026, 11, 30), F, theoThang: true);

        Assert.Equal(["2026-11", "2026-12"], thang.Diem.Select(x => x.Nhan));
        Assert.All(thang.Diem, m =>
        {
            var cacNgay = ngay.Diem.Where(x => x.Nhan.StartsWith(m.Nhan, StringComparison.Ordinal)).ToList();

            Assert.Equal(
                (cacNgay.Sum(x => x.DoanhThuBanLe), cacNgay.Sum(x => x.DoanhThuDonHang), cacNgay.Sum(x => x.TongDoanhThu),
                    cacNgay.Sum(x => x.TienVat), cacNgay.Sum(x => x.SoChungTu)),
                (m.DoanhThuBanLe, m.DoanhThuDonHang, m.TongDoanhThu, m.TienVat, m.SoChungTu));
        });
        Assert.Equal([10_000m, 55_000m], thang.Diem.Select(x => x.TongDoanhThu));
        Assert.Equal([800m, 4_400m], thang.Diem.Select(x => x.TienVat));
        Assert.Equal(ngay.TongDoanhThu, thang.TongDoanhThu);
    }

    [Theory]
    [InlineData("2026-12-05", "2026-12-01", "eCommerce:Reports:0002")]
    [InlineData("2025-01-01", "2026-12-01", "eCommerce:Reports:0003")]
    public async Task Khoang_ngay_sai__nem_nhu_bao_cao_doanh_thu__ca_hai_method(string tu, string den, string ma)
    {
        var bo = new Bo();

        Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(
            () => bo.LaiGopAsync(DateOnly.Parse(tu), DateOnly.Parse(den)))).Code);
        Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(
            () => bo.ChatLuongAsync(DateOnly.Parse(tu), DateOnly.Parse(den)))).Code);
    }

    /// <summary>D-714 ⑥ (iv).</summary>
    [Fact]
    public async Task D714_iv_khoang_khong_co_o_nao__DaTongHop_false__du_khoang_khac_co_so()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 10_000m, 1_000m));

        var kq = await bo.LaiGopAsync(E, F);

        Assert.False(kq.DaTongHop);
        Assert.Equal((0m, 0, 2), (kq.RevenueNet, kq.TongSoSku, kq.Diem.Count));
        Assert.Empty(kq.HangSku);
        Assert.True((await bo.LaiGopAsync(D, D)).DaTongHop);
    }

    // ═════════════════════════ cờ lan lên kỳ và điểm ═════════════════════════

    [Fact]
    public async Task TC16_TC22_TC73_dong_thieu_gia_von__ky_va_diem_cua_ngay_do_CostMissing__GrossProfit_null()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 10_000m, 1_000m));
        bo.Gieo(E, NguonBaoCao.BanLe, new Sp("B", 20_000m, null));

        var kq = await bo.LaiGopAsync(D, E);

        Assert.Equal((true, null, null, 30_000m), (kq.CostMissing, kq.GrossProfitAmount, kq.CostAmount, kq.RevenueNet));
        Assert.Null(kq.CauNoi);
        Assert.Equal((false, 9_000m), (kq.Diem[0].CostMissing, kq.Diem[0].GrossProfitAmount!.Value));
        Assert.Equal((true, null), (kq.Diem[1].CostMissing, kq.Diem[1].GrossProfitAmount));
    }

    [Fact]
    public async Task TC40_JSON_tra_co_SettlementPending_va_phi_du_kien__khong_tra_0()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, 0m, 20_000m, 0m, true, new Sp("A", 100_000m, 60_000m));

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(await bo.LaiGopAsync(), new JsonSerializerOptions(JsonSerializerDefaults.Web)));

        Assert.True(json.RootElement.GetProperty("settlementPending").GetBoolean());
        Assert.Equal(20_000m, json.RootElement.GetProperty("channelFeeAmount").GetDecimal());
        Assert.Equal(20_000m, json.RootElement.GetProperty("grossProfitAmount").GetDecimal());
    }

    [Fact]
    public async Task TC79_D_ky_chot__E_ky_mo__F_thieu_gia_that__ba_co__chat_luong_du_lieu_chi_dem_F()
    {
        var bo = new Bo();
        bo.GieoOCu(D, NguonBaoCao.DonHang, new Sp("SKU-D", 100_000m, null));
        bo.GieoOCu(E, NguonBaoCao.DonHang, new Sp("SKU-E", 50_000m, null));
        bo.Gieo(F, NguonBaoCao.DonHang, new Sp("SKU-F", 30_000m, null));
        bo.Ky.Ky.Add(new KyDaChot(Guid.NewGuid(), D, D, Luc));

        var chiD = await bo.LaiGopAsync(D, D);
        Assert.Equal(
            (true, false, false), (chiD.ReadModelBeforeGrossMargin, chiD.FeesNotAggregated, chiD.CostMissing));
        Assert.Equal((null, null, 100_000m), (chiD.GrossProfitAmount, chiD.CostAmount, chiD.RevenueNet));
        Assert.Equal((null, null, false),
            (chiD.HangSku.Single().CostAmount, chiD.HangSku.Single().LineGrossMarginAmount, chiD.HangSku.Single().CostMissing));
        Assert.Null(chiD.CauNoi);

        var ca3 = await bo.LaiGopAsync(D, F);
        Assert.Equal((true, true, true), (ca3.ReadModelBeforeGrossMargin, ca3.FeesNotAggregated, ca3.CostMissing));
        Assert.Equal(180_000m, ca3.RevenueNet);
        Assert.Equal([true, false, false], ca3.Diem.Select(x => x.ReadModelBeforeGrossMargin));
        Assert.Equal([false, true, false], ca3.Diem.Select(x => x.FeesNotAggregated));
        Assert.Equal([false, false, true], ca3.Diem.Select(x => x.CostMissing));

        Assert.Equal(1, (await bo.ChatLuongAsync(D, F)).CostMissingCount);
    }

    // ═════════════════════════ BatBuocCoGiaVon (D-689, E7) ═════════════════════════

    [Fact]
    public async Task TC86_thieu_gia_von__mac_dinh_tra_so_trong__bat_buoc_thi_nem_0018()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("A", 10_000m, null));

        var kq = await bo.LaiGopAsync();
        Assert.Equal((true, null), (kq.CostMissing, kq.GrossProfitAmount));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.LaiGopAsync(batBuoc: true));
        Assert.Equal("eCommerce:Reports:0018", loi.Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC86_bat_buoc_ma_chi_co_o_phi_NULL__khong_nem(bool daChot)
    {
        var bo = new Bo();
        bo.GieoOCu(D, NguonBaoCao.DonHang, new Sp("A", 10_000m, null));

        if (daChot)
        {
            bo.Ky.Ky.Add(new KyDaChot(Guid.NewGuid(), D, D, Luc));
        }

        var kq = await bo.LaiGopAsync(batBuoc: true);

        Assert.Equal((daChot, !daChot, false), (kq.ReadModelBeforeGrossMargin, kq.FeesNotAggregated, kq.CostMissing));
    }

    // ═════════════════════════ lọc Sku (D-714 ①) ═════════════════════════

    /// <summary>D-714 ⑥ (i). Đỏ nếu `dong` bị lọc theo SKU trước khi tính phạm vi.</summary>
    [Fact]
    public async Task D714_i_loc_SKU_A_khi_B_thieu_gia_von__so_cua_ky_la_cua_moi_SKU__hang_A_du_so__bat_buoc_van_0018()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, 4_000m, 5_000m, 15_000m, true, new Sp("A", 60_000m, 30_000m), new Sp("B", 40_000m, null));

        var khongLoc = await bo.LaiGopAsync();
        var loc = await bo.LaiGopAsync(sku: "  a ");

        Assert.Equal(
            (khongLoc.RevenueNet, khongLoc.DocumentDiscountTotal, khongLoc.ChannelFeeAmount, khongLoc.ShippingFeeActualAmount,
                khongLoc.CostMissing),
            (loc.RevenueNet, loc.DocumentDiscountTotal, loc.ChannelFeeAmount, loc.ShippingFeeActualAmount, loc.CostMissing));
        Assert.Equal((96_000m, true, null), (loc.RevenueNet, loc.CostMissing, loc.CostAmount));
        Assert.True(loc.OrderLevelFeesNotAllocated);
        Assert.Null(loc.GrossProfitAmount);
        Assert.Null(loc.GrossMarginPercent);
        Assert.Null(loc.CauNoi);

        var hang = Assert.Single(loc.HangSku);
        Assert.Equal(("A", false, 30_000m, 30_000m),
            (hang.Sku, hang.CostMissing, hang.CostAmount!.Value, hang.LineGrossMarginAmount!.Value));
        Assert.Equal(1, loc.TongSoSku);

        Assert.Equal("eCommerce:Reports:0018",
            (await Assert.ThrowsAsync<BusinessException>(() => bo.LaiGopAsync(sku: "A", batBuoc: true))).Code);
    }

    [Fact]
    public async Task TC69_loc_SKU_du_gia_von__khong_co_lai_gop_sau_phi__Sku_la_thi_bang_hang_rong()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, 0m, 5_000m, 15_000m, true, new Sp("A", 60_000m, 30_000m), new Sp("B", 40_000m, 30_000m));

        var loc = await bo.LaiGopAsync(sku: "A");

        Assert.Equal((null, true, false), (loc.GrossProfitAmount, loc.OrderLevelFeesNotAllocated, loc.CostMissing));
        Assert.Equal(30_000m, loc.HangSku.Single().LineGrossMarginAmount);
        Assert.Null(loc.HangSku.Single().GrossProfitAmount);

        var la = await bo.LaiGopAsync(sku: "KHONG-CO");
        Assert.Equal((0, 0), (la.HangSku.Count, la.TongSoSku));
    }

    // ═════════════════════════ phân trang (D-689) ═════════════════════════

    [Fact]
    public async Task TC87_doi_trang_khong_doi_tong_va_cau_noi__ghep_trang_du_SKU_dung_thu_tu()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.BanLe,
            new Sp("E", 10_000m, 1m), new Sp("B", 30_000m, 1m), new Sp("A", 20_000m, 1m), new Sp("C", 30_000m, 1m),
            new Sp("D", 50_000m, 1m));

        var tatCa = await bo.LaiGopAsync();
        var ghep = new List<string>();

        for (var skip = 0; skip < 5; skip += 2)
        {
            var trang = await bo.LaiGopAsync(skip: skip, max: 2);
            ghep.AddRange(trang.HangSku.Select(x => x.Sku));

            Assert.Equal((tatCa.RevenueNet, tatCa.CostAmount, tatCa.GrossProfitAmount, 5),
                (trang.RevenueNet, trang.CostAmount, trang.GrossProfitAmount, trang.TongSoSku));
            Assert.Equal(tatCa.CauNoi!.TongLineGrossMarginAmount, trang.CauNoi!.TongLineGrossMarginAmount);
            Assert.Equal(tatCa.CauNoi.GrossProfitAmount, trang.CauNoi.GrossProfitAmount);
        }

        Assert.Equal(["D", "B", "C", "A", "E"], ghep);
        Assert.Equal(139_995m, tatCa.CauNoi!.TongLineGrossMarginAmount);
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(0, 500, true)]
    [InlineData(0, 0, false)]
    [InlineData(0, 501, false)]
    [InlineData(-1, 100, false)]
    public void TC87_bien_phan_trang_cua_dau_vao(int skip, int max, bool hopLe)
    {
        var input = new GrossMarginInput { SkipCount = skip, MaxResultCount = max };

        Assert.Equal(hopLe, Validator.TryValidateObject(input, new ValidationContext(input), [], validateAllProperties: true));
    }

    [Fact]
    public void TC87_TC86_mac_dinh__100_hang__khong_bat_buoc_gia_von()
    {
        var input = new GrossMarginInput();

        Assert.Equal((0, 100, false), (input.SkipCount, input.MaxResultCount, input.BatBuocCoGiaVon));
    }

    // ═════════════════════════ chất lượng dữ liệu ═════════════════════════

    [Fact]
    public async Task TC91_9_chat_luong_du_lieu__chi_cong_o_co_phi__khong_null__dong_thue_trong_chi_dem_DonHang()
    {
        var bo = new Bo();
        bo.Gieo(D, NguonBaoCao.DonHang, 0m, null, null, true, new Sp("A", 10_000m, 1m), new Sp("B", 10_000m, null, Vat: 8m));
        bo.Gieo(D, NguonBaoCao.DonHang, 0m, 2_000m, 1_000m, true, new Sp("C", 10_000m, null));
        bo.Gieo(D, NguonBaoCao.BanLe, new Sp("D", 10_000m, 1m));
        bo.GieoOCu(E, NguonBaoCao.DonHang, new Sp("E", 10_000m, null));

        var kq = await bo.ChatLuongAsync();

        Assert.Equal(
            (2, 3, 1, 1, 1),   // thiếu giá vốn · thiếu thuế (gồm ô cũ) · chờ settlement · thiếu phí ship · thiếu phí sàn
            (kq.CostMissingCount, kq.TaxSnapshotMissingCount, kq.SettlementPendingCount, kq.ShippingFeeMissingCount,
                kq.ChannelFeeMissingCount));

        var laiGop = await bo.LaiGopAsync();
        Assert.Equal((null, null, 2), (laiGop.ShippingFeeMissingCount, laiGop.ChannelFeeMissingCount, laiGop.OrderDocumentCount - 1));
    }

    // ═════════════════════════ quyền và hợp đồng DTO (D-568) ═════════════════════════

    [Theory]
    [InlineData(typeof(ReportAppService))]
    [InlineData(typeof(ReportsController))]
    public void TC52_lai_gop_gan_quyen_hep__data_quality_chi_quyen_doc(Type loai)
    {
        Assert.Equal("eCommerce.Reports", loai.GetCustomAttribute<AuthorizeAttribute>()!.Policy);
        Assert.Equal(
            "eCommerce.Reports.GrossMargin",
            loai.GetMethod("GetGrossMarginAsync")!.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        Assert.Null(loai.GetMethod("GetDataQualityAsync")!.GetCustomAttribute<AuthorizeAttribute>());
        Assert.Null(loai.GetMethod("GetGrossMarginAsync")!.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void TC52_quyen_GrossMargin_la_con_cua_Reports()
    {
        var boiCanh = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(boiCanh);

        var cha = boiCanh.Groups.Values.SelectMany(x => x.Permissions).Single(x => x.Name == "eCommerce.Reports");

        Assert.Contains(cha.Children, x => x.Name == "eCommerce.Reports.GrossMargin");
    }

    [Fact]
    public void TC54_method_chi_can_Reports_khong_tra_truong_gia_von_hay_lai_gop()
    {
        var cam = new Regex("Cost.*Amount|CostUnitAmount|GrossMargin.*|GrossProfit.*");
        var method = new[] { typeof(ReportAppService), typeof(ReportAdminAppService) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy is null or "eCommerce.Reports")
            .ToList();

        // Lưới an toàn: phải thấy data-quality và doanh thu, và không được lẫn action lãi gộp.
        Assert.Contains(method, x => x.Name == "GetDataQualityAsync");
        Assert.Contains(method, x => x.Name == "GetDoanhThuAsync");
        Assert.DoesNotContain(method, x => x.Name == "GetGrossMarginAsync");

        var viPham = method
            .SelectMany(m => TenTruong(m.ReturnType, []).Select(x => $"{m.Name}: {x}"))
            .Where(x => cam.IsMatch(x[(x.IndexOf('.') + 1)..]))
            .ToList();

        Assert.Empty(viPham);
        Assert.Contains(TenTruong(typeof(GrossMarginReportDto), []), x => cam.IsMatch(x));   // phép quét thấy được
    }

    /// <summary>Mọi `Kiểu.Trường` đi được từ kiểu trả về.</summary>
    private static IEnumerable<string> TenTruong(Type loai, HashSet<Type> daQua)
    {
        if (loai.IsArray)
        {
            return TenTruong(loai.GetElementType()!, daQua);
        }

        var con = loai.IsGenericType ? loai.GetGenericArguments().SelectMany(x => TenTruong(x, daQua)).ToList() : [];

        if (loai.Namespace?.StartsWith("eCommerce", StringComparison.Ordinal) != true && !loai.IsGenericType)
        {
            return con;
        }

        if (!daQua.Add(loai))
        {
            return con;
        }

        return con.Concat(loai.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(p => new[] { $"{loai.Name}.{p.Name}" }.Concat(TenTruong(p.PropertyType, daQua))))
            .ToList();
    }
}

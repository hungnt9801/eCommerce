using System.Diagnostics.Metrics;
using eCommerce.ChannelHub.Directory;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §9.1 lát 7b, nửa sau — tính thử gặp lỗi (§5.5), bộ so hiệu suất kênh và L3 (§5.6), `D-751`, `D-729` ⑥.
/// BR-REP-003-008, BR-REP-003-011, BR-REP-003-013.
/// </summary>
public partial class Rep003LanKenhTests
{
    // ═════════════════════════ Bộ dựng ═════════════════════════

    private static BoSoHieuSuatKenh BoSo(Bo bo) => new(bo.DocO(), bo.O, bo.Gop, bo.DongHo, Options.Create(bo.TuyChon));

    private static PhanDoiChieuDemHieuSuatKenh Phan(Bo bo)
        => new(bo.DocTap(), bo.CongDon(), bo.DongHo, bo.Metrics, new Logger<PhanDoiChieuDemHieuSuatKenh>(new NhaMayLog(bo.Log)));

    private static async Task<KetQuaSoNgay> SoAsync(Bo bo, DateOnly ngay)
        => await BoSo(bo).SoNgayAsync(ngay, ngay, await new CongKyChotGia(bo.KyChot).DocKyDaChotAsync());

    /// <summary>Một nhịp L3 của hiệu suất kênh lúc 04:36 ngày <paramref name="homNay"/> (từ 04:30 không chờ làn).</summary>
    private static Task DemAsync(Bo bo, DateOnly homNay, IPhanDoiChieuDem? phan = null, IUnitOfWorkManager? uow = null)
    {
        bo.DongHo.Now = Luc(homNay, 4.6);
        var cong = new CongKyChotGia(bo.KyChot);
        var doiChieu = new DoiChieuBaoCaoService(
            bo.Luot, bo.Lech, cong, new CongDauVanGia(), new SoCaiBaoCaoGia(), Exec, bo.Uow, new TenantBaoCaoGia(), bo.DongHo,
            new GuidBaoCaoGia(), Options.Create(bo.TuyChon), bo.Metrics, new ServiceCollection().AddTransient<IBoSoO>(_ => BoSo(bo)).BuildServiceProvider(),
            NullLogger<DoiChieuBaoCaoService>.Instance);

        return new DoiChieuDem(
                doiChieu, bo.Luot, bo.Moc, cong, uow ?? bo.Uow, bo.Redis, bo.CaiDat, Exec, bo.DongHo, new GuidBaoCaoGia(), bo.Metrics,
                new Logger<DoiChieuDem>(new NhaMayLog(bo.Log)))
            .ChayAsync(phan ?? Phan(bo), null, homNay, Luc(homNay, 5), 7);
    }

    private static List<RepRunLog> LuotL3(Bo bo)
        => bo.Luot.TatCa.Where(x => x.JobName == RepRunLog.TenJob.Reconcile).OrderBy(x => x.StartedAtUtc).ToList();

    private static List<(DateOnly, RepMismatchKind, string)> LechMo(Bo bo)
        => bo.Lech.TatCa.Where(x => x.ResolvedAtUtc is null)
            .Select(x => (x.FactDate, x.MismatchKind, x.FactKey)).OrderBy(x => x.FactDate).ThenBy(x => x.FactKey).ToList();

    private static List<long> NgheMetric(Bo bo, string reason, out MeterListener nghe)
    {
        var do_ = new List<long>();
        nghe = new MeterListener
        {
            InstrumentPublished = (x, l) =>
            {
                if (ReferenceEquals(x, bo.Metrics.ReportingProjectionFailed))
                {
                    l.EnableMeasurementEvents(x);
                }
            }
        };
        nghe.SetMeasurementEventCallback<long>((_, giaTri, the, _) =>
        {
            var nhan = the.ToArray().ToDictionary(t => t.Key, t => t.Value as string);
            if (nhan["reason"] == reason)
            {
                Assert.Equal("hieu-suat-kenh", nhan["projection"]);
                do_.Add(giaTri);
            }
        });
        nghe.Start();
        return do_;
    }

    private static List<string> CanhBaoThieuLichSu(Bo bo)
        => bo.Log.Dong.Where(x => x.Muc == LogLevel.Warning && x.Noi.Contains("thiếu dòng lịch sử", StringComparison.Ordinal))
            .Select(x => x.Noi).ToList();

    // ═════════════════════════ Tính thử gặp lỗi (§5.5) ═════════════════════════

    private static (Bo Bo, Order Giua) BaNgayPhaiGhi()
    {
        var bo = new Bo();
        var don = new[] { H.AddDays(-2), H.AddDays(-1), H }.Select(ngay =>
        {
            var x = bo.TaoDon(Luc(ngay));
            bo.TaoFact(ngay, Luc(H, 11), x);
            return x;
        }).ToList();

        return (bo, don[1]);
    }

    [Fact]
    public async Task Tinh_thu_BusinessException__ngay_truoc_duoc_ghi__luot_MotPhan__metric_1__moc_dung_yen()
    {
        var (bo, giua) = BaNgayPhaiGhi();
        await bo.Don.DeleteAsync(x => x.Id == giua.Id);
        var loi = NgheMetric(bo, "error", out var nghe);
        using var _ = nghe;

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, ReportingErrorCodes.DongMoCoi, H.AddDays(-2), H, (DateOnly?)H.AddDays(-2), 3, 1),
            (luot.Status, luot.LastErrorCode, luot.FromDate, luot.ToDate, luot.CheckpointDate, luot.WindowsTotal, luot.WindowsDone));
        Assert.Equal([H.AddDays(-2)], bo.O.TatCa.Select(x => x.BusinessDate));
        Assert.Equal([1L], loi);
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
    }

    /// <summary>Danh mục kênh hỏng đúng ở lần đọc thứ hai, tức lúc tính thử ngày giữa.</summary>
    private sealed class DanhMucHongLanHai(IChannelDirectory trong) : IChannelDirectory
    {
        private int _lan;

        public Task<IReadOnlyList<ChannelInfoDto>> GetChannelsAsync(CancellationToken ct = default)
            => ++_lan == 2 ? throw new InvalidOperationException("mất kết nối") : trong.GetChannelsAsync(ct);

        public Task<IReadOnlyList<ChannelShopInfoDto>> GetShopsAsync(
            IReadOnlyCollection<Guid> shopIds, CancellationToken ct = default) => trong.GetShopsAsync(shopIds, ct);
    }

    [Fact]
    public async Task Tinh_thu_loi_khong_phai_BusinessException__0_ngay_ghi__mot_dong_Failed_hom_nay()
    {
        var (bo, _) = BaNgayPhaiGhi();
        bo.DanhMucThay = new DanhMucHongLanHai(bo.DanhMuc());

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, H, H), (luot.Status, luot.FromDate, luot.ToDate));
        Assert.Empty(bo.O.TatCa);
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
    }

    // ═════════════════════════ Bộ so ═════════════════════════

    /// <summary>Một ngày H đã có ô, đủ phí sàn và phí ship, nhìn từ ngày H + 1.</summary>
    private static async Task<(Bo Bo, Order Don)> NgayDaGhiAsync()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H));
        Dat(don, "ChannelFeeAmount", 5_000m);
        Dat(don, "ShippingFeeActual", 12_000m);
        bo.TaoFact(H, Luc(H, 11), don);
        await bo.NhipAsync();
        bo.DongHo.Now = Luc(H.AddDays(1), 8);
        return (bo, don);
    }

    [Fact]
    public async Task BoSo_hom_nay__KhongSoDuoc()
    {
        var (bo, _) = await NgayDaGhiAsync();
        bo.DongHo.Now = Luc(H, 23);

        Assert.Equal(TrangThaiSo.KhongSoDuoc, (await SoAsync(bo, H)).TrangThai);
    }

    [Fact]
    public async Task BoSo_o_vua_ghi__khop__du_bon_loai_duoc_kiem()
    {
        var (bo, _) = await NgayDaGhiAsync();

        var kq = await SoAsync(bo, H);

        Assert.Empty(kq.DongLech);
        Assert.Equal(TrangThaiSo.Khop, kq.TrangThai);
        Assert.Equal(
            [RepMismatchKind.DoanhThu, RepMismatchKind.SoChungTu, RepMismatchKind.SoLuong, RepMismatchKind.GiaTri],
            kq.LoaiDaKiem.Order());
    }

    public static TheoryData<string, object, RepMismatchKind, string[]> CotSua => new()
    {
        { "GrossOrders", 3, RepMismatchKind.SoChungTu, ["web:-:GrossOrders"] },
        { "CancelledOrders", 3, RepMismatchKind.SoChungTu, ["web:-:CancelledOrders"] },
        { "ReturnedOrders", 3, RepMismatchKind.SoChungTu, ["web:-:ReturnedOrders"] },
        { "UnitsSold", 9m, RepMismatchKind.SoLuong, ["web:-:UnitsSold"] },
        { "RefundAmount", 5m, RepMismatchKind.GiaTri, ["web:-:RefundAmount"] },
        { "ShippingCollectedAmount", 5m, RepMismatchKind.GiaTri, ["web:-:ShippingCollectedAmount"] },
        { "NetRevenueAmount", 1m, RepMismatchKind.DoanhThu, ["agg:NetRevenueAmount", "web:-:NetRevenueAmount"] },
        { "RevenueOrderCount", 7, RepMismatchKind.SoChungTu, ["agg:RevenueOrderCount", "web:-:RevenueOrderCount"] },
        { "ChannelFeeEstimatedAmount", 1m, RepMismatchKind.GiaTri, ["agg:ChannelFeeEstimatedAmount", "web:-:ChannelFeeEstimatedAmount"] },
        { "ChannelFeeActualAmount", 1m, RepMismatchKind.GiaTri, ["web:-:ChannelFeeActualAmount"] },
        { "ShippingFeeMissingCount", 3, RepMismatchKind.SoChungTu, ["agg:ShippingFeeMissingCount", "web:-:ShippingFeeMissingCount"] },
        { "ChannelFeeMissingCount", 3, RepMismatchKind.SoChungTu, ["agg:ChannelFeeMissingCount", "web:-:ChannelFeeMissingCount"] },
        { "GrossRevenueAmount", 1m, RepMismatchKind.DoanhThu, ["web:-:GrossRevenueAmount"] },
        { "DiscountAmount", 1m, RepMismatchKind.DoanhThu, ["web:-:DiscountAmount"] },
        { "TaxAmount", 7m, RepMismatchKind.GiaTri, ["web:-:TaxAmount"] },
        { "AovAmount", 1m, RepMismatchKind.GiaTri, ["web:-:AovAmount"] },
        { "GrossMargin1Amount", 5m, RepMismatchKind.GiaTri, ["web:-:GrossMargin1Amount"] },
        { "GrossMargin2Amount", 5m, RepMismatchKind.GiaTri, ["web:-:GrossMargin2Amount"] },
        { "CostMissing", false, RepMismatchKind.GiaTri, ["web:-:CostMissing"] },
        { "SettlementPending", true, RepMismatchKind.GiaTri, ["web:-:SettlementPending"] },
    };

    [Theory]
    [MemberData(nameof(CotSua))]
    public async Task BoSo_o_bi_sua__lech_dung_loai_va_khoa(string cot, object giaTri, RepMismatchKind loai, string[] khoa)
    {
        var (bo, _) = await NgayDaGhiAsync();
        Dat(bo.OCua(H)!, cot, giaTri);

        var kq = await SoAsync(bo, H);

        Assert.All(kq.DongLech, x => Assert.Equal((RepProjection.HieuSuatKenh, loai), (x.Projection, x.Kind)));
        Assert.Equal(khoa, kq.DongLech.Select(x => x.FactKey).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Revenue", 1, "agg:NetRevenueAmount")]
    [InlineData("DocumentCount", 9, "agg:RevenueOrderCount")]
    [InlineData("ChannelFeeAmount", 1, "agg:ChannelFeeEstimatedAmount")]
    [InlineData("ShippingFeeActualAmount", 1, "agg:ShippingFeeActualAmount")]
    [InlineData("ShippingFeeMissingCount", 4, "agg:ShippingFeeMissingCount")]
    [InlineData("ChannelFeeMissingCount", 4, "agg:ChannelFeeMissingCount")]
    public async Task BoSo_o_doanh_thu_khac__chi_lech_dong_tong(string cot, int giaTri, string khoa)
    {
        var (bo, _) = await NgayDaGhiAsync();
        var gop = Assert.Single(bo.Gop.TatCa);
        var kieu = typeof(RptAggDailySales).GetProperty(cot)!.PropertyType;
        Dat(gop, cot, kieu == typeof(int) || kieu == typeof(int?) ? giaTri : (object)(decimal)giaTri);

        var lech = Assert.Single((await SoAsync(bo, H)).DongLech);

        Assert.Equal(khoa, lech.FactKey);
    }

    [Fact]
    public async Task BoSo_o_doanh_thu_cu_khong_co_cot_phi__khong_so_phi()
    {
        var (bo, _) = await NgayDaGhiAsync();
        var gop = Assert.Single(bo.Gop.TatCa);
        foreach (var cot in new[] { "ChannelFeeAmount", "ShippingFeeActualAmount", "ShippingFeeMissingCount", "ChannelFeeMissingCount" })
        {
            Dat(gop, cot, null);
        }

        Assert.Empty((await SoAsync(bo, H)).DongLech);
    }

    [Fact]
    public async Task BoSo_thieu_o_kenh__lech_ca_o_lan_tong()
    {
        var (bo, _) = await NgayDaGhiAsync();
        await bo.O.DeleteAsync(x => x.BusinessDate == H);

        var lech = (await SoAsync(bo, H)).DongLech;

        Assert.Contains(lech, x => x.FactKey == "web:-:GrossOrders" && x.ExpectedValue == 1m && x.ActualValue == 0m);
        Assert.Contains(lech, x => x.FactKey == "agg:NetRevenueAmount" && x.ActualValue == 0m);
    }

    /// <summary>TC-57 (`D-726`), `D-747` ⑥: hai cột nhãn đổi sau chốt kỳ không sinh dòng lệch; ô giữ nguyên.</summary>
    [Fact]
    public async Task COD_doi_soat_va_phan_loai_thue_sau_khi_chot_ky__0_lech()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H));
        Dat(don, "CodAmount", 100_000m);
        Dat(don, "ReconciliationStatus", ReconciliationStatus.AwaitingReconcile);
        bo.TaoFact(H, Luc(H, 11), don);
        await bo.NhipAsync();
        Assert.True(bo.OCua(H)!.CodUnreconciled);
        bo.ChotKy(H, H, Luc(H.AddDays(1), 9));

        Dat(don, "ReconciliationStatus", ReconciliationStatus.Matched);
        Dat(bo.OCua(H)!, "UnclassifiedTaxSkuCount", 5);
        bo.DongHo.Now = Luc(H.AddDays(1), 10);

        Assert.Empty((await SoAsync(bo, H)).DongLech);
        Assert.True(bo.OCua(H)!.CodUnreconciled);
    }

    /// <summary>Đơn của khoản hoàn KHÔNG có fact trong ngày, nên `0005` chỉ có thể đến từ đường đọc tiền hoàn (`D-749`, `D-750`).</summary>
    [Theory]
    [InlineData(true, "không đọc được phiếu trả")]
    [InlineData(false, "không đọc được đơn")]
    public async Task BoSo_khoan_hoan_khong_doc_duoc_phieu_hoac_don__nem_0005(bool matPhieu, string lyDo)
    {
        var (bo, _) = await NgayDaGhiAsync();
        var khac = bo.TaoDon(Luc(H.AddDays(-3)));
        bo.HoanTay(khac, 10_000m, Luc(H, 12));
        if (matPhieu)
        {
            await bo.Phieu.DeleteAsync(x => true);
        }
        else
        {
            await bo.Don.DeleteAsync(x => x.Id == khac.Id);
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => SoAsync(bo, H));

        Assert.Equal((ReportingErrorCodes.DongMoCoi, (object)lyDo), (loi.Code, loi.Data["lyDo"]));
    }

    // ═════════════════════════ Kỳ chốt và L3 (bản unit của ca 1, 2 §9.1) ═════════════════════════

    [Fact]
    public async Task Ky_chot_1__su_kien_truoc_luc_chot__L3_dem_ca_ThuocAnhChot__0_lech()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-2));
        var don = bo.TaoDon(Luc(cu));
        var huy = bo.TaoDon(Luc(cu));
        bo.TaoFact(cu, Luc(cu, 11), don);
        bo.Huy(huy, Luc(cu, 11.5));
        bo.HoanTay(don, 10_000m, Luc(cu, 11.6));
        TraHang(bo, bo.TaoDon(Luc(cu)), Luc(cu, 11.7));
        await bo.NhipLucAsync(Luc(cu, 12));
        Assert.Equal((3, 1, 1, 10_000m),
            (bo.OCua(cu)!.GrossOrders, bo.OCua(cu)!.CancelledOrders, bo.OCua(cu)!.ReturnedOrders, bo.OCua(cu)!.RefundAmount));
        bo.ChotKy(cu.AddDays(-5), cu, Luc(cu.AddDays(1), 9));

        await DemAsync(bo, H);

        var luot = Assert.Single(LuotL3(bo));
        Assert.Equal(RepRunStatus.Succeeded, luot.Status);
        Assert.True(luot.FromDate <= cu && luot.ToDate >= cu, "ngày gốc phải nằm trong lượt so");
        Assert.Empty(LechMo(bo));
    }

    /// <summary>Đơn chuyển "đã hoàn hàng" (trục `Closure`).</summary>
    private static void TraHang(Bo bo, Order don, DateTime luc)
    {
        var d = new OrderStatusHistory(
            Guid.NewGuid(), don.Id, OrderAxis.Closure.ToString(), 0, (int)ReturnStatus.Returned, StatusActorType.SystemJob, null,
            "X", null, 1, luc);
        Dat(d, "CreationTime", luc);
        bo.LichSu.Them(d);
    }

    /// <summary>Ca 2: giờ ghi trước lúc chốt nhưng commit sau (dòng chỉ hiện ra sau khi ô và kỳ đã xong).</summary>
    [Fact]
    public async Task Ky_chot_2__huy_commit_sau_luc_chot__L2_khong_ghi__L3_dung_mot_dong_lech_o_ngay_goc()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-10));
        var don = bo.TaoDon(Luc(cu));
        bo.TaoFact(cu, Luc(cu, 11), don);
        await bo.NhipLucAsync(Luc(cu, 12));
        bo.ChotKy(cu.AddDays(-1), cu.AddDays(2), Luc(cu.AddDays(3), 9));

        bo.Huy(don, Luc(cu.AddDays(3), 8), Luc(cu, 15));
        await bo.NhipLucAsync(Luc(H, 0.5));

        Assert.Equal(0, bo.OCua(cu)!.CancelledOrders);
        Assert.All(bo.Luot.TatCa, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal(Luc(H, 0.5), bo.MocKenh!.ReadThroughUtc);

        await DemAsync(bo, H);

        Assert.Equal([(cu, RepMismatchKind.SoChungTu, "web:-:CancelledOrders")], LechMo(bo));
    }

    // ═════════════════════════ `D-751` ⑥ ═════════════════════════

    /// <summary>Đơn tạo 10 ngày trước; đêm trước L3 đã thành công; đơn thành "đã huỷ" mà không có dòng lịch sử.</summary>
    private static async Task<(Bo Bo, Order Don)> DonThieuLichSuAsync()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H.AddDays(-9)));
        await DemAsync(bo, H);
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(LuotL3(bo)).Status);
        Dat(don, "IsCancelled", true);
        return (bo, don);
    }

    [Fact]
    public async Task D751_i_ii__mot_Warning_mot_dem__metric_1__nhip_sau_va_L2_khong_tang__0_lech()
    {
        var (bo, _) = await DonThieuLichSuAsync();
        var thieu = NgheMetric(bo, "missing_history", out var nghe);
        using var __ = nghe;

        await DemAsync(bo, H.AddDays(1));

        Assert.Equal([1L], thieu);
        Assert.Contains(LuotL3(bo)[^1].Id.ToString(), Assert.Single(CanhBaoThieuLichSu(bo)), StringComparison.Ordinal);
        Assert.Empty(bo.Lech.TatCa);

        await DemAsync(bo, H.AddDays(1));
        await bo.NhipLucAsync(Luc(H.AddDays(1), 8));

        Assert.Equal([1L], thieu);
        Assert.Single(CanhBaoThieuLichSu(bo));
        Assert.Equal(2, LuotL3(bo).Count);
        var o = bo.OCua(H.AddDays(-9))!;
        Assert.Equal((1, 0, 0), (o.GrossOrders, o.CancelledOrders, o.ReturnedOrders));
    }

    private sealed class UowHongMotLan(IUnitOfWorkManager trong) : IUnitOfWorkManager
    {
        public bool Hong { get; set; }

        public IUnitOfWork? Current => trong.Current;

        public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false)
        {
            if (Hong)
            {
                Hong = false;
                throw new InvalidOperationException("hỏng lúc ghi dòng lượt");
            }

            return trong.Begin(options, requiresNew);
        }

        public IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();

        public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

        public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();
    }

    /// <summary>Đếm xong thì UoW ghi dòng lượt hỏng: phát trước khi commit sẽ đếm đôi.</summary>
    private sealed class PhanRoiHongGhiLuot(IPhanDoiChieuDem trong, UowHongMotLan uow) : IPhanDoiChieuDem
    {
        public RepProjection Projection => trong.Projection;

        public Task<IReadOnlyList<DateOnly>> NgayThemAsync(BoiCanhDoiChieuDem boiCanh) => trong.NgayThemAsync(boiCanh);

        public async Task<Action?> KiemCuoiLuotAsync(BoiCanhKetLuot boiCanh)
        {
            var viec = await trong.KiemCuoiLuotAsync(boiCanh);
            uow.Hong = true;
            return viec;
        }
    }

    [Fact]
    public async Task D751_iii__luot_dau_hong_sau_khi_dem__luot_sau_thanh_cong__tong_van_1()
    {
        var (bo, _) = await DonThieuLichSuAsync();
        var thieu = NgheMetric(bo, "missing_history", out var nghe);
        using var __ = nghe;
        var uow = new UowHongMotLan(bo.Uow);

        await DemAsync(bo, H.AddDays(1), new PhanRoiHongGhiLuot(Phan(bo), uow), uow);

        Assert.Equal(RepRunStatus.Failed, LuotL3(bo).Last(x => x.StartedAtUtc == Luc(H.AddDays(1), 4.6)).Status);
        Assert.Empty(thieu);
        Assert.Empty(CanhBaoThieuLichSu(bo));

        await DemAsync(bo, H.AddDays(1));

        Assert.Equal([1L], thieu);
        Assert.Single(CanhBaoThieuLichSu(bo));
    }

    [Fact]
    public async Task D751_iv__don_du_lich_su__khong_log_khong_metric()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H.AddDays(-9)));
        bo.Huy(don, Luc(H.AddDays(-9), 11));
        Dat(don, "IsCancelled", true);
        var thieu = NgheMetric(bo, "missing_history", out var nghe);
        using var _ = nghe;

        await DemAsync(bo, H);

        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(LuotL3(bo)).Status);
        Assert.Empty(thieu);
        Assert.Empty(CanhBaoThieuLichSu(bo));
    }

    /// <summary>Cửa sổ đọc của L3 dài hơn 30 ngày (L3 nghỉ lâu) thì cửa sổ đếm dài theo.</summary>
    [Fact]
    public async Task D751_cua_so_dai_theo_cua_so_doc_khi_L3_nghi_lau()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H.AddDays(-35)));
        await DemAsync(bo, H.AddDays(-40));
        Dat(don, "IsCancelled", true);
        var thieu = NgheMetric(bo, "missing_history", out var nghe);
        using var _ = nghe;

        await DemAsync(bo, H);

        Assert.Equal([1L], thieu);
    }

    // ═════════════════════════ `D-729` ⑥ (TC-16), qua cổng `Sales` thật ═════════════════════════

    private static OrderReturn Phieu(Bo bo, Order don)
    {
        var phieu = Dong<OrderReturn>(("OrderId", don.Id), ("ChannelCode", "web"), ("RefundCurrency", "VND"));
        bo.Phieu.Them(phieu);
        return phieu;
    }

    private static void LanCong(Bo bo, OrderReturn phieu, int lan, decimal soTien, DateTime gui, OrderRefundStatus trangThai)
        => bo.Lan.Them(Dong<OrderRefund>(("ReturnId", phieu.Id), ("AttemptNo", lan), ("Method", ReturnRefundMethod.Original),
            ("Status", trangThai), ("Amount", soTien), ("Currency", "VND"), ("OccurredAtUtc", gui), ("CreationTime", gui)));

    private static void KetQua(Bo bo, OrderReturn phieu, ReturnRefundStatus den, long phienBan, DateTime luc)
        => bo.LichSuPhieu.Them(Dong<OrderReturnHistory>(("ReturnId", phieu.Id), ("Axis", "Refund"), ("ReasonCode", "KET_QUA_CONG"),
            ("ToStatus", (int)den), ("VersionAfter", phienBan), ("OccurredAtUtc", luc), ("CreationTime", luc)));

    private static (Bo Bo, OrderReturn Phieu) CoDonNgay(DateOnly ngay)
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(ngay));
        bo.TaoFact(ngay, Luc(ngay, 11), don);
        return (bo, Phieu(bo, don));
    }

    private static decimal Hoan(Bo bo, DateOnly ngay) => bo.OCua(ngay)?.RefundAmount ?? 0m;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task D729_i_iii__gui_ngay_D_thanh_cong_sau__tien_vao_ngay_ghi_ket_qua(int cach)
    {
        var d = H.AddDays(-5);
        var (bo, phieu) = CoDonNgay(d);
        LanCong(bo, phieu, 1, 30_000m, Luc(d), OrderRefundStatus.Succeeded);
        KetQua(bo, phieu, ReturnRefundStatus.Succeeded, 3, Luc(d.AddDays(cach)));

        await bo.NhipAsync();

        Assert.Equal((0m, 30_000m), (Hoan(bo, d), Hoan(bo, d.AddDays(cach))));
    }

    [Fact]
    public async Task D729_ii__vat_qua_luc_chot_ky__o_ngay_thanh_cong__ky_khong_doi()
    {
        var cuoiKy = H.AddDays(-11);
        var (bo, phieu) = CoDonNgay(cuoiKy);
        await bo.NhipLucAsync(Luc(cuoiKy, 12));
        bo.ChotKy(cuoiKy.AddDays(-9), cuoiKy, Luc(cuoiKy.AddDays(2), 9));
        LanCong(bo, phieu, 1, 30_000m, Luc(cuoiKy, 23.8), OrderRefundStatus.Succeeded);
        KetQua(bo, phieu, ReturnRefundStatus.Succeeded, 3, Luc(cuoiKy.AddDays(2), 10));

        await bo.NhipLucAsync(Luc(cuoiKy.AddDays(2), 10.1));

        Assert.All(bo.Luot.TatCa, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal((0m, 30_000m), (Hoan(bo, cuoiKy), Hoan(bo, cuoiKy.AddDays(2))));
        Assert.Equal(30_000m, bo.O.TatCa.Sum(x => x.RefundAmount));
    }

    [Fact]
    public async Task D729_iv__tu_choi_mot_phan_hoan_not_o_ba_ngay__moi_khoan_dung_ngay()
    {
        var (a, b, c) = (H.AddDays(-3), H.AddDays(-2), H.AddDays(-1));
        var (bo, phieu) = CoDonNgay(a);
        LanCong(bo, phieu, 1, 100_000m, Luc(a), OrderRefundStatus.Failed);
        KetQua(bo, phieu, ReturnRefundStatus.Failed, 3, Luc(a, 11));
        LanCong(bo, phieu, 2, 30_000m, Luc(b), OrderRefundStatus.Succeeded);
        KetQua(bo, phieu, ReturnRefundStatus.Pending, 5, Luc(b, 11));
        LanCong(bo, phieu, 3, 70_000m, Luc(c), OrderRefundStatus.Succeeded);
        KetQua(bo, phieu, ReturnRefundStatus.Succeeded, 7, Luc(c, 11));

        await bo.NhipAsync();

        Assert.Equal((0m, 30_000m, 70_000m), (Hoan(bo, a), Hoan(bo, b), Hoan(bo, c)));
    }

    [Fact]
    public async Task D729_v__mat_dong_lich_su_ket_qua__0005()
    {
        var (bo, phieu) = CoDonNgay(H);
        LanCong(bo, phieu, 1, 30_000m, Luc(H), OrderRefundStatus.Succeeded);

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.DongMoCoi), (luot.Status, luot.LastErrorCode));
    }
}

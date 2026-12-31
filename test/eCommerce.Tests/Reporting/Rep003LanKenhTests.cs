using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Runtime.CompilerServices;
using eCommerce.Catalog;
using eCommerce.ChannelHub.Channels;
using eCommerce.ChannelHub.Directory;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §9.1 lát 7b — làn L2 (`LanHieuSuatKenh`) trên khung ba pha, bộ ghi, bộ dọn lượt chết và cổng `Sales` THẬT; repository,
/// khoá và đồng hồ giả. BR-REP-003-013, BR-REP-003-014.
/// </summary>
public partial class Rep003LanKenhTests
{
    private static readonly IAsyncQueryableExecuter Exec = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
    private static readonly DateOnly H = new(2026, 12, 20);

    private static DateTime Luc(DateOnly ngay, double gio = 10) => NgayKinhDoanh.BatDauUtc(ngay).AddHours(gio);

    private static void Dat(object x, string ten, object? giaTri)
    {
        for (var t = x.GetType(); t is not null; t = t.BaseType)
        {
            var p = t.GetProperty(ten, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (p?.SetMethod is not null)
            {
                p.SetValue(x, giaTri);
                return;
            }
        }

        throw new InvalidOperationException($"Không đặt được {ten}.");
    }

    private static T Dong<T>(params (string Ten, object? GiaTri)[] cot) where T : class
    {
        var x = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        Dat(x, "Id", Guid.NewGuid());
        foreach (var (ten, giaTri) in cot)
        {
            Dat(x, ten, giaTri);
        }

        return x;
    }

    private sealed class KhoaPg : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class BoLoc : IDataFilter
    {
        public IDisposable Enable<TFilter>() where TFilter : class => throw new NotSupportedException();

        public IDisposable Disable<TFilter>() where TFilter : class => throw new NotSupportedException();

        public bool IsEnabled<TFilter>() where TFilter : class => true;
    }

    /// <summary>Cho gauge: đọc mốc mọi tenant phải tắt bộ lọc tenant.</summary>
    private sealed class BoLocTatDuoc : IDataFilter
    {
        private sealed class Khong : IDisposable
        {
            public void Dispose() { }
        }

        public IDisposable Enable<TFilter>() where TFilter : class => new Khong();

        public IDisposable Disable<TFilter>() where TFilter : class => new Khong();

        public bool IsEnabled<TFilter>() where TFilter : class => true;
    }

    /// <summary>Setting có móc: chen một việc đúng lúc làn đọc một khoá.</summary>
    private sealed class CaiDatCoMoc(CaiDatBaoCaoGia trong, string khoa, Action viec) : ISettingProvider
    {
        public Task<string?> GetOrNullAsync(string name)
        {
            if (name == khoa)
            {
                viec();
            }

            return trong.GetOrNullAsync(name);
        }

        public Task<List<SettingValue>> GetAllAsync(string[] names) => throw new NotSupportedException();

        public Task<List<SettingValue>> GetAllAsync() => throw new NotSupportedException();

        public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => throw new NotSupportedException();
    }

    /// <summary>Khoá có móc: chen một việc đúng lúc làn giành được khoá (Host khác vừa xong).</summary>
    private sealed class KhoaCoMoc(KhoaBaoCaoGia trong, Action viec) : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout, CancellationToken ct = default)
        {
            viec();
            return trong.TryAcquireAsync(name, timeout, ct);
        }
    }

    private sealed class GomLog : ILogger
    {
        public List<(LogLevel Muc, string Noi)> Dong { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, formatter(state, exception)));
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<Order> Don { get; } = new();
        public RepoBaoCaoGia<OrderStatusHistory> LichSu { get; } = new();
        public RepoBaoCaoGia<OrderReturn> Phieu { get; } = new();
        public RepoBaoCaoGia<OrderReturnHistory> LichSuPhieu { get; } = new();
        public RepoBaoCaoGia<OrderRefund> Lan { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Gop { get; } = new();
        public RepoBaoCaoGia<RptChannelDailyPerformance> O { get; } = new();
        public RepoBaoCaoGia<RptLaneMark> Moc { get; } = new();
        public RepoBaoCaoGia<RepRunLog> Luot { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public RepoBaoCaoGia<Channel> Kenh { get; } = new();
        public RepoBaoCaoGia<ProductVariant> BienThe { get; } = new();
        public RepoBaoCaoGia<TaxClassification> PhanLoai { get; } = new();
        public RepoBaoCaoGia<TaxRateSchedule> BieuThue { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public KhoaBaoCaoGia Redis { get; } = new();
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc(H, 12));
        public ReportingOptions TuyChon { get; } = new();
        public eCommerceMetrics Metrics { get; } = new();
        public GomLog Log { get; } = new();
        public IAbpDistributedLock? KhoaThay { get; set; }
        public ISettingProvider? CaiDatThay { get; set; }
        public IChannelDirectory? DanhMucThay { get; set; }
        public RepoBaoCaoGia<RepConsistencyCheck> Lech { get; } = new();

        public OrderReportReader CongDon() => new(Don, LichSu, Phieu, LichSuPhieu, Lan, Exec, NullLogger<OrderReportReader>.Instance);

        public DocTienHoan TienHoan() => new(CongDon(), Uow, NullLogger<DocTienHoan>.Instance);

        public IChannelDirectory DanhMuc() => DanhMucThay ?? new ChannelHubChannelDirectory(Kenh, new RepoBaoCaoGia<ChannelShop>(), Exec);

        public DocOKenh DocO() => new(
            Fact, Exec, CongDon(), TienHoan(), DanhMuc(), new UnclassifiedTaxSkuLookup(BienThe, PhanLoai, BieuThue, Exec),
            Options.Create(TuyChon), NullLogger<DocOKenh>.Instance);

        public DocTapNgayKenh DocTap() => new(Gop, O, Fact, KyChot, Exec, CongDon(), TienHoan(), Options.Create(TuyChon));

        public Bo()
        {
            Kenh.Them(new Channel(Guid.NewGuid(), "web", "Web", 0));
            BieuThue.Them(new TaxRateSchedule(Guid.NewGuid(), "VAT10", "VAT 10%", 10m, TaxRateKind.Standard, new DateOnly(2025, 7, 1)));
        }

        public LanHieuSuatKenh Lan_()
        {
            var tuyChon = Options.Create(TuyChon);
            var cong = new CongKyChotGia(KyChot);
            var tenant = new TenantBaoCaoGia();
            var khoaPg = new KhoaPg();
            var docO = DocO();
            var boGhi = new BoGhiHieuSuatKenh(docO, O, khoaPg, new GuidBaoCaoGia(), tenant, DongHo);
            var khoa = KhoaThay ?? Redis;

            return new LanHieuSuatKenh(
                khoa,
                new DonLuotChet(Luot, Uow, DongHo, tenant, new BoLoc(), khoa, khoaPg, Metrics, NullLogger<DonLuotChet>.Instance),
                new KhungLuotChay(Luot, Uow, DongHo, Metrics, cong, [boGhi], khoaPg, tuyChon),
                DocTap(),
                docO, cong, O, Moc, Luot, Uow, CaiDatThay ?? CaiDat, DongHo, new GuidBaoCaoGia(), tuyChon, Metrics);
        }

        public Task NhipAsync() => Lan_().ChayTrongNgayAsync(null, "Job", Log);

        public Task NhipLucAsync(DateTime luc)
        {
            DongHo.Now = luc;
            return NhipAsync();
        }

        public Order TaoDon(DateTime tao)
        {
            var don = new Order(Guid.NewGuid(), "K7-" + Guid.NewGuid().ToString("N")[..10], "web");
            don.AddLine(Guid.NewGuid(), "SKU-A", 1, 100_000m);
            Dat(don, "CreationTime", tao);
            Don.Them(don);
            return don;
        }

        /// <summary>Fact và ô gộp như lượt `REP-002` ghi cho đơn của ngày.</summary>
        public void TaoFact(DateOnly ngay, DateTime tongHopLuc, params Order[] don)
        {
            var nguon = don.Select(x => AnhXaNguonBanHang.TuDonHang(x, x.Lines.ToList(), ngay, Luc(ngay))).ToList();
            var ket = TongHopDoanhThu.TinhNgay(nguon.Select(x => x.ChungTu).ToList(), nguon.SelectMany(x => x.Dong).ToList());
            foreach (var d in ket.Dong)
            {
                Fact.Them(RptFactSalesLine.TuSuKien(Guid.NewGuid(), d));
            }

            Gop.Them(RptAggDailySales.TuTongHop(Guid.NewGuid(), ket.TongHop.Single(), tongHopLuc));
        }

        /// <param name="ghiLuc">Lúc hệ thống ghi dòng.</param>
        /// <param name="xayRa">Giờ nghiệp vụ (ngày gốc); trống ⇒ bằng <paramref name="ghiLuc"/>.</param>
        public void Huy(Order don, DateTime ghiLuc, DateTime? xayRa = null)
        {
            var d = new OrderStatusHistory(
                Guid.NewGuid(), don.Id, OrderAxis.Closure.ToString(), 0, (int)ReturnStatus.Cancelled, StatusActorType.SystemJob, null,
                "X", null, 1, xayRa ?? ghiLuc);
            Dat(d, "CreationTime", ghiLuc);
            LichSu.Them(d);
        }

        public void DoiSoat(Order don, DateTime ghiLuc)
        {
            var d = new OrderStatusHistory(
                Guid.NewGuid(), don.Id, OrderAxis.Reconciliation.ToString(), 0, (int)ReconciliationStatus.Matched,
                StatusActorType.SystemJob, null, "X", null, 1, ghiLuc);
            Dat(d, "CreationTime", ghiLuc);
            LichSu.Them(d);
        }

        public void HoanTay(Order don, decimal soTien, DateTime luc)
        {
            var phieu = Dong<OrderReturn>(("OrderId", don.Id), ("ChannelCode", "web"), ("RefundCurrency", "VND"));
            Phieu.Them(phieu);
            Lan.Them(Dong<OrderRefund>(("ReturnId", phieu.Id), ("AttemptNo", 1), ("Method", ReturnRefundMethod.Manual),
                ("Status", OrderRefundStatus.Succeeded), ("Amount", soTien), ("Currency", "VND"), ("OccurredAtUtc", luc),
                ("CreationTime", luc)));
        }

        public RepPeriodClose ChotKy(DateOnly tu, DateOnly den, DateTime chotLuc)
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "Chốt kỳ kiểm thử", "k-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), "Chốt kỳ kiểm thử");
            ky.Chot(new string('a', 64), Guid.NewGuid(), chotLuc);
            KyChot.Them(ky);
            return ky;
        }

        public RptLaneMark? MocKenh => Moc.TatCa.SingleOrDefault();

        public RptChannelDailyPerformance? OCua(DateOnly ngay) => O.TatCa.SingleOrDefault(x => x.BusinessDate == ngay);
    }

    private static Bo CoDonHomNay(out Order don)
    {
        var bo = new Bo();
        don = bo.TaoDon(Luc(H));
        bo.TaoFact(H, Luc(H, 11), don);
        return bo;
    }

    [Fact]
    public async Task Nhip_dau__mot_luot_Succeeded__o_hom_nay__moc_tien()
    {
        var bo = CoDonHomNay(out _);

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal(
            (RepRunLog.TenJob.Aggregate, RepProjection.HieuSuatKenh, RepRunStatus.Succeeded, H, H, 1),
            (luot.JobName, luot.Projection, luot.Status, luot.FromDate, luot.ToDate, luot.WindowsTotal));
        Assert.Equal((1, 1), (bo.OCua(H)!.GrossOrders, bo.OCua(H)!.RevenueOrderCount));
        Assert.Equal((Luc(H, 12), Luc(H, 12)), (bo.MocKenh!.ReadThroughUtc!.Value, bo.MocKenh.LastSuccessAtUtc!.Value));
    }

    [Fact]
    public async Task Du_lieu_khong_doi__khong_luot_moi__khong_ghi_lai__moc_van_tien()
    {
        var bo = CoDonHomNay(out _);
        await bo.NhipAsync();
        var soLanXoa = bo.O.SoLanGoiXoa;
        var runId = bo.OCua(H)!.RunId;

        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Single(bo.Luot.TatCa);
        Assert.Equal((soLanXoa, runId), (bo.O.SoLanGoiXoa, bo.OCua(H)!.RunId));
        Assert.Equal(Luc(H, 12.1), bo.MocKenh!.ReadThroughUtc);
    }

    // ═════════════════════════ Năm phần của tập ngày qua cổng thật ═════════════════════════

    [Fact]
    public async Task Phan_a__o_gop_tong_hop_lai_ma_khong_co_su_kien__ngay_cu_duoc_ghi_lai()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-10));
        bo.TaoFact(cu, Luc(cu, 11), bo.TaoDon(Luc(cu)));
        await bo.NhipLucAsync(Luc(cu, 12));
        await bo.NhipLucAsync(Luc(H, 12));
        Assert.Single(bo.Luot.TatCa);

        // `REP-002` tính lại ngày cũ: thêm một đơn doanh thu mà sự kiện tạo nằm ngoài cửa sổ.
        bo.TaoFact(cu, Luc(H, 12.05), bo.TaoDon(Luc(cu, 10.5)));
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal((2, 2), (bo.OCua(cu)!.GrossOrders, bo.OCua(cu)!.RevenueOrderCount));
        Assert.Equal(2, bo.Luot.TatCa.Count);
    }

    [Fact]
    public async Task Phan_b__ngay_mat_o_gop__o_kenh_het_don_doanh_thu()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-10));
        bo.TaoFact(cu, Luc(cu, 11), bo.TaoDon(Luc(cu)));
        await bo.NhipLucAsync(Luc(cu, 12));
        await bo.NhipLucAsync(Luc(H, 12));

        await bo.Gop.DeleteAsync(x => x.BusinessDate == cu);
        await bo.Fact.DeleteAsync(x => x.BusinessDate == cu);
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal((1, 0, 0m), (bo.OCua(cu)!.GrossOrders, bo.OCua(cu)!.RevenueOrderCount, bo.OCua(cu)!.NetRevenueAmount));
    }

    [Fact]
    public async Task Phan_c__chi_co_khoan_hoan_moi__ngay_ghi_nhan_hoan_duoc_tinh()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-10));
        var don = bo.TaoDon(Luc(cu));
        bo.TaoFact(cu, Luc(cu, 11), don);
        await bo.NhipLucAsync(Luc(cu, 12));
        await bo.NhipLucAsync(Luc(H, 12));
        Assert.Null(bo.OCua(H));

        bo.HoanTay(don, 30_000m, Luc(H, 12.05));
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal(30_000m, bo.OCua(H)!.RefundAmount);
    }

    [Fact]
    public async Task Chi_co_CodUnreconciled_doi__ngay_fact_cu_duoc_ghi_lai_qua_phan_d()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-10));
        var don = bo.TaoDon(Luc(cu));
        Dat(don, "CodAmount", 100_000m);
        Dat(don, "ReconciliationStatus", ReconciliationStatus.AwaitingReconcile);
        bo.TaoFact(cu, Luc(cu, 11), don);
        await bo.NhipLucAsync(Luc(cu, 12));
        Assert.True(bo.OCua(cu)!.CodUnreconciled);

        await bo.NhipLucAsync(Luc(H, 12));              // chỉ để mốc tiến qua ngày cũ
        Dat(don, "ReconciliationStatus", ReconciliationStatus.Matched);
        bo.DoiSoat(don, Luc(H, 12.05));
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.False(bo.OCua(cu)!.CodUnreconciled);
        Assert.Equal(2, bo.Luot.TatCa.Count);
    }

    [Fact]
    public async Task Phan_e__mo_lai_ky__su_kien_quay_ve_ngay_goc__hai_ngay_duoc_tinh_lai()
    {
        var bo = new Bo();
        var (cu, ghi) = (H.AddDays(-10), H.AddDays(-8));
        var don = bo.TaoDon(Luc(cu));
        var ky = bo.ChotKy(H.AddDays(-12), H.AddDays(-9), Luc(ghi, 9));
        bo.Huy(don, Luc(ghi, 10), Luc(cu, 11));
        await bo.NhipLucAsync(Luc(ghi, 12));
        Assert.Equal(1, bo.OCua(ghi)!.CancelledOrders);
        await bo.NhipLucAsync(Luc(H, 12));
        Assert.Single(bo.Luot.TatCa);

        ky.MoLai(Guid.NewGuid(), "Mở lại kỳ để kiểm thử tập ngày", Luc(H, 12.05));
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal(1, bo.OCua(cu)!.CancelledOrders);
        Assert.Null(bo.OCua(ghi));
    }

    /// <summary>Host ngừng mười ngày: cửa sổ tính từ mốc đã đọc, không chỉ từ `LookbackNgay`.</summary>
    [Fact]
    public async Task Cua_so_tinh_tu_moc__su_kien_cu_hon_lookback_van_duoc_doc()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(H.AddDays(-12)));
        await bo.NhipLucAsync(Luc(H.AddDays(-12), 12));

        bo.Huy(don, Luc(H.AddDays(-8)));
        await bo.NhipLucAsync(Luc(H, 12));

        Assert.Equal(1, bo.OCua(H.AddDays(-8))!.CancelledOrders);
    }

    // ═════════════════════════ Công tắc, khoá ═════════════════════════

    [Theory]
    [InlineData("false", null)]
    [InlineData("true", "30")]
    public async Task Cong_tac_L2_tat_hoac_nhip_tu_15__lan_trong_ngay_khong_lam_gi(string congTac, string? nhip)
    {
        var bo = CoDonHomNay(out _);
        bo.CaiDat.GiaTri["Reporting.KenhTrongNgay"] = congTac;
        bo.CaiDat.GiaTri["Reporting.NhipJobPhut"] = nhip;

        await bo.NhipAsync();

        Assert.Empty(bo.Luot.TatCa);
        Assert.Empty(bo.Moc.TatCa);
        Assert.Empty(bo.O.TatCa);
    }

    [Fact]
    public async Task Cong_tac_REP003_tat__khong_lam_gi_ke_ca_khoa()
    {
        var bo = CoDonHomNay(out _);
        bo.TuyChon.BaoCaoTonKhoKenh = false;

        await bo.NhipAsync();

        Assert.Equal(0, bo.Redis.SoLanThu);
        Assert.Empty(bo.Luot.TatCa);
        Assert.Empty(bo.Moc.TatCa);
    }

    [Fact]
    public async Task Khoa_lan_dang_ban__bo_nhip__Warning_mang_khoa__lock_skipped__khong_moc()
    {
        var bo = CoDonHomNay(out _);
        bo.Redis.ChoGiu = false;
        var dem = 0L;
        using var nghe = new MeterListener
        {
            InstrumentPublished = (x, l) =>
            {
                if (ReferenceEquals(x, bo.Metrics.LockSkipped))
                {
                    l.EnableMeasurementEvents(x);
                }
            }
        };
        nghe.SetMeasurementEventCallback<long>((_, giaTri, _, _) => dem += giaTri);
        nghe.Start();

        await bo.NhipAsync();

        Assert.Equal(1L, dem);
        Assert.Equal("report:aggregate:host:hieu-suat-kenh", bo.Redis.KhoaCuoi);
        Assert.Contains("report:aggregate:host:hieu-suat-kenh", Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Warning).Noi,
            StringComparison.Ordinal);
        Assert.Empty(bo.Luot.TatCa);
        Assert.Empty(bo.Moc.TatCa);
    }

    // ═════════════════════════ Kỳ chốt ═════════════════════════

    /// <summary>
    /// Ca §5.5: đơn huỷ lúc ngày cuối kỳ K, ghi sau giờ chốt K nên đã đếm vào ngày của K2, rồi K2 chốt. Không so mốc với K2 ⇒
    /// ngày đó vào tập ghi, `0011`, đỏ.
    /// </summary>
    [Fact]
    public async Task Hai_ky_ngan_lien_nhau__hai_nhip_Succeeded__khong_0011__moc_tien__hom_nay_duoc_ghi()
    {
        var bo = CoDonHomNay(out _);
        var donHuy = bo.TaoDon(Luc(H.AddDays(-8)));
        bo.ChotKy(H.AddDays(-10), H.AddDays(-4), Luc(H.AddDays(-3), 9));
        bo.Huy(donHuy, Luc(H.AddDays(-3), 10), Luc(H.AddDays(-4)));
        bo.ChotKy(H.AddDays(-3), H.AddDays(-1), Luc(H, 9));

        await bo.NhipAsync();
        bo.TaoDon(Luc(H, 12.05));
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal(2, bo.Luot.TatCa.Count);
        Assert.All(bo.Luot.TatCa, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal(Luc(H, 12.1), bo.MocKenh!.ReadThroughUtc);
        Assert.Equal(2, bo.OCua(H)!.GrossOrders);
        Assert.Null(bo.OCua(H.AddDays(-3)));
        Assert.Contains(bo.Log.Dong, x => x.Muc == LogLevel.Information && x.Noi.Contains("ảnh chốt", StringComparison.Ordinal));
    }

    /// <summary>Ngày dời thuộc K2 mà mốc sau giờ chốt K2 (dòng kỳ ghi ngoài cửa chốt). Lọc hết ngày `DaChot` ⇒ đỏ.</summary>
    [Fact]
    public async Task Ngay_doi_thuoc_K2_va_moc_sau_gio_chot_K2__luot_0011__moc_dung_yen()
    {
        var bo = new Bo();
        var donHuy = bo.TaoDon(Luc(H.AddDays(-8)));
        bo.ChotKy(H.AddDays(-10), H.AddDays(-4), Luc(H.AddDays(-3), 9));
        bo.ChotKy(H.AddDays(-3), H.AddDays(-1), Luc(H.AddDays(-3), 9.5));
        bo.Huy(donHuy, Luc(H.AddDays(-3), 10), Luc(H.AddDays(-4)));

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KyDaChot), (luot.Status, luot.LastErrorCode));
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
        Assert.Null(bo.OCua(H.AddDays(-3)));
    }

    /// <summary>Ngày `DaChot` trong tập ghi không được bỏ dù tính thử ra giống hệt: `0011` phải lộ ra.</summary>
    [Fact]
    public async Task Ngay_DaChot_trong_tap_ghi__giong_het_cung_khong_bo__0011()
    {
        var (bo, cu) = (new Bo(), H.AddDays(-5));
        var don = bo.TaoDon(Luc(cu));
        bo.Huy(don, Luc(cu, 11));
        await bo.NhipLucAsync(Luc(cu, 12));
        Assert.Equal(1, bo.OCua(cu)!.CancelledOrders);

        bo.ChotKy(cu, cu, Luc(cu, 10.5));
        await bo.NhipLucAsync(Luc(cu, 12.1));

        var loi = Assert.Single(bo.Luot.TatCa, x => x.Status == RepRunStatus.Failed);
        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.LastErrorCode);
        Assert.Equal(Luc(cu, 12), bo.MocKenh!.ReadThroughUtc);
    }

    // ═════════════════════════ Lỗi dữ liệu ═════════════════════════

    [Fact]
    public async Task Khoan_hoan_sai_du_lieu__dung_mot_dong_Failed_0005__moc_dung_yen()
    {
        var bo = CoDonHomNay(out var don);
        var phieu = Dong<OrderReturn>(("OrderId", don.Id), ("ChannelCode", "web"), ("RefundCurrency", "VND"));
        bo.Phieu.Them(phieu);
        bo.Lan.Them(Dong<OrderRefund>(("ReturnId", phieu.Id), ("AttemptNo", 1), ("Method", ReturnRefundMethod.Original),
            ("Status", OrderRefundStatus.Succeeded), ("Amount", 1m), ("Currency", "VND"), ("OccurredAtUtc", Luc(H)),
            ("CreationTime", Luc(H))));

        await bo.NhipAsync();

        var luot = Assert.Single(bo.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.DongMoCoi), (luot.Status, luot.LastErrorCode));
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
        Assert.Empty(bo.O.TatCa);
    }

    /// <summary>Đơn có fact mà cổng không đọc được: bước tính thử ném, mốc đứng; khôi phục đơn thì nhịp sau ghi được.</summary>
    [Fact]
    public async Task Tinh_thu_nem_0005__dong_Failed__moc_dung_yen__khoi_phuc_thi_ghi_duoc()
    {
        var bo = CoDonHomNay(out var don);
        await bo.Don.DeleteAsync(x => x.Id == don.Id);

        await bo.NhipAsync();

        var loi = Assert.Single(bo.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.DongMoCoi), (loi.Status, loi.LastErrorCode));
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
        Assert.Empty(bo.O.TatCa);

        bo.Don.Them(don);
        await bo.NhipLucAsync(Luc(H, 12.1));

        Assert.Equal(1, bo.OCua(H)!.RevenueOrderCount);
        Assert.Equal(Luc(H, 12.1), bo.MocKenh!.ReadThroughUtc);
    }

    // ═════════════════════════ Làn đêm và khung giờ ═════════════════════════

    [Fact]
    public async Task Ban_dem__da_xong_dem_nay_thi_thoi__qua_khung_thi_Warning_va_khong_chay()
    {
        var bo = CoDonHomNay(out var don);

        await bo.Lan_().ChayBanDemAsync(null, H, Luc(H, 11), "Job", bo.Log);

        Assert.Empty(bo.Luot.TatCa);
        Assert.Contains("hết khung", Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Warning).Noi, StringComparison.Ordinal);

        await bo.Lan_().ChayBanDemAsync(null, H, Luc(H, 13), "Job", bo.Log);
        Assert.Single(bo.Luot.TatCa);

        bo.Huy(don, Luc(H, 12.05));
        bo.DongHo.Now = Luc(H, 12.1);
        await bo.Lan_().ChayBanDemAsync(null, H, Luc(H, 13), "Job", bo.Log);

        Assert.Single(bo.Luot.TatCa);
        Assert.Equal(0, bo.OCua(H)!.CancelledOrders);
    }

    [Fact]
    public async Task Ban_dem__lap_tap_xong_dung_han_khung__khong_bat_dau_luot__moc_dung_yen()
    {
        var bo = CoDonHomNay(out _);
        bo.CaiDatThay = new CaiDatCoMoc(bo.CaiDat, "Reporting.LookbackNgay", () => bo.DongHo.Now = Luc(H, 13));

        await bo.Lan_().ChayBanDemAsync(null, H, Luc(H, 13), "Job", bo.Log);

        Assert.Empty(bo.Luot.TatCa);
        Assert.Empty(bo.O.TatCa);
        Assert.Null(bo.MocKenh!.ReadThroughUtc);
        Assert.Contains("hết khung", Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Warning).Noi, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ban_dem__Host_khac_vua_xong_truoc_khi_co_khoa__khong_chay_lai()
    {
        var bo = CoDonHomNay(out _);
        bo.KhoaThay = new KhoaCoMoc(bo.Redis, () =>
        {
            var moc = new RptLaneMark(Guid.NewGuid(), null, RepProjection.HieuSuatKenh, Luc(H, 1));
            moc.GhiNhanThanhCong(Luc(H, 1), Luc(H, 1.1));
            bo.Moc.Them(moc);
        });

        await bo.Lan_().ChayBanDemAsync(null, H, Luc(H, 13), "Job", bo.Log);

        Assert.Empty(bo.Luot.TatCa);
        Assert.Empty(bo.O.TatCa);
    }

    // ═════════════════════════ Gauge ═════════════════════════

    /// <summary>Nhịp của worker tổng hợp đặt gauge độ trễ của làn kênh từ mốc đã lưu, kể cả khi bỏ nhịp.</summary>
    [Fact]
    public async Task Nhip_worker_tong_hop__gauge_do_tre_cua_lan_kenh_tu_moc_da_luu()
    {
        var bo = new Bo();
        var moc = new RptLaneMark(Guid.NewGuid(), null, RepProjection.HieuSuatKenh, Luc(H, 11));
        moc.GhiNhanThanhCong(Luc(H, 12).AddSeconds(-130), Luc(H, 12).AddSeconds(-120));
        bo.Moc.Them(moc);
        var services = new ServiceCollection()
            .AddSingleton<ICurrentTenant>(new TenantBaoCaoGia())
            .AddSingleton<ISettingProvider>(bo.CaiDat)
            .AddSingleton<IDataFilter>(new BoLocTatDuoc())
            .AddSingleton<IRepository<RptLaneMark, Guid>>(bo.Moc)
            .AddSingleton<IClock>(bo.DongHo)
            .AddSingleton(bo.Metrics)
            .BuildServiceProvider();
        var worker = new ReportingAggregationWorker(new AbpAsyncTimer(), services.GetRequiredService<IServiceScopeFactory>())
        {
            LazyServiceProvider = new AbpLazyServiceProvider(
                new ServiceCollection().AddSingleton<ILoggerFactory>(new NhaMayLog(bo.Log)).BuildServiceProvider())
        };

        await (Task)typeof(ReportingAggregationWorker)
            .GetMethod("DoWorkAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(worker, [new PeriodicBackgroundWorkerContext(services)])!;

        var gauge = (ConcurrentDictionary<string, long>)typeof(eCommerceMetrics)
            .GetField("_reportingWatermarkLag", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(bo.Metrics)!;
        Assert.Equal(120L, gauge["hieu-suat-kenh"]);
    }
}

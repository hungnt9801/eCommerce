using System.Data;
using System.Reflection;
using System.Runtime.CompilerServices;
using eCommerce.Catalog;
using eCommerce.ChannelHub.Channels;
using eCommerce.ChannelHub.Directory;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Sales.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §9.1 lát 7a — ô hiệu suất kênh. Nguồn đi qua cổng `Sales`, cổng kênh và cổng thuế THẬT trên repository giả; fact dựng
/// bằng chính đường ánh xạ của `REP-002`.
/// </summary>
public class Rep003KenhTests
{
    private static readonly IAsyncQueryableExecuter Exec = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
    private static readonly DateOnly N = new(2026, 11, 10);

    /// <summary>Giờ VN <paramref name="gio"/> của ngày, đổi ra UTC.</summary>
    private static DateTime Luc(DateOnly ngay, double gio = 10) => NgayKinhDoanh.BatDauUtc(ngay).AddHours(gio);

    private static KyDaChot Ky(DateOnly tu, DateOnly den, DateTime chot) => new(Guid.NewGuid(), tu, den, chot);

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

    private sealed class GomLog<T> : ILogger<T>
    {
        public List<(LogLevel Muc, string Noi)> Dong { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, formatter(state, exception)));
    }

    private sealed class KhoaGhiLai : IKhoaBaoCao
    {
        public List<(RepProjection, DateOnly)> O { get; } = [];

        /// <summary>Chạy đúng lúc xin khoá ô: thứ gì commit ở đây phải có trong số đọc sau khoá.</summary>
        public Action? KhiGiu { get; set; }

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default)
        {
            O.Add((projection, ngay));
            KhiGiu?.Invoke();
            return Task.CompletedTask;
        }

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<Order> Don { get; } = new();
        public RepoBaoCaoGia<OrderStatusHistory> LichSu { get; } = new();
        public RepoBaoCaoGia<OrderReturn> Phieu { get; } = new();
        public RepoBaoCaoGia<OrderReturnHistory> LichSuPhieu { get; } = new();
        public RepoBaoCaoGia<OrderRefund> Lan { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptChannelDailyPerformance> O { get; } = new();
        public RepoBaoCaoGia<Channel> Kenh { get; } = new();
        public RepoBaoCaoGia<ProductVariant> BienThe { get; } = new();
        public RepoBaoCaoGia<TaxClassification> PhanLoai { get; } = new();
        public RepoBaoCaoGia<TaxRateSchedule> BieuThue { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public KhoaGhiLai Khoa { get; } = new();
        public GomLog<DocTienHoan> LogHoan { get; } = new();
        public GomLog<DocOKenh> LogNguon { get; } = new();
        public ReportingOptions TuyChon { get; } = new();

        public Bo()
        {
            Kenh.Them(new Channel(Guid.NewGuid(), "web", "Web", 0));
            Kenh.Them(new Channel(Guid.NewGuid(), "shopee", "Shopee", 1));
            BieuThue.Them(new TaxRateSchedule(Guid.NewGuid(), "VAT10", "VAT 10%", 10m, TaxRateKind.Standard, new DateOnly(2025, 7, 1)));
        }

        public OrderReportReader Cong => new(Don, LichSu, Phieu, LichSuPhieu, Lan, Exec, NullLogger<OrderReportReader>.Instance);

        public DocOKenh Nguon()
        {
            var cong = Cong;
            return new DocOKenh(
                Fact, Exec, cong, new DocTienHoan(cong, Uow, LogHoan),
                new ChannelHubChannelDirectory(Kenh, new RepoBaoCaoGia<ChannelShop>(), Exec),
                new UnclassifiedTaxSkuLookup(BienThe, PhanLoai, BieuThue, Exec),
                Options.Create(TuyChon), LogNguon);
        }

        public Task<long> GhiAsync(DateOnly ngay, params KyDaChot[] ky)
            => new BoGhiHieuSuatKenh(Nguon(), O, Khoa, new GuidBaoCaoGia(), new TenantBaoCaoGia(), new DongHoBaoCaoGia(Luc(ngay.AddDays(1))))
                .GhiNgayAsync(ngay, ky, Guid.NewGuid(), CancellationToken.None);

        public RptChannelDailyPerformance Lay(DateOnly ngay, string kenh, Guid? shop = null)
            => Assert.Single(O.TatCa, x => x.BusinessDate == ngay && x.ChannelCode == kenh && x.ChannelShopId == shop);

        public Order TaoDon(DateTime tao, string kenh = "web", Guid? shop = null, Action<Order>? lam = null,
            params (string Sku, int SoLuong, decimal Gia)[] dong)
        {
            var don = new Order(Guid.NewGuid(), "K7-" + Guid.NewGuid().ToString("N")[..10], kenh) { ChannelShopId = shop };
            foreach (var (sku, sl, gia) in dong.Length == 0 ? [("SKU-A", 1, 100_000m)] : dong)
            {
                don.AddLine(Guid.NewGuid(), sku, sl, gia);
            }

            lam?.Invoke(don);
            Dat(don, "CreationTime", tao);
            Don.Them(don);
            return don;
        }

        /// <summary>Fact như lượt `REP-002` ghi cho các đơn của ngày; trả ô tổng hợp `DonHang` của cùng lượt.</summary>
        public RptAggDailySales TaoFact(DateOnly ngay, decimal? giaVon, params Order[] don)
        {
            var nguon = don.Select(x => AnhXaNguonBanHang.TuDonHang(x, x.Lines.ToList(), ngay, Luc(ngay))).ToList();
            var ket = TongHopDoanhThu.TinhNgay(nguon.Select(x => x.ChungTu).ToList(), nguon.SelectMany(x => x.Dong).ToList());
            foreach (var d in ket.Dong)
            {
                Fact.Them(RptFactSalesLine.TuSuKien(Guid.NewGuid(), d with { DonGiaVon = giaVon }));
            }

            return RptAggDailySales.TuTongHop(Guid.NewGuid(), ket.TongHop.Single(), Luc(ngay));
        }

        public void Ghi(Order don, OrderAxis truc, int den, DateTime luc)
        {
            var d = new OrderStatusHistory(Guid.NewGuid(), don.Id, truc.ToString(), 0, den, StatusActorType.SystemJob, null, "X", null, 1, luc);
            Dat(d, "CreationTime", luc);
            LichSu.Them(d);
        }

        public OrderReturn TaoPhieu(Order don)
        {
            var phieu = Dong<OrderReturn>(("OrderId", don.Id), ("ChannelCode", don.ChannelCode), ("RefundCurrency", "VND"));
            Phieu.Them(phieu);
            return phieu;
        }

        public OrderRefund Hoan(OrderReturn phieu, decimal soTien, DateTime luc,
            ReturnRefundMethod cach = ReturnRefundMethod.Manual, OrderRefundStatus trangThai = OrderRefundStatus.Succeeded, int lan = 1)
        {
            var x = Dong<OrderRefund>(("ReturnId", phieu.Id), ("AttemptNo", lan), ("Method", cach), ("Status", trangThai),
                ("Amount", soTien), ("Currency", "VND"), ("OccurredAtUtc", luc), ("CreationTime", luc));
            Lan.Them(x);
            return x;
        }

        public void KetQua(OrderReturn phieu, DateTime luc, ReturnRefundStatus den = ReturnRefundStatus.Succeeded, long version = 5)
            => LichSuPhieu.Them(Dong<OrderReturnHistory>(("ReturnId", phieu.Id), ("VersionAfter", version),
                ("Axis", GhepKetQuaHoan.TrucTien), ("ReasonCode", GhepKetQuaHoan.LyDoKetQuaCong), ("ToStatus", (int)den),
                ("OccurredAtUtc", luc), ("CreationTime", luc)));
    }

    // ── NgayDemSuKien, LG1/LG2 ──────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(5, 100, 5, false)]      // ngày gốc mở
    [InlineData(10, 11, 10, true)]      // trong kỳ K, ghi đúng lúc chốt
    [InlineData(10, 12, 12, false)]     // sau chốt K, ngày ghi mở
    [InlineData(10, 20, 20, true)]      // sau chốt K, ngày ghi thuộc K2, ghi đúng lúc chốt K2
    [InlineData(10, 21, 21, false)]     // sau chốt K2: bên ghi phải gặp 0011
    public void NgayDemSuKien_du_nam_hang(int goc, int ghi, int ngay, bool thuocAnhChot)
    {
        DateOnly T(int n) => new(2026, 10, n > 28 ? 28 : n);
        // Mốc hệ thống tính theo số ngày kể từ 01/10 (100 = xa về sau).
        DateTime Moc(int n) => Luc(new DateOnly(2026, 10, 1).AddDays(n - 1), 9);
        var ky = new[] { Ky(T(9), T(11), Moc(11)), Ky(T(20), T(21), Moc(20)) };

        Assert.Equal(new NgayDem(T(ngay), thuocAnhChot), NgayDemSuKien.Tinh(T(goc), Moc(ghi), ky, 7));
    }

    [Fact]
    public void NgayDemSuKien_ngay_ghi_theo_gio_VN()
    {
        var ky = new[] { Ky(N, N, Luc(N.AddDays(1))) };

        // 17:30 UTC ngày N+1 là 00:30 ngày N+2 giờ VN.
        var moc = DateTime.SpecifyKind(N.AddDays(1).ToDateTime(new TimeOnly(17, 30)), DateTimeKind.Utc);

        Assert.Equal(new NgayDem(N.AddDays(2), false), NgayDemSuKien.Tinh(N, moc, ky, 7));
    }

    [Theory]
    [InlineData(60, 5, 10, 40, 25)]
    [InlineData(60, null, 10, 40, 30)]
    [InlineData(60, 5, null, 40, 35)]
    [InlineData(null, 5, 10, null, null)]
    public void TC33_lai_gop_1_va_2(int? giaVon, int? phiSan, int? phiShip, int? lg1, int? lg2)
    {
        static eCommerce.Kernel.Money.Money? M(int? x) => x is { } v ? eCommerce.Kernel.Money.Money.Vnd(v) : null;

        var mot = TinhLaiGop.LaiGop1(M(100)!, M(giaVon));

        Assert.Equal((M(lg1), M(lg2)), (mot, TinhLaiGop.LaiGop2(mot, M(phiSan), M(phiShip))));
    }

    // ── Hàm thuần tính ô ────────────────────────────────────────────────────────────────────────────

    private static DonKenh DonK(Guid id, decimal? cod = 0m, ReconciliationStatus doiSoat = ReconciliationStatus.Matched,
        string kenh = "web", Guid? shop = null)
        => new(id, kenh, shop, 0m, 0m, null, null, cod, doiSoat);

    private static IReadOnlyList<SoOKenh> TinhThuan(IReadOnlyList<DongFactKenh> dong, params DonKenh[] don)
        => TinhOKenh.Tinh(dong, don.ToDictionary(x => x.OrderId), [], [],
            new Dictionary<string, ChannelType> { ["web"] = ChannelType.OwnStorefront }, new HashSet<string>(),
            new eCommerce.Kernel.Money.RoundHalfAwayFromZeroPolicy());

    [Theory]
    [MemberData(nameof(BangCod))]
    public void TC57_co_COD_chua_doi_soat(int? cod, ReconciliationStatus trangThai, bool co)
    {
        var id = Guid.NewGuid();

        var o = Assert.Single(TinhThuan([new(id, "A", 1m, 100m, 0m, 0m)], DonK(id, cod, trangThai)));

        Assert.Equal(co, o.CodUnreconciled);
    }

    public static TheoryData<int?, ReconciliationStatus, bool> BangCod()
    {
        var bang = new TheoryData<int?, ReconciliationStatus, bool>();
        foreach (var cod in new int?[] { null, 0, 100_000 })
        {
            foreach (var t in Enum.GetValues<ReconciliationStatus>())
            {
                bang.Add(cod, t, cod != 0 && t is ReconciliationStatus.AwaitingReconcile or ReconciliationStatus.Mismatched);
            }
        }

        return bang;
    }

    [Fact]
    public void TC38_TC17_gia_von_lam_tron_mot_lan_o_dong__tong_thue_khong_lam_tron_lai()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        var o = Assert.Single(TinhThuan(
            [new(a, "A", 1m, 100m, 0.4m, 0.4m), new(a, "B", 1m, 100m, 0.4m, 0.4m), new(a, "C", 1m, 100m, 0.4m, 0.4m)], DonK(a)));
        var p = Assert.Single(TinhThuan([new(b, "A", 1000m, 2_000_000m, 0m, 1000.125m)], DonK(b)));

        Assert.Equal((300m, 1.2m), (o.GrossMargin1Amount, o.TaxAmount));
        Assert.Equal(2_000_000m - 1_000_125m, p.GrossMargin1Amount);
    }

    [Fact]
    public void Thieu_mot_dong_gia_von__hai_lai_gop_trong__AOV_lam_tron_4_so()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var o = Assert.Single(TinhThuan(
            [new(a, "A", 1m, 100m, 0m, 10m), new(b, "A", 1m, 0m, 0m, null), new(c, "A", 1m, 0m, 0m, 0m)], DonK(a), DonK(b), DonK(c)));

        Assert.Equal((true, (decimal?)null, (decimal?)null, (decimal?)33.3333m, 3),
            (o.CostMissing, o.GrossMargin1Amount, o.GrossMargin2Amount, o.AovAmount, o.RevenueOrderCount));
    }

    [Fact]
    public void Don_co_fact_ma_khong_doc_duoc__0005__kenh_ngoai_danh_muc__0001()
    {
        var a = Guid.NewGuid();

        var mo = Assert.Throws<BusinessException>(() => TinhThuan([new(a, "A", 1m, 1m, 0m, 0m)]));
        var la = Assert.Throws<BusinessException>(() => TinhThuan([new(a, "A", 1m, 1m, 0m, 0m)], DonK(a, kenh: "la")));

        Assert.Equal((ReportingErrorCodes.DongMoCoi, ReportingErrorCodes.NguonKhongHopLe), (mo.Code, la.Code));
    }

    // ── Bộ ghi ──────────────────────────────────────────────────────────────────────────────────────

    /// <summary>TC-15, 18, 31, 32, 41 (ii), 43, 49: nhiều kênh/shop cùng ngày; tổng bằng ô `DonHang` của `REP-002`.</summary>
    [Fact]
    public async Task O_ngay__nhom_tien_theo_kenh_shop__bang_REP002()
    {
        var bo = new Bo();
        var s1 = Guid.NewGuid();
        var s2 = Guid.NewGuid();
        var a = bo.TaoDon(Luc(N), dong: [("SKU-A", 2, 100_000m)], lam: d =>
        {
            d.SetDiscount(10_000m);
            d.SetTotals(0m, 30_000m);
            d.DatVanChuyen(phiShipThucTe: 15_000m, codAmount: 0m);
            d.Lines.Single().TaxAmount = 1_234.5m;
        });
        var b = bo.TaoDon(Luc(N), lam: d => d.DatVanChuyen(phiShipThucTe: 0m, codAmount: 0m));
        var c = bo.TaoDon(Luc(N));
        var e = bo.TaoDon(Luc(N), "shopee", s1, d =>
        {
            d.ChannelFeeAmount = 5_000m;
            d.DatVanChuyen(phiShipThucTe: 1_000m, codAmount: 100_000m);
        });
        var f = bo.TaoDon(Luc(N), "shopee", s2, d => d.DatVanChuyen(phiShipThucTe: 2_000m, codAmount: 0m));
        var g = bo.TaoDon(Luc(N), "shopee", null, d => d.DatVanChuyen(phiShipThucTe: 2_000m, codAmount: 0m));
        var gop = bo.TaoFact(N, 40_000m, a, b, c, e, f, g);

        Assert.Equal(4, await bo.GhiAsync(N));

        var web = bo.Lay(N, "web");
        Assert.Equal(
            (3, 4m, 3, 400_000m, 10_000m, 1_234.5m, 30_000m, (decimal?)null, (decimal?)null, 390_000m, (decimal?)130_000m),
            (web.GrossOrders, web.UnitsSold, web.RevenueOrderCount, web.GrossRevenueAmount, web.DiscountAmount, web.TaxAmount,
                web.ShippingCollectedAmount, web.ChannelFeeEstimatedAmount, web.ChannelFeeActualAmount, web.NetRevenueAmount, web.AovAmount));
        Assert.Equal(((decimal?)230_000m, (decimal?)215_000m, 1, 0, false, false),
            (web.GrossMargin1Amount, web.GrossMargin2Amount, web.ShippingFeeMissingCount, web.ChannelFeeMissingCount,
                web.SettlementPending, web.CostMissing));
        Assert.True(web.CodUnreconciled); // đơn C chưa biết COD và chờ đối soát
        var shop1 = bo.Lay(N, "shopee", s1);
        Assert.Equal(((decimal?)5_000m, (decimal?)null, true, true, 0, (decimal?)54_000m, "VND"),
            (shop1.ChannelFeeEstimatedAmount, shop1.ChannelFeeActualAmount, shop1.SettlementPending, shop1.CodUnreconciled,
                shop1.ChannelFeeMissingCount, shop1.GrossMargin2Amount, shop1.Currency));
        var shop2 = bo.Lay(N, "shopee", s2);
        Assert.Equal((1, (decimal?)null, true, false), (shop2.ChannelFeeMissingCount, shop2.ChannelFeeEstimatedAmount, shop2.SettlementPending, shop2.CodUnreconciled));
        Assert.Equal(0, bo.Lay(N, "shopee").ChannelFeeMissingCount);
        Assert.DoesNotContain(bo.O.TatCa, x => x.ChannelShopId == Guid.Empty);

        Assert.Equal(gop.Revenue, bo.O.TatCa.Sum(x => x.NetRevenueAmount));
        Assert.Equal(gop.ChannelFeeAmount, bo.O.TatCa.Sum(x => x.ChannelFeeEstimatedAmount ?? 0m));
        Assert.Equal(gop.ShippingFeeMissingCount, bo.O.TatCa.Sum(x => x.ShippingFeeMissingCount));
        Assert.Equal(gop.ChannelFeeMissingCount, bo.O.TatCa.Sum(x => x.ChannelFeeMissingCount));
        Assert.Equal(gop.Revenue - 7 * 40_000m - gop.ChannelFeeAmount - gop.ShippingFeeActualAmount, bo.O.TatCa.Sum(x => x.GrossMargin2Amount));

        // Chạy lại: thay cả ô, không nhân dòng; bộ ghi tự xin khoá ô.
        Assert.Equal(4, await bo.GhiAsync(N));
        Assert.Equal(4, bo.O.TatCa.Count);
        Assert.Equal([(RepProjection.HieuSuatKenh, N), (RepProjection.HieuSuatKenh, N)], bo.Khoa.O);
    }

    /// <summary>TC-16, TC-41 (i): nhóm đếm theo ngày sự kiện, tiền hoàn theo ngày ghi nhận; ô chỉ có một nhóm.</summary>
    [Fact]
    public async Task Nhom_dem_va_tien_hoan_theo_ngay_su_kien()
    {
        var bo = new Bo();
        var a = bo.TaoDon(Luc(N, 23.5));                              // 23:30 giờ VN
        var b = bo.TaoDon(Luc(N));
        var c = bo.TaoDon(Luc(N));
        var thieu = bo.TaoDon(Luc(N), lam: d => d.HuyDon(StatusActorType.Staff, Guid.NewGuid(), "X"));
        bo.Ghi(b, OrderAxis.Closure, 5, Luc(N.AddDays(2)));
        bo.Ghi(c, OrderAxis.Fulfillment, 8, Luc(N.AddDays(3)));
        var phieu = bo.TaoPhieu(a);
        bo.Hoan(phieu, 50_000m, Luc(N.AddDays(4)));
        bo.Hoan(bo.TaoPhieu(c), 1m, Luc(N.AddDays(4)), ReturnRefundMethod.Original, OrderRefundStatus.Processing);
        bo.TaoFact(N.AddDays(2), 0m, a);

        foreach (var i in Enumerable.Range(0, 5))
        {
            await bo.GhiAsync(N.AddDays(i));
        }

        static (int, int, int, int, decimal, decimal) Gon(RptChannelDailyPerformance x)
            => (x.GrossOrders, x.CancelledOrders, x.ReturnedOrders, x.RevenueOrderCount, x.NetRevenueAmount, x.RefundAmount);

        Assert.Equal((4, 0, 0, 0, 0m, 0m), Gon(bo.Lay(N, "web")));
        Assert.Equal((0, 1, 0, 1, 100_000m, 0m), Gon(bo.Lay(N.AddDays(2), "web")));
        Assert.Equal((0, 0, 1, 0, 0m, 0m), Gon(bo.Lay(N.AddDays(3), "web")));
        Assert.Equal((0, 0, 0, 0, 0m, 50_000m), Gon(bo.Lay(N.AddDays(4), "web")));
        Assert.Equal(4, bo.O.TatCa.Count);
        var chiDem = bo.Lay(N, "web");
        Assert.Equal(((decimal?)null, (decimal?)0m, (decimal?)0m, false, false),
            (chiDem.AovAmount, chiDem.GrossMargin1Amount, chiDem.GrossMargin2Amount, chiDem.CostMissing, chiDem.SettlementPending));
    }

    /// <summary>`D-720` (3): ngày hết cả fact lẫn sự kiện ⇒ ô bị xoá, ô ngày khác giữ nguyên.</summary>
    [Fact]
    public async Task Ngay_khong_con_nguon__o_bi_xoa()
    {
        var bo = new Bo();
        var a = bo.TaoDon(Luc(N.AddDays(-9)));
        bo.TaoFact(N, 0m, a);
        bo.TaoFact(N.AddDays(1), 0m, bo.TaoDon(Luc(N.AddDays(-9))));
        await bo.GhiAsync(N);
        await bo.GhiAsync(N.AddDays(1));
        foreach (var f in bo.Fact.TatCa.Where(x => x.BusinessDate == N).ToList())
        {
            await bo.Fact.DeleteAsync(x => x.Id == f.Id);
        }

        Assert.Equal(0, await bo.GhiAsync(N));
        Assert.Equal(N.AddDays(1), Assert.Single(bo.O.TatCa).BusinessDate);
    }

    /// <summary>`D-720` (6), TC-50 (iii): ngày của nhóm tiền là ngày của fact, không đọc cờ mốc giao, không suy từ ngày tạo.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ngay_cua_nhom_tien_la_ngay_cua_fact(bool theoMocGiao)
    {
        var bo = new Bo();
        bo.TuyChon.DonHangTheoMocGiao = theoMocGiao;
        bo.TaoFact(N.AddDays(2), 0m, bo.TaoDon(Luc(N)));

        await bo.GhiAsync(N);
        await bo.GhiAsync(N.AddDays(2));

        Assert.Equal((1, 0), (bo.Lay(N, "web").GrossOrders, bo.Lay(N, "web").RevenueOrderCount));
        Assert.Equal((0, 1), (bo.Lay(N.AddDays(2), "web").GrossOrders, bo.Lay(N.AddDays(2), "web").RevenueOrderCount));
    }

    /// <summary>TC-41 (iii): ô của ngày đã chốt tính lại vẫn đếm sự kiện của ảnh chốt; sự kiện ghi sau chốt dời sang ngày ghi.</summary>
    [Fact]
    public async Task Ngay_da_chot__tinh_lai_van_dem_su_kien_cua_anh_chot()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(N));
        bo.Ghi(don, OrderAxis.Closure, 5, Luc(N, 11));
        var tre = bo.TaoDon(Luc(N.AddDays(-9)));
        var d = new OrderStatusHistory(Guid.NewGuid(), tre.Id, "Closure", 0, 5, StatusActorType.SystemJob, null, "X", null, 1, Luc(N, 12));
        Dat(d, "CreationTime", Luc(N.AddDays(5)));
        bo.LichSu.Them(d);
        var ky = new[] { Ky(N, N, Luc(N.AddDays(1))) };

        var trongKy = Assert.Single(await bo.Nguon().TinhAsync(N, ky));
        var sauChot = Assert.Single(await bo.Nguon().TinhAsync(N.AddDays(5), ky));

        Assert.Equal((1, 1), (trongKy.GrossOrders, trongKy.CancelledOrders));
        Assert.Equal((0, 1), (sauChot.GrossOrders, sauChot.CancelledOrders));
    }

    [Fact]
    public async Task Ghi_ngay_da_chot__0011__khong_doi_o()
    {
        var bo = new Bo();
        bo.TaoDon(Luc(N));
        await bo.GhiAsync(N);
        bo.TaoDon(Luc(N));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(N, Ky(N, N, Luc(N.AddDays(1)))));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(1, Assert.Single(bo.O.TatCa).GrossOrders);
    }

    [Fact]
    public async Task Su_kien_qua_mot_trang__dem_du()
    {
        var bo = new Bo();
        foreach (var i in Enumerable.Range(0, 5001))
        {
            var don = new Order(Guid.NewGuid(), "P" + i, "web");
            Dat(don, "CreationTime", Luc(N).AddSeconds(i));
            bo.Don.Them(don);
        }

        Assert.Equal(5001, Assert.Single(await bo.Nguon().TinhAsync(N, [])).GrossOrders);
    }

    /// <summary>`D-747` ⑥: SKU đã phân loại không đếm; SKU chỉ có ĐVT (không có biến thể) đếm MỘT lần dù ở hai đơn.</summary>
    [Fact]
    public async Task TC57_so_SKU_chua_phan_loai_thue()
    {
        var bo = new Bo();
        var v = new ProductVariant(Guid.NewGuid(), "DA-PHAN-LOAI", 1m);
        bo.BienThe.Them(v);
        var c = new TaxClassification(Guid.NewGuid(), TaxClassificationTargetType.Sku, v.Id, "VAT10", false, new DateOnly(2026, 1, 1));
        c.Approve(Guid.NewGuid(), DateTime.UtcNow);
        bo.PhanLoai.Them(c);
        var a = bo.TaoDon(Luc(N), dong: [("DA-PHAN-LOAI", 1, 1m), ("CHI-DVT", 1, 1m)]);
        var b = bo.TaoDon(Luc(N), dong: [("CHI-DVT", 1, 1m)]);
        bo.TaoFact(N, 0m, a, b);

        await bo.GhiAsync(N);

        Assert.Equal(1, bo.Lay(N, "web").UnclassifiedTaxSkuCount);
    }

    [Fact]
    public async Task Don_khac_VND__cong_nguyen_so_va_Warning()
    {
        var bo = new Bo();
        bo.TaoFact(N, 0m, bo.TaoDon(Luc(N), lam: d => d.Currency = "USD"));

        await bo.GhiAsync(N);

        Assert.Equal((100_000m, "VND"), (bo.Lay(N, "web").NetRevenueAmount, bo.Lay(N, "web").Currency));
        Assert.Contains(bo.LogNguon.Dong, x => x.Muc == LogLevel.Warning && x.Noi.Contains("USD"));
    }

    // ── Ca phản biện của `qa` ───────────────────────────────────────────────────────────────────────

    /// <summary>TC-16 (i)(ii)(iv): tiền hoàn qua cổng vào ngày CÓ KẾT QUẢ, không vào ngày gửi lệnh; không trừ vào doanh thu ròng, lãi gộp.</summary>
    [Fact]
    public async Task TC16_tien_hoan_qua_cong_vao_ngay_co_ket_qua__khong_tru_doanh_thu()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(N));
        bo.TaoFact(N.AddDays(1), 40_000m, don);
        var phieu = bo.TaoPhieu(don);
        var lan = bo.Hoan(phieu, 30_000m, Luc(N), ReturnRefundMethod.Original, OrderRefundStatus.Processing);
        await bo.GhiAsync(N);
        Dat(lan, "Status", OrderRefundStatus.Succeeded);
        bo.KetQua(phieu, Luc(N.AddDays(1)));

        // Kỳ ngày gửi lệnh đã chốt trước khi có kết quả: tiền vào ngày kết quả, ô đã chốt đứng yên.
        await bo.GhiAsync(N.AddDays(1), Ky(N, N, Luc(N, 12)));

        Assert.Equal((1, 0m), (bo.Lay(N, "web").GrossOrders, bo.Lay(N, "web").RefundAmount));
        var o = bo.Lay(N.AddDays(1), "web");
        Assert.Equal((30_000m, 100_000m, (decimal?)60_000m, (decimal?)60_000m),
            (o.RefundAmount, o.NetRevenueAmount, o.GrossMargin1Amount, o.GrossMargin2Amount));
    }

    /// <summary>Ô kênh sàn chỉ có số đếm, hoặc chỉ có tiền hoàn, không có gì chờ đối soát sàn.</summary>
    [Fact]
    public async Task Kenh_san_khong_co_nhom_tien__SettlementPending_tat()
    {
        var bo = new Bo();
        var chiDem = Guid.NewGuid();
        var chiHoan = Guid.NewGuid();
        bo.TaoDon(Luc(N), "shopee", chiDem);
        bo.Hoan(bo.TaoPhieu(bo.TaoDon(Luc(N.AddDays(-9)), "shopee", chiHoan)), 10_000m, Luc(N));

        await bo.GhiAsync(N);

        var a = bo.Lay(N, "shopee", chiDem);
        var b = bo.Lay(N, "shopee", chiHoan);
        Assert.Equal((1, 0m, false, false), (a.GrossOrders, a.RefundAmount, a.SettlementPending, a.CodUnreconciled));
        Assert.Equal((0, 10_000m, false, false), (b.GrossOrders, b.RefundAmount, b.SettlementPending, b.CodUnreconciled));
    }

    /// <summary>Net 0,0005 trên 2 đơn = 0,00025 ⇒ làm tròn xa số 0 là 0,0003; làm tròn chẵn sẽ ra 0,0002.</summary>
    [Fact]
    public void AOV_nua_don_vi_cuoi__lam_tron_xa_so_0()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        var o = Assert.Single(TinhThuan([new(a, "A", 1m, 0.0005m, 0m, 0m), new(b, "A", 1m, 0m, 0m, 0m)], DonK(a), DonK(b)));

        Assert.Equal((0.0005m, 2, (decimal?)0.0003m), (o.NetRevenueAmount, o.RevenueOrderCount, o.AovAmount));
    }

    [Theory]
    [InlineData(true)]  // chỉ sự kiện đếm
    [InlineData(false)] // chỉ tiền hoàn
    public async Task Kenh_ngoai_danh_muc_o_nhom_khong_co_tien_hang__0001(bool chiDem)
    {
        var bo = new Bo();
        if (chiDem)
        {
            bo.TaoDon(Luc(N), "la");
        }
        else
        {
            bo.Hoan(bo.TaoPhieu(bo.TaoDon(Luc(N.AddDays(-9)), "la")), 10_000m, Luc(N));
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(N));

        Assert.Equal((ReportingErrorCodes.NguonKhongHopLe, (object)"la"), (loi.Code, loi.Data["kenh"]));
        Assert.Empty(bo.O.TatCa);
    }

    /// <summary>TC-57 thuế (iii), `D-747` (5): thiếu biểu thuế ⇒ ngoại lệ ra ngoài, không ghi `0`, ô cũ giữ nguyên.</summary>
    [Fact]
    public async Task TC57_ngay_khong_co_bieu_thue__Tax0002__o_khong_doi()
    {
        var bo = new Bo();
        bo.BienThe.Them(new ProductVariant(Guid.NewGuid(), "SKU-A", 1m));
        bo.TaoFact(N, 0m, bo.TaoDon(Luc(N)));
        await bo.GhiAsync(N);
        bo.TaoDon(Luc(N));
        await bo.BieuThue.DeleteAsync(x => true);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(N));

        Assert.Equal("eCommerce:Tax:0002", loi.Code);
        var o = Assert.Single(bo.O.TatCa);
        Assert.Equal((1, 1), (o.GrossOrders, o.UnclassifiedTaxSkuCount));
    }

    /// <summary>`D-579` (2): đọc nguồn SAU khi giữ khoá ô.</summary>
    [Fact]
    public async Task Doc_nguon_sau_khi_giu_khoa_o()
    {
        var bo = new Bo();
        bo.Khoa.KhiGiu = () => bo.TaoDon(Luc(N));

        await bo.GhiAsync(N);

        Assert.Equal(1, bo.Lay(N, "web").GrossOrders);
    }

    /// <summary>Cổng đơn nhận tối đa 1000 id mỗi lần.</summary>
    [Fact]
    public async Task Hon_1000_don_co_fact__tra_theo_lo()
    {
        var bo = new Bo();
        var don = Enumerable.Range(0, 1001).Select(_ => bo.TaoDon(Luc(N))).ToArray();
        bo.TaoFact(N, 0m, don);

        await bo.GhiAsync(N);

        Assert.Equal(1001, bo.Lay(N, "web").RevenueOrderCount);
    }

    /// <summary>Số cấp đơn cộng MỘT lần cho đơn nhiều dòng.</summary>
    [Fact]
    public async Task Don_nhieu_dong__so_cap_don_cong_mot_lan()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(N), lam: d =>
        {
            d.SetDiscount(10_000m);
            d.SetTotals(0m, 30_000m);
        }, dong: [("A", 1, 50_000m), ("B", 1, 30_000m), ("C", 1, 20_000m)]);
        bo.TaoFact(N, 0m, don);

        await bo.GhiAsync(N);

        var o = bo.Lay(N, "web");
        Assert.Equal((1, 3m, 100_000m, 10_000m, 30_000m, 1, (decimal?)90_000m),
            (o.RevenueOrderCount, o.UnitsSold, o.GrossRevenueAmount, o.DiscountAmount, o.ShippingCollectedAmount,
                o.ShippingFeeMissingCount, o.AovAmount));
    }

    /// <summary>Kênh chỉ lấy doanh thu nguồn `DonHang`: fact bán lẻ tại quầy cùng ngày không vào ô.</summary>
    [Fact]
    public async Task Fact_ban_le_cung_ngay__khong_vao_o_kenh()
    {
        var bo = new Bo();
        bo.TaoFact(N, 0m, bo.TaoDon(Luc(N)));
        bo.Fact.Them(Dong<RptFactSalesLine>(("Nguon", NguonBaoCao.BanLe), ("BusinessDate", N), ("DocumentId", Guid.NewGuid()),
            ("Sku", "POS"), ("Quantity", 1m), ("LineAmount", 999m), ("VatAmount", 0m)));

        await bo.GhiAsync(N);

        Assert.Equal(100_000m, Assert.Single(bo.O.TatCa).NetRevenueAmount);
    }

    // ── Tiền hoàn: UoW và khoản hỏng (`D-748`, `D-749`, `D-750`) ────────────────────────────────────

    [Fact]
    public async Task Doc_tien_hoan_mo_UoW_long_RepeatableRead()
    {
        var bo = new Bo();

        await new DocTienHoan(bo.Cong, bo.Uow, bo.LogHoan).DocAsync(Luc(N), Luc(N.AddDays(1)));

        Assert.Equal((true, true), Assert.Single(bo.Uow.LanBegin));
        Assert.Equal(IsolationLevel.RepeatableRead, Assert.Single(bo.Uow.Uows).Options.IsolationLevel);
    }

    public enum Hong
    {
        MatLanHoan,
        MatDongKetQua,
        MatPhieu,
        MatDon
    }

    /// <summary>`D-748`/`D-749`/`D-750` ⑥ (iii): ô không ghi, `lyDo` đúng, log Error; khôi phục ⇒ đúng tiền, đúng shop.</summary>
    [Theory]
    [InlineData(Hong.MatLanHoan, "không ghép được kết quả hoàn")]
    [InlineData(Hong.MatDongKetQua, "không ghép được kết quả hoàn")]
    [InlineData(Hong.MatPhieu, "không đọc được phiếu trả")]
    [InlineData(Hong.MatDon, "không đọc được đơn")]
    public async Task Khoan_hoan_hong__0005_dung_lyDo__khoi_phuc_thi_ghi_dung(Hong hong, string lyDo)
    {
        var bo = new Bo();
        var shop = Guid.NewGuid();
        var don = bo.TaoDon(Luc(N.AddDays(-9)), "shopee", shop);
        var phieu = bo.TaoPhieu(don);
        var lan = bo.Hoan(phieu, 70_000m, Luc(N), ReturnRefundMethod.Original);
        bo.KetQua(phieu, Luc(N, 11));
        var dongKetQua = bo.LichSuPhieu.TatCa.Single();
        bo.Hoan(phieu, 1m, Luc(N.AddDays(30)), ReturnRefundMethod.Original, OrderRefundStatus.Failed, lan: 2);
        bo.TaoDon(Luc(N));
        await bo.GhiAsync(N);
        var truoc = bo.O.TatCa.Count;

        switch (hong)
        {
            case Hong.MatLanHoan: await bo.Lan.DeleteAsync(x => x.Id == lan.Id); break;
            case Hong.MatDongKetQua: await bo.LichSuPhieu.DeleteAsync(x => x.Id == dongKetQua.Id); break;
            case Hong.MatPhieu: await bo.Phieu.DeleteAsync(x => x.Id == phieu.Id); break;
            default: await bo.Don.DeleteAsync(x => x.Id == don.Id); break;
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.GhiAsync(N));

        Assert.Equal(ReportingErrorCodes.DongMoCoi, loi.Code);
        Assert.Equal((lyDo, (object)phieu.Id, hong == Hong.MatLanHoan ? (object)string.Empty : lan.Id),
            (loi.Data["lyDo"], loi.Data["ReturnId"], loi.Data["RefundId"]));
        Assert.Contains(bo.LogHoan.Dong, x => x.Muc == LogLevel.Error && x.Noi.Contains(lyDo) && x.Noi.Contains(phieu.Id.ToString()));
        Assert.Equal(truoc, bo.O.TatCa.Count);
        Assert.Equal(70_000m, bo.Lay(N, "shopee", shop).RefundAmount);

        switch (hong)
        {
            case Hong.MatLanHoan: bo.Lan.Them(lan); break;
            case Hong.MatDongKetQua: bo.LichSuPhieu.Them(dongKetQua); break;
            case Hong.MatPhieu: bo.Phieu.Them(phieu); break;
            default: bo.Don.Them(don); break;
        }

        await bo.GhiAsync(N);

        Assert.Equal(70_000m, bo.Lay(N, "shopee", shop).RefundAmount);
        Assert.DoesNotContain(bo.O.TatCa, x => x.ChannelCode == "shopee" && x.ChannelShopId is null);
    }

    /// <summary>`D-750` (3): đơn đọc được mà không có shop không phải lỗi, tiền vào ô shop trống.</summary>
    [Fact]
    public async Task Don_khong_co_shop__khong_nem()
    {
        var bo = new Bo();
        bo.Hoan(bo.TaoPhieu(bo.TaoDon(Luc(N.AddDays(-9)), "shopee")), 70_000m, Luc(N));

        await bo.GhiAsync(N);

        Assert.Equal(70_000m, bo.Lay(N, "shopee").RefundAmount);
    }

    /// <summary>`D-748` ⑥ (i): dòng thành công (đủ hoặc một phần) mà 0 lần hoàn ⇒ đúng một dòng; chỉ có dòng hỏng ⇒ không trả gì.</summary>
    [Theory]
    [InlineData(ReturnRefundStatus.Succeeded, 1)]
    [InlineData(ReturnRefundStatus.Pending, 1)]
    [InlineData(ReturnRefundStatus.Failed, 0)]
    [InlineData(ReturnRefundStatus.Unknown, 0)]
    public async Task Cong__co_dong_ket_qua_ma_khong_con_lan_hoan(ReturnRefundStatus den, int soDong)
    {
        var bo = new Bo();
        var shop = Guid.NewGuid();
        var don = bo.TaoDon(Luc(N.AddDays(-9)), "shopee", shop);
        var phieu = bo.TaoPhieu(don);
        bo.KetQua(phieu, Luc(N), den);
        bo.KetQua(phieu, Luc(N, 12), den, version: 6);

        var kq = await bo.Cong.GetRefundsAsync(Luc(N, 0), Luc(N.AddDays(1), 0));

        Assert.Equal(soDong, kq.Count);
        Assert.All(kq, x => Assert.Equal(
            ((Guid?)null, phieu.Id, (Guid?)don.Id, "shopee", (Guid?)shop, 0m, "VND", (DateTime?)null, (DateTime?)null),
            (x.RefundId, x.ReturnId, x.OrderId, x.ChannelCode, x.ChannelShopId, x.Amount, x.Currency, x.OccurredAtUtc, x.RecordedAtUtc)));
        Assert.Empty(await bo.Cong.GetRefundsAsync(Luc(N.AddDays(1), 0), Luc(N.AddDays(2), 0)));
    }

    /// <summary>`D-749` ⑥ (i)(ii): không đọc được phiếu ⇒ vẫn trả dòng ở đúng ngày, ngày khác không có gì.</summary>
    [Fact]
    public async Task Cong__khong_doc_duoc_phieu__van_tra_dong__hai_moc_trong()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(N.AddDays(-9)));
        var tay = bo.TaoPhieu(don);
        var lan = bo.Hoan(tay, 10m, Luc(N));
        var trong = bo.TaoPhieu(don);
        bo.KetQua(trong, Luc(N));
        await bo.Phieu.DeleteAsync(x => x.Id == tay.Id);
        await bo.Phieu.DeleteAsync(x => x.Id == trong.Id);

        var kq = await bo.Cong.GetRefundsAsync(Luc(N, 0), Luc(N.AddDays(1), 0));

        Assert.Equal(2, kq.Count);
        var coLan = Assert.Single(kq, x => x.ReturnId == tay.Id);
        Assert.Equal(((Guid?)lan.Id, (Guid?)null, (string?)null, 10m, "VND", (DateTime?)null, (DateTime?)null),
            (coLan.RefundId, coLan.OrderId, coLan.ChannelCode, coLan.Amount, coLan.Currency, coLan.OccurredAtUtc, coLan.RecordedAtUtc));
        var khongLan = Assert.Single(kq, x => x.ReturnId == trong.Id);
        Assert.Equal(((Guid?)null, (Guid?)null, (string?)null, 0m, (DateTime?)null),
            (khongLan.RefundId, khongLan.OrderId, khongLan.Currency, khongLan.Amount, khongLan.RecordedAtUtc));
        Assert.Empty(await bo.Cong.GetRefundsAsync(Luc(N.AddDays(1), 0), Luc(N.AddDays(2), 0)));
    }

    /// <summary>`D-750`: không đọc được đơn ⇒ giữ `OrderId`, kênh và shop trống, không lùi về kênh của phiếu.</summary>
    [Fact]
    public async Task Cong__khong_doc_duoc_don__khong_suy_kenh_tu_phieu()
    {
        var bo = new Bo();
        var don = bo.TaoDon(Luc(N.AddDays(-9)));
        bo.Hoan(bo.TaoPhieu(don), 10m, Luc(N));
        await bo.Don.DeleteAsync(x => x.Id == don.Id);

        var x = Assert.Single(await bo.Cong.GetRefundsAsync(Luc(N, 0), Luc(N.AddDays(1), 0)));

        Assert.Equal(((Guid?)don.Id, (string?)null, (Guid?)null, 10m, (DateTime?)null, (DateTime?)null),
            (x.OrderId, x.ChannelCode, x.ChannelShopId, x.Amount, x.OccurredAtUtc, x.RecordedAtUtc));
    }

    /// <summary>`REP-003-arch` §5.5: đúng MỘT tệp của `Reporting` gọi cổng tiền hoàn.</summary>
    [Fact]
    public void Chi_mot_tep_cua_Reporting_goi_GetRefundsAsync()
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);
        while (goc is not null && !File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
        {
            goc = goc.Parent;
        }

        var tep = Directory.EnumerateFiles(Path.Combine(goc!.FullName, "modules", "Reporting"), "*.cs", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(x => File.ReadAllText(x).Contains("GetRefundsAsync(", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["DocTienHoan.cs"], tep);
    }
}

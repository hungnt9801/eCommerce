using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.SettingManagement;
using Volo.Abp.Timing;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` lát 2c2 (`D-686`, `REP-002-arch` §5.3, §5.4) — lượt tự động đọc lại 3 ngày, chạy qua <see cref="ReportingAggregationWorker"/>
/// thật trên PostgreSQL. Lượt tự động luôn tính tới hôm nay thật, nên mỗi ca dùng một tenant mới thay cho ngày riêng. Tệp này biên dịch
/// được trên code trước lát 2c2: TC-88 và cả ba vế TC-94 phải đỏ ở đó.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    /// <summary>Hôm nay theo giờ VN. Sát nửa đêm thì chờ qua ngày mới, để dữ liệu gieo và lượt job cùng thấy một ngày.</summary>
    private async Task<DateOnly> HomNayAsync()
    {
        var dongHo = ha.Di.GetRequiredService<IClock>();
        var gioLech = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value.GioLechUtc;
        var bayGio = dongHo.Now.ToUniversalTime();
        var conLai = NgayKinhDoanh.KetThucUtc(NgayKinhDoanh.TuUtc(bayGio, gioLech), gioLech) - bayGio;

        if (conLai < TimeSpan.FromMinutes(1))
        {
            await Task.Delay(conLai + TimeSpan.FromSeconds(1));
        }

        return NgayKinhDoanh.TuUtc(dongHo.Now.ToUniversalTime(), gioLech);
    }

    /// <summary>Hoá đơn 100.000 tạo lúc 10:00 giờ VN của ngày.</summary>
    private async Task<Guid> HoaDonAsync(Guid? tenant, DateOnly ngay)
    {
        var id = Guid.NewGuid();

        // Dựng TRONG ngữ cảnh tenant: constructor của entity ABP lấy `TenantId` từ ngữ cảnh hiện tại.
        await TrongUowAsync(async sp =>
        {
            var hoaDon = new RetailBill(id, "R2C2-" + id.ToString("N")[..16], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            hoaDon.HoanTat(
                [new RetailBillLine(Guid.NewGuid(), id, "R2C2-SKU", 1m, 100_000m)],
                [new RetailBillPayment(Guid.NewGuid(), id, RetailPaymentMethod.Cash, 100_000m)]);

            await sp.GetRequiredService<IRepository<RetailBill, Guid>>().InsertAsync(hoaDon);
            await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().InsertManyAsync(hoaDon.Lines);
            return true;
        }, tenant);

        await SuaAsync("""update "PosRetailBills" set "CreationTime" = $2 where "Id" = $1""",
            id, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
        return id;
    }

    private async Task<Guid> DonAsync(Guid tenant, DateOnly ngay, decimal gia = 100_000m)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var don = new Order(id, "R2C2-" + id.ToString("N")[..16], "web");
            don.AddLine(Guid.NewGuid(), "R2C2-DON", 1, gia);
            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don);
            return true;
        }, tenant);

        await SuaAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""",
            id, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
        await GiaoNeuCoBatAsync(tenant, id, ngay);
        return id;
    }

    private Task LuotTuDongAsync(Guid tenant) => LuotCuaTenantAsync(tenant);

    private Task<KetQuaTongHopDto> TongHopTayAsync(Guid tenant, DateOnly tu, DateOnly den)
        => TrongUowAsync(sp => sp.GetRequiredService<TongHopBaoCaoService>().ChayAsync(tu, den, ghiAnhTonKho: false), tenant);

    /// <summary>Dòng `RepRunLog` của các lượt tự động, theo thứ tự ghi.</summary>
    private Task<List<RepRunLog>> NhatKyLuotAsync(Guid tenant)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<RepRunLog, Guid>>()
                .GetListAsync(x => x.JobName == RepRunLog.TenJob.Aggregate))
            .OrderBy(x => x.CreationTime).ToList(), tenant);

    private async Task<(DateOnly? Ngay, DateTime? Luc)> MocAsync(Guid tenant)
    {
        var moc = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptWatermark, Guid>>()
            .GetListAsync(x => x.Nguon != NguonBaoCao.TonKho), tenant);

        Assert.Equal(2, moc.Count);
        Assert.Equal(moc[0].LastAggregatedDate, moc[1].LastAggregatedDate);
        Assert.Equal(moc[0].LastRunAtUtc, moc[1].LastRunAtUtc);
        return (moc[0].LastAggregatedDate, moc[0].LastRunAtUtc);
    }

    private Task<List<RptFactSalesLine>> FactAsync(Guid tenant)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetListAsync(), tenant);

    /// <summary>Doanh thu đã gộp theo ô.</summary>
    private Task<Dictionary<(DateOnly, NguonBaoCao), decimal>> OAsync(Guid tenant)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().GetListAsync())
            .ToDictionary(x => (x.BusinessDate, x.Nguon), x => x.Revenue), tenant);

    private Task<List<RptAggDailySales>> GopAsync(Guid tenant)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().GetListAsync(), tenant);

    private Task ChotKyAsync(Guid? tenant, DateOnly tu, DateOnly den)
        => TrongUowAsync(async sp =>
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, LyDoChot, "r2c2-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), LyDoChot);
            ky.Chot(new string('a', 64), Guid.NewGuid(), DateTime.UtcNow);
            await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().InsertAsync(ky);
            return true;
        }, tenant);

    private static void KiemNhatKy(RepRunLog x, DateOnly tu, DateOnly den, int soCuaSo, long soDong)
        => Assert.Equal(
            (RepRunStatus.Succeeded, RepProjection.BanHang, tu, den, soCuaSo, soCuaSo, soDong),
            (x.Status, x.Projection, x.FromDate, x.ToDate, x.WindowsTotal, x.WindowsDone, x.RowsWritten));

    // ═════════════════════════ TC-88 + ba ca "qua worker" ═════════════════════════

    /// <summary>Đỏ trên code trước lát 2c2: lượt sau thấy `mốc + 1 &gt; hôm nay` nên không đọc gì. Chỉ hôm nay đổi ⇒ một cửa sổ.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_hoa_don_ban_sau_luot_dau_cua_ngay__vao_o_hom_nay__WindowsTotal_1(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay);
        await HoaDonAsync(tenant, homNay.AddDays(-1));
        await LuotTuDongAsync(tenant);
        var luotDau = await MocAsync(tenant);

        await HoaDonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        var o = await OAsync(tenant);
        Assert.Equal((200_000m, 100_000m), (o[(homNay, NguonBaoCao.BanLe)], o[(homNay.AddDays(-1), NguonBaoCao.BanLe)]));

        var nhatKy = await NhatKyLuotAsync(tenant);
        Assert.Equal(2, nhatKy.Count);
        KiemNhatKy(nhatKy[0], homNay.AddDays(-1), homNay, 2, 2);
        KiemNhatKy(nhatKy[1], homNay, homNay, 1, 2);
        Assert.True((await MocAsync(tenant)).Luc > luotDau.Luc);
    }

    /// <summary>Chứng từ của hôm qua phát sinh sau lượt cuối của hôm qua cũng vào. Ngày đầu và ngày cuối của khoảng đổi ⇒ ba cửa sổ.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_chung_tu_muon_cua_ngay_dau_khoang_va_hom_nay__WindowsTotal_3_du_chi_ghi_hai_o(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay.AddDays(-1));
        await LuotTuDongAsync(tenant);
        var factCu = Assert.Single(await FactAsync(tenant));

        await HoaDonAsync(tenant, homNay.AddDays(-2));
        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        var o = await OAsync(tenant);
        Assert.Equal(
            (100_000m, 100_000m, 100_000m),
            (o[(homNay.AddDays(-2), NguonBaoCao.BanLe)], o[(homNay.AddDays(-1), NguonBaoCao.BanLe)], o[(homNay, NguonBaoCao.DonHang)]));

        var nhatKy = await NhatKyLuotAsync(tenant);
        Assert.Equal(2, nhatKy.Count);
        KiemNhatKy(nhatKy[1], homNay.AddDays(-2), homNay, 3, 2);
        Assert.Contains(await FactAsync(tenant), x => x.Id == factCu.Id);   // ngày giữa không bị ghi lại
    }

    /// <summary>
    /// Dữ liệu không đổi ⇒ 0 dòng log mới, từng dòng fact giữ nguyên Id, mốc chạy vẫn tiến. Đơn giá lẻ 4 chữ số: DB làm tròn cột fact về 2,
    /// nên so số chưa làm tròn thì ô này bị ghi lại ở mọi nhịp.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_khong_o_nao_doi__0_dong_RepRunLog__fact_giu_Id__LastRunAtUtc_van_tien(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay);
        await DonAsync(tenant, homNay.AddDays(-1), 1000.1254m);
        await LuotTuDongAsync(tenant);
        var (fact, moc) = (await FactAsync(tenant), await MocAsync(tenant));
        Assert.Equal(2, fact.Count);

        await LuotTuDongAsync(tenant);

        Assert.Equal(fact.Select(x => x.Id).Order(), (await FactAsync(tenant)).Select(x => x.Id).Order());
        Assert.Single(await NhatKyLuotAsync(tenant));
        var mocSau = await MocAsync(tenant);
        Assert.Equal(homNay, mocSau.Ngay);
        Assert.True(mocSau.Luc > moc.Luc);
    }

    /// <summary>
    /// `D-711`: job chạy lần cuối ở ngày D, bán thêm trong D, lượt kế tiếp ở D+3. Đồng hồ thật nên "lượt ở D" là gọi tay một khoảng kết
    /// thúc ở D (đặt mốc = D).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_job_nghi_3_ngay__hoa_don_ban_sau_luot_cuoi_cua_ngay_moc__vao_o_ngay_moc(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngayMoc = homNay.AddDays(-3);
        await HoaDonAsync(tenant, ngayMoc);
        await TongHopTayAsync(tenant, homNay.AddDays(-29), ngayMoc);
        Assert.Equal(ngayMoc, (await MocAsync(tenant)).Ngay);

        await HoaDonAsync(tenant, ngayMoc);
        await LuotTuDongAsync(tenant);

        Assert.Equal(200_000m, (await OAsync(tenant))[(ngayMoc, NguonBaoCao.BanLe)]);
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
    }

    // ═════════════════════════ TC-82 ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC82_chi_o_DonHang_doi__fact_va_o_gop_BanLe_cung_ngay_giu_nguyen(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay);
        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);
        var quay = Assert.Single(await FactAsync(tenant), x => x.Nguon == NguonBaoCao.BanLe);
        var gopQuay = Assert.Single(await GopAsync(tenant), x => x.Nguon == NguonBaoCao.BanLe);

        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        var fact = await FactAsync(tenant);
        Assert.Equal(quay.Id, Assert.Single(fact, x => x.Nguon == NguonBaoCao.BanLe).Id);
        Assert.Equal(gopQuay.Id, Assert.Single(await GopAsync(tenant), x => x.Nguon == NguonBaoCao.BanLe).Id);
        Assert.Equal(2, fact.Count(x => x.Nguon == NguonBaoCao.DonHang));
        var o = await OAsync(tenant);
        Assert.Equal((100_000m, 200_000m), (o[(homNay, NguonBaoCao.BanLe)], o[(homNay, NguonBaoCao.DonHang)]));
        KiemNhatKy((await NhatKyLuotAsync(tenant))[1], homNay, homNay, 1, 2);
    }

    // ═════════════════════════ TC-89 — kỳ đã chốt ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_chot_ky_roi_chay_ngay_dau_ky_moi__Succeeded__o_da_chot_khong_doi(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay.AddDays(-2));
        await DonAsync(tenant, homNay.AddDays(-1));
        await LuotTuDongAsync(tenant);
        var daChot = (await FactAsync(tenant)).Select(x => x.Id).Order().ToList();
        var gopDaChot = (await GopAsync(tenant)).Select(x => x.Id).Order().ToList();
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-1));

        await HoaDonAsync(tenant, homNay.AddDays(-1));   // commit sau lúc chốt (K8): không được làm đổi số của kỳ
        await HoaDonAsync(tenant, homNay);
        using var boO = NgheBoO();
        await LuotTuDongAsync(tenant);

        Assert.Single(boO.Dong);
        var nhatKy = await NhatKyLuotAsync(tenant);
        Assert.Equal(2, nhatKy.Count);
        KiemNhatKy(nhatKy[1], homNay, homNay, 1, 1);
        Assert.Equal(daChot, (await FactAsync(tenant)).Where(x => x.BusinessDate < homNay).Select(x => x.Id).Order());
        Assert.False((await OAsync(tenant)).ContainsKey((homNay.AddDays(-1), NguonBaoCao.BanLe)));
        Assert.Equal(gopDaChot, (await GopAsync(tenant)).Where(x => x.BusinessDate < homNay).Select(x => x.Id).Order());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_ngay_tu_moc_cong_1_thuoc_ky_DaChot__van_0011__moc_giu_nguyen(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await TongHopTayAsync(tenant, homNay.AddDays(-29), homNay.AddDays(-2));   // mốc = hôm nay − 2
        await ChotKyAsync(tenant, homNay.AddDays(-1), homNay.AddDays(-1));
        await HoaDonAsync(tenant, homNay);

        await LuotTuDongAsync(tenant);

        var loi = Assert.Single(await NhatKyLuotAsync(tenant));
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KyDaChot), (loi.Status, loi.LastErrorCode));
        Assert.Empty(await FactAsync(tenant));
        Assert.Equal(homNay.AddDays(-2), (await MocAsync(tenant)).Ngay);
    }

    /// <summary>`D-711` (1): ngày của mốc đã chốt kỳ thì bỏ ô (đọc lại), không `0011`.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_ky_chot_chua_ngay_cua_moc__job_nghi_3_ngay__mot_log_bo_o__khong_0011(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngayMoc = homNay.AddDays(-3);
        await HoaDonAsync(tenant, ngayMoc);
        await TongHopTayAsync(tenant, homNay.AddDays(-29), ngayMoc);
        var daChot = Assert.Single(await FactAsync(tenant)).Id;
        await ChotKyAsync(tenant, homNay.AddDays(-20), ngayMoc);
        await HoaDonAsync(tenant, ngayMoc);
        await HoaDonAsync(tenant, homNay);

        using var boO = NgheBoO();
        await LuotTuDongAsync(tenant);

        KiemNhatKy(Assert.Single(await NhatKyLuotAsync(tenant)), homNay, homNay, 1, 1);
        Assert.Contains(ngayMoc.ToString("yyyy-MM-dd"), Assert.Single(boO.Dong), StringComparison.Ordinal);
        Assert.Equal(100_000m, (await OAsync(tenant))[(ngayMoc, NguonBaoCao.BanLe)]);
        Assert.Equal(daChot, Assert.Single(await FactAsync(tenant), x => x.BusinessDate == ngayMoc).Id);
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
    }

    /// <summary>Câu log "bỏ ô" của job (`NgayBoO`), gắn vào `ILoggerFactory` của Host tới khi dispose.</summary>
    private sealed class BatBoO : ILoggerProvider, ILogger
    {
        private readonly List<string> _dong = [];
        private volatile bool _dung;

        public List<string> Dong
        {
            get
            {
                lock (_dong)
                {
                    return [.. _dong];
                }
            }
        }

        public ILogger CreateLogger(string categoryName)
            => categoryName == typeof(TongHopBaoCaoService).FullName ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => !_dung && logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)
                && state is IEnumerable<KeyValuePair<string, object?>> truong && truong.Any(x => x.Key == "NgayBoO"))
            {
                lock (_dong)
                {
                    _dong.Add(formatter(state, exception));
                }
            }
        }

        public void Dispose() => _dung = true;
    }

    private BatBoO NgheBoO()
    {
        var bat = new BatBoO();
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(bat);
        return bat;
    }

    // ═════════════════════════ TC-30, TC-44 ①② ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC30_TC44_chung_tu_huy__trong_khoang_doc_lai_thi_tu_giam__cu_hon_thi_goi_tay_moi_giam(bool? theoMocGiao)
    {
        using var co = DatCoMocGiao(theoMocGiao);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (gan, xa) = (homNay.AddDays(-1), homNay.AddDays(-5));
        await HoaDonAsync(tenant, gan);
        Guid[] hoaDonHuy = [await HoaDonAsync(tenant, gan), await HoaDonAsync(tenant, xa)];
        Guid[] donHuy = [await DonAsync(tenant, gan), await DonAsync(tenant, xa)];
        await LuotTuDongAsync(tenant);
        Assert.Equal(5, (await FactAsync(tenant)).Count);

        await SuaAsync("""update "PosRetailBills" set "Status" = 1, "VoidedAtUtc" = now(), "VoidReason" = 'TC-44' where "Id" = any($1)""", hoaDonHuy);
        await SuaAsync("""update "OrdOrders" set "IsCancelled" = true where "Id" = any($1)""", donHuy);
        await LuotTuDongAsync(tenant);

        // ② hôm qua tự giảm, ô `DonHang` không còn dòng nào ⇒ hết ô. ① ngày cũ hơn 3 ngày: chưa đổi.
        var o = await OAsync(tenant);
        Assert.Equal(100_000m, o[(gan, NguonBaoCao.BanLe)]);
        Assert.False(o.ContainsKey((gan, NguonBaoCao.DonHang)));
        Assert.Equal((100_000m, 100_000m), (o[(xa, NguonBaoCao.BanLe)], o[(xa, NguonBaoCao.DonHang)]));

        await TongHopTayAsync(tenant, xa, xa);

        Assert.DoesNotContain((await OAsync(tenant)).Keys, x => x.Item1 == xa);
        Assert.DoesNotContain(await FactAsync(tenant), x => hoaDonHuy.Concat(donHuy).Contains(x.DocumentId));
    }

    // ═════════════════════════ TC-94 — đỏ cả ba vế trên code trước lát 2c2 ═════════════════════════

    [Fact]
    public async Task TC94_a_tong_hop_tay_mot_ngay_cu__LastRunAtUtc_giu_nguyen__luot_tu_dong_sau_moi_doi()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await LuotTuDongAsync(tenant);
        var t1 = await MocAsync(tenant);
        await HoaDonAsync(tenant, homNay.AddDays(-10));

        await TongHopTayAsync(tenant, homNay.AddDays(-10), homNay.AddDays(-10));

        Assert.Equal(100_000m, (await OAsync(tenant))[(homNay.AddDays(-10), NguonBaoCao.BanLe)]);
        Assert.Equal((homNay, t1.Luc), await MocAsync(tenant));

        await LuotTuDongAsync(tenant);
        var t3 = await MocAsync(tenant);
        Assert.Equal(homNay, t3.Ngay);
        Assert.True(t3.Luc > t1.Luc);
    }

    [Fact]
    public async Task TC94_b_job_dung_nhieu_ngay__tong_hop_tay_rieng_hom_nay__moc_giu__luot_tu_dong_bu_du_cac_ngay_giua()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await TongHopTayAsync(tenant, homNay.AddDays(-29), homNay.AddDays(-9));   // mốc = hôm nay − 9
        var truoc = await MocAsync(tenant);
        Assert.Equal(homNay.AddDays(-9), truoc.Ngay);
        await HoaDonAsync(tenant, homNay.AddDays(-9));   // phát sinh sau lượt cuối của ngày mốc (D-711)
        await HoaDonAsync(tenant, homNay.AddDays(-8));
        await DonAsync(tenant, homNay.AddDays(-4));
        await HoaDonAsync(tenant, homNay);

        await TongHopTayAsync(tenant, homNay, homNay);

        Assert.Equal([(homNay, NguonBaoCao.BanLe)], (await OAsync(tenant)).Keys);
        Assert.Equal(truoc, await MocAsync(tenant));

        await LuotTuDongAsync(tenant);

        Assert.Equal(
            [
                (homNay.AddDays(-9), NguonBaoCao.BanLe), (homNay.AddDays(-8), NguonBaoCao.BanLe),
                (homNay.AddDays(-4), NguonBaoCao.DonHang), (homNay, NguonBaoCao.BanLe)
            ],
            (await OAsync(tenant)).Keys.Order());
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
        KiemNhatKy(Assert.Single(await NhatKyLuotAsync(tenant)), homNay.AddDays(-9), homNay.AddDays(-4), 6, 3);
    }

    [Fact]
    public async Task TC94_c_chua_co_moc__tong_hop_tay_rieng_hom_nay__moc_van_trong__luot_tu_dong_chay_du_30_ngay()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay.AddDays(-29));
        await HoaDonAsync(tenant, homNay);

        var tay = await TongHopTayAsync(tenant, homNay, homNay);

        Assert.Equal((1, 1), (tay.SoNgay, tay.SoDongSuKien));
        Assert.Equal((null, null), await MocAsync(tenant));

        await LuotTuDongAsync(tenant);

        Assert.Equal(100_000m, (await OAsync(tenant))[(homNay.AddDays(-29), NguonBaoCao.BanLe)]);
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
    }

    /// <summary>`D-713`: gọi tay chỉ gửi `denNgay` ⇒ từ `mốc + 1`, ô có số, mốc đứng yên, lượt tự động sau bù ngày của mốc.</summary>
    [Fact]
    public async Task TC94_e_goi_tay_chi_gui_denNgay__tu_moc_cong_1__moc_giu_nguyen__luot_tu_dong_bu_ngay_cua_moc()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngayMoc = homNay.AddDays(-9);
        await TongHopTayAsync(tenant, homNay.AddDays(-29), ngayMoc);
        var truoc = await MocAsync(tenant);
        await HoaDonAsync(tenant, ngayMoc);
        await HoaDonAsync(tenant, homNay);

        var tay = await TrongUowAsync(
            sp => sp.GetRequiredService<TongHopBaoCaoService>().ChayAsync(null, homNay, ghiAnhTonKho: false), tenant);

        Assert.Equal((homNay.AddDays(-8), homNay), (tay.TuNgay, tay.DenNgay));
        Assert.Equal([(homNay, NguonBaoCao.BanLe)], (await OAsync(tenant)).Keys);
        Assert.Equal(truoc, await MocAsync(tenant));

        await LuotTuDongAsync(tenant);

        Assert.Equal(100_000m, (await OAsync(tenant))[(ngayMoc, NguonBaoCao.BanLe)]);
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
    }

    // ═════════════════════════ TC-35 — Setting thật, theo tenant ═════════════════════════

    /// <summary>Đổi Setting giữa hai lượt có hiệu lực ngay; giá trị sai rơi về 3. Hai tenant dùng hai số khác nhau.</summary>
    [Fact]
    public async Task TC35_LookbackNgay_doc_theo_tenant_moi_luot__sai_thi_3()
    {
        var (a, b, homNay) = (Guid.NewGuid(), Guid.NewGuid(), await HomNayAsync());
        Task DatAsync(Guid tenant, string giaTri) => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ISettingManager>().SetForTenantAsync(tenant, "Reporting.LookbackNgay", giaTri);
            return true;
        });

        foreach (var tenant in new[] { a, b })
        {
            await LuotTuDongAsync(tenant);
            await HoaDonAsync(tenant, homNay);
            await HoaDonAsync(tenant, homNay.AddDays(-1));
            await HoaDonAsync(tenant, homNay.AddDays(-4));
        }

        await DatAsync(a, "1");
        await DatAsync(b, "5");
        await LuotTuDongAsync(a);
        await LuotTuDongAsync(b);

        Assert.Equal([homNay], (await OAsync(a)).Keys.Select(x => x.Item1));
        Assert.Equal([homNay.AddDays(-4), homNay.AddDays(-1), homNay], (await OAsync(b)).Keys.Select(x => x.Item1).Order());

        await DatAsync(a, "abc");
        await LuotTuDongAsync(a);

        Assert.Equal([homNay.AddDays(-1), homNay], (await OAsync(a)).Keys.Select(x => x.Item1).Order());
    }
}

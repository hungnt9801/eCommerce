using System.Diagnostics.Metrics;
using eCommerce.Catalog;
using eCommerce.Kernel.Observability;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Tax;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Bộ so hiệu suất kênh và L3 của nó (`REP-003-arch` §5.6, §9.1 "Bốn ca kỳ chốt mới" ca 1, 2) trên Host và PostgreSQL thật;
/// `D-749`/`D-750` ⑥ (iv), `D-747` ⑥. BR-REP-003-002, BR-REP-003-008.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private const string CongTacTamTat = "r7b";

    private Task GhiKenhAsync(Guid tenant, DateOnly ngay) => TrongUowAsync(sp => GhiOKenhAsync(sp, ngay), tenant);

    private async Task HoanTayKenhAsync(Guid tenant, Guid donId, decimal soTien, DateTime luc)
    {
        var (phieuId, lanId) = (Guid.NewGuid(), Guid.NewGuid());

        await TrongUowAsync(async sp =>
        {
            var phieu = new OrderReturn(
                phieuId, donId, CongTacTamTat + phieuId.ToString("N")[..16], "web", Guid.NewGuid(), "KHAC", null,
                phieuId.ToString("N"), new string('a', 64), "Staff", Guid.NewGuid());
            await sp.GetRequiredService<IRepository<OrderReturn, Guid>>().InsertAsync(phieu, autoSave: true);
            await sp.GetRequiredService<IRepository<OrderRefund, Guid>>().InsertAsync(
                OrderRefund.HoanTay(lanId, phieu, 1, soTien, "UNC-R7B", null, "r7b", luc), autoSave: true);
            return true;
        }, tenant);

        await SuaAsync("""update "OrdRefunds" set "CreationTime" = $2 where "Id" = $1""", lanId, luc);
    }

    private async Task<List<RepConsistencyCheck>> LechKenhAsync(Guid tenant)
        => (await LechTonAsync(tenant)).Where(x => x.Projection == RepProjection.HieuSuatKenh && x.ResolvedAtUtc == null).ToList();

    private async Task<RepRunLog> L3KenhAsync(Guid tenant, DateOnly homNay)
    {
        // Làn L2 chạy trước để mốc là hôm nay: L3 không phụ thuộc giờ chạy ca.
        await NhipKenhAsync(tenant);
        await NhipLanAsync(tenant, homNay);

        return Assert.Single(await LuotDoiChieuAsync(tenant), x => x.Projection == RepProjection.HieuSuatKenh);
    }

    /// <summary>Đơn giao ngày <paramref name="ngay"/>, đã có fact và ô kênh.</summary>
    private async Task<Guid> DonCoOAsync(Guid tenant, DateOnly ngay)
    {
        var don = await DonAsync(tenant, ngay);
        await TongHopTayAsync(tenant, ngay, ngay);
        await GhiKenhAsync(tenant, ngay);
        return don;
    }

    [Fact]
    public async Task L3_ky_chot_1__su_kien_thuoc_anh_chot_van_duoc_dem__0_dong_lech()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var cu = homNay.AddDays(-2);
        var don = await DonAsync(tenant, cu);
        var donHuy = await DonKenhLucAsync(tenant, LucVn(cu, 9));
        await HuyKenhAsync(tenant, donHuy, LucVn(cu, 10), LucVn(cu, 10));
        await HoanTayKenhAsync(tenant, don, 10_000m, LucVn(cu, 11));
        await TongHopTayAsync(tenant, cu, cu);
        await GhiKenhAsync(tenant, cu);
        await ChotKyLucAsync(tenant, cu.AddDays(-5), cu, LucVn(homNay.AddDays(-1), 9));

        var luot = await L3KenhAsync(tenant, homNay);

        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (luot.Status, luot.LastErrorCode));
        Assert.Empty(await LechKenhAsync(tenant));
    }

    /// <summary>
    /// Ca 2: dòng huỷ mang giờ ghi trước lúc chốt nhưng giao dịch của nó commit SAU khi kỳ đã chốt. Rào thật: giao dịch chèn để mở
    /// trên một kết nối riêng suốt lúc `ClosePeriodAsync` chạy.
    /// </summary>
    [Fact]
    public async Task L3_ky_chot_2__huy_commit_sau_luc_chot__L2_khong_ghi__dung_mot_dong_lech_o_ngay_goc()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantDoiChieuAsync(), await HomNayAsync());
        var cu = homNay.AddDays(-10);
        var don = await DonCoOAsync(tenant, cu);
        await HuyKenhAsync(tenant, don, LucVn(cu, 15), LucVn(cu.AddDays(3), 8));

        await using var ket = await ha.Nguon.OpenConnectionAsync();
        async Task ChayAsync(string sql)
        {
            await using var cmd = ket.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        await ChayAsync($"""create temp table qa_n333_ls as select * from "OrdStatusHistory" where "OrderId" = '{don}'""");
        await ChayAsync($"""delete from "OrdStatusHistory" where "OrderId" = '{don}'""");
        try
        {
            await using (var giaoDich = await ket.BeginTransactionAsync())
            {
                await ChayAsync("""insert into "OrdStatusHistory" select * from qa_n333_ls""");

                Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, cu.AddDays(-1), cu.AddDays(2))).Status);

                await giaoDich.CommitAsync();
            }
        }
        finally
        {
            await ChayAsync("drop table qa_n333_ls");
        }

        var luot = await L3KenhAsync(tenant, homNay);

        Assert.Equal(RepRunStatus.Succeeded, luot.Status);
        var (cacLuot, _, o) = await DocKenhAsync(tenant);
        Assert.All(cacLuot, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal(0, Assert.Single(o, x => x.BusinessDate == cu).CancelledOrders);
        var lech = Assert.Single(await LechKenhAsync(tenant));
        Assert.Equal((cu, RepMismatchKind.SoChungTu, "web:-:CancelledOrders"), (lech.FactDate, lech.MismatchKind, lech.FactKey));
    }

    /// <summary>R4 (`REP-003-arch` §5.6): kỳ có số `REP-002` mà chưa có ô kênh thì không chốt được; dựng ô rồi chốt được.</summary>
    [Fact]
    public async Task R4_ky_chua_co_o_kenh__chot_0014__dung_o_roi_chot_duoc()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantDoiChieuAsync(), (await HomNayAsync()).AddDays(-2));
        await DonAsync(tenant, ngay);
        await TongHopTayAsync(tenant, ngay, ngay);

        await ChotBiChanAsync(tenant, ngay, ngay);
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);

        await GhiKenhAsync(tenant, ngay);

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
    }

    private Task<SoOKenh> TinhKenhAsync(Guid tenant, DateOnly ngay)
        => TrongUowAsync(
            async sp => Assert.Single(await sp.GetRequiredService<DocOKenh>()
                .TinhAsync(ngay, await sp.GetRequiredService<ICongKyChot>().DocKyDaChotAsync())),
            tenant);

    /// <summary>TC-57, `D-747` ⑥: đối soát COD và phân loại thuế SKU sau khi tính ô ⇒ 0 dòng lệch, chốt được, ô giữ nhãn cũ.</summary>
    [Fact]
    public async Task R7b_doi_soat_COD_va_phan_loai_thue_sau_khi_tinh_o__chot_duoc__0_dong_lech()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantDoiChieuAsync(), (await HomNayAsync()).AddDays(-2));
        var bienThe = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var sanPham = new Product(Guid.NewGuid(), "R7B-" + bienThe.ToString("N")[..12], "Hàng R7B");
            sanPham.AddVariant(bienThe, "R2C2-DON", 1m);
            await sp.GetRequiredService<IRepository<Product, Guid>>().InsertAsync(sanPham, autoSave: true);
            await sp.GetRequiredService<IRepository<TaxRateSchedule, Guid>>().InsertAsync(
                new TaxRateSchedule(Guid.NewGuid(), "VAT10", "VAT 10%", 10m, TaxRateKind.Standard, new DateOnly(2025, 7, 1)),
                autoSave: true);
            return true;
        }, tenant);

        var don = await DonAsync(tenant, ngay);
        await SuaAsync("""update "OrdOrders" set "CodAmount" = 100000, "ReconciliationStatus" = $2 where "Id" = $1""",
            don, (int)ReconciliationStatus.AwaitingReconcile);
        await TongHopTayAsync(tenant, ngay, ngay);
        await GhiKenhAsync(tenant, ngay);
        var truoc = Assert.Single((await DocKenhAsync(tenant)).O);
        Assert.Equal((true, 1), (truoc.CodUnreconciled, truoc.UnclassifiedTaxSkuCount));

        await SuaAsync("""update "OrdOrders" set "ReconciliationStatus" = $2 where "Id" = $1""",
            don, (int)ReconciliationStatus.Matched);
        await TrongUowAsync(async sp =>
        {
            var phanLoai = new TaxClassification(
                Guid.NewGuid(), TaxClassificationTargetType.Sku, bienThe, "VAT10", false, new DateOnly(2025, 7, 1));
            phanLoai.Approve(Guid.NewGuid(), DateTime.UtcNow);
            await sp.GetRequiredService<IRepository<TaxClassification, Guid>>().InsertAsync(phanLoai, autoSave: true);
            return true;
        }, tenant);
        var tinhLai = await TinhKenhAsync(tenant, ngay);
        Assert.Equal((false, 0), (tinhLai.CodUnreconciled, tinhLai.UnclassifiedTaxSkuCount)); // hai nhãn đã đổi thật

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
        Assert.Empty(await LechKenhAsync(tenant));
        var sau = Assert.Single((await DocKenhAsync(tenant)).O);
        Assert.Equal((true, 1), (sau.CodUnreconciled, sau.UnclassifiedTaxSkuCount));
    }

    /// <summary>Câu `Warning` của phần L3 kênh, gắn vào `ILoggerFactory` của Host tới khi dispose.</summary>
    private sealed class BatThieuLichSu : ILoggerProvider, ILogger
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
            => categoryName == typeof(PhanDoiChieuDemHieuSuatKenh).FullName
                ? this
                : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => !_dung && logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                lock (_dong)
                {
                    _dong.Add(formatter(state, exception));
                }
            }
        }

        public void Dispose() => _dung = true;
    }

    /// <summary>`D-751` ⑥ (i)(ii) trên Host thật; BR-REP-003-011.</summary>
    [Fact]
    public async Task D751_tren_Host_that__don_thieu_lich_su__mot_Warning_mot_dem__metric_1__o_khong_dem__0_lech()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantDoiChieuAsync(), await HomNayAsync());
        var ngayTao = homNay.AddDays(-10);
        var don = await DonKenhLucAsync(tenant, LucVn(ngayTao, 10));
        await HuyDonAsync(don);

        // Đêm trước L3 của kênh đã thành công: cửa sổ đọc ngắn, đơn 10 ngày chỉ còn lọt nhờ sàn 30 ngày.
        await TrongUowAsync(async sp =>
        {
            var id = Guid.NewGuid();
            var run = new RepRunLog(
                id, RepRunLog.TenJob.Reconcile, RepProjection.HieuSuatKenh, homNay.AddDays(-2), homNay.AddDays(-2), 1,
                RepRunLog.LyDoHeThong.DoiChieuDem, null, $"l3-r7b:{id}");
            var luc = NgayKinhDoanh.BatDauUtc(homNay).AddHours(-19);
            run.BatDau(luc, "test");
            run.GhiCuaSo(homNay.AddDays(-2), 0);
            run.HoanTat(luc);
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(run);
            return true;
        }, tenant);
        var daCo = (await LuotDoiChieuAsync(tenant)).Select(x => x.Id).ToHashSet();

        var metric = ha.Di.GetRequiredService<eCommerceMetrics>().ReportingProjectionFailed;
        var thieu = new List<long>();
        using var nghe = new MeterListener
        {
            InstrumentPublished = (x, l) =>
            {
                if (ReferenceEquals(x, metric))
                {
                    l.EnableMeasurementEvents(x);
                }
            }
        };
        nghe.SetMeasurementEventCallback<long>((_, giaTri, the, _) =>
        {
            var nhan = the.ToArray().ToDictionary(t => t.Key, t => t.Value as string);
            if (nhan["reason"] == "missing_history" && nhan["projection"] == "hieu-suat-kenh")
            {
                lock (thieu)
                {
                    thieu.Add(giaTri);
                }
            }
        });
        nghe.Start();
        using var log = new BatThieuLichSu();
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(log);

        await NhipKenhAsync(tenant);
        Assert.Empty(thieu);                                    // L2 không đếm
        await NhipLanAsync(tenant, homNay);
        await NhipLanAsync(tenant, homNay);
        await NhipKenhAsync(tenant);

        var run = Assert.Single(
            await LuotDoiChieuAsync(tenant), x => x.Projection == RepProjection.HieuSuatKenh && !daCo.Contains(x.Id));
        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        Assert.Equal([1L], thieu);
        Assert.Contains(run.Id.ToString(), Assert.Single(log.Dong), StringComparison.Ordinal);
        Assert.Empty(await LechKenhAsync(tenant));
        var o = Assert.Single((await DocKenhAsync(tenant)).O, x => x.BusinessDate == ngayTao);
        Assert.Equal((1, 0), (o.GrossOrders, o.CancelledOrders));
    }

    /// <summary>Đơn giao ba ngày trước ngày hoàn, nên mất đơn không làm lệch doanh thu của kỳ được chốt.</summary>
    [Theory]
    [InlineData("OrdReturns")]
    [InlineData("OrdOrders")]
    public async Task R7b_khoan_hoan_khong_doc_duoc__chot_ky_0005__tat_cong_tac_thi_chot__bat_lai_lan_van_nem(string bang)
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantDoiChieuAsync(), (await HomNayAsync()).AddDays(-2));
        var don = await DonCoOAsync(tenant, ngay.AddDays(-3));
        await HoanTayKenhAsync(tenant, don, 10_000m, LucVn(ngay, 11));
        var khoa = bang == "OrdOrders" ? "Id" : "OrderId";
        await SuaAsync($"""update "{bang}" set "IsDeleted" = true where "{khoa}" = $1""", don);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChotThatAsync(tenant, ngay, ngay));

        Assert.Equal(ReportingErrorCodes.DongMoCoi, loi.Code);
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);

        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;
        tuyChon.BaoCaoTonKhoKenh = false;
        try
        {
            Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
        }
        finally
        {
            tuyChon.BaoCaoTonKhoKenh = true;
        }

        await NhipKenhAsync(tenant);
        var (luot, moc, _) = await DocKenhAsync(tenant);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.DongMoCoi), (luot[^1].Status, luot[^1].LastErrorCode));
        Assert.Null(Assert.Single(moc).ReadThroughUtc);

        await SuaAsync($"""update "{bang}" set "IsDeleted" = false where "{khoa}" = $1""", don);
        await NhipKenhAsync(tenant);

        Assert.NotNull(Assert.Single((await DocKenhAsync(tenant)).Moc).ReadThroughUtc);
    }
}

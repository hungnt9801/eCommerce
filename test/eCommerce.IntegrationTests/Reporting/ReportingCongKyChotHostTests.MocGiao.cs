using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` lát 2d2b (`REP-002-arch` §5.2, §5.4) — nguồn `DonHang` theo mốc giao trên Host và PostgreSQL thật: `ShpShipments` đọc qua
/// `IDeliveredShipmentReader` thật, cờ `Reporting:DonHangTheoMocGiao` đổi trên `IOptions` của Host. TC-42 (trừ ③ ④ ⑧ thuộc
/// ShippingHub, đo ở TC-58), TC-44 ③, TC-74, TC-83, TC-97, TC-98, TC-99.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private const string LogChuaDelivered = "trạng thái giao hàng chưa là Delivered";
    private const string LogKhongVanDon = "không có vận đơn được xác nhận";
    private const string LogGiuOMo = "được giữ ở ô đang chứa fact";

    private static readonly DateOnly N28 = new(2022, 11, 28);
    private static readonly DateOnly N30 = new(2022, 11, 30);
    private static readonly DateOnly D01 = new(2022, 12, 1);
    private static readonly DateOnly D05 = new(2022, 12, 5);

    private ReportingOptions TuyChonBaoCao => ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;

    private sealed class HoanTac(Action viec) : IDisposable
    {
        public void Dispose() => viec();
    }

    /// <summary>`null` ⇒ giá trị khi không cấu hình. Trả về cờ cũ khi xong ca.</summary>
    private HoanTac DatCoMocGiao(bool? giaTri)
    {
        var tuyChon = TuyChonBaoCao;
        var cu = tuyChon.DonHangTheoMocGiao;
        tuyChon.DonHangTheoMocGiao = giaTri ?? new ReportingOptions().DonHangTheoMocGiao;
        return new HoanTac(() => tuyChon.DonHangTheoMocGiao = cu);
    }

    private static DateTime Luc10h(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc);

    private Task GiaoNeuCoBatAsync(Guid? tenant, Guid donId, DateOnly ngay)
        => TuyChonBaoCao.DonHangTheoMocGiao ? GiaoAsync(tenant, donId, Luc10h(ngay)) : Task.CompletedTask;

    /// <summary>Vận đơn `Delivered` đã đối soát. <paramref name="moc"/> trống ⇒ hãng không báo mốc giao.</summary>
    private async Task GiaoAsync(Guid? tenant, Guid donId, DateTime xacNhan, DateTime? moc = null)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Delivered, tenant: tenant);
        await W212eGieo.ExecAsync(ha.Nguon,
            """update "ShpShipments" set "OrderId" = $2, "ConfirmedAtUtc" = $3, "ProviderDeliveredAtUtc" = $4::timestamptz where "Id" = $1""",
            v.ShipmentId, donId, xacNhan, moc);
    }

    /// <summary>Đơn 100.000 tạo ở <paramref name="tao"/>; có <paramref name="giao"/> thì kèm vận đơn đã đối soát.</summary>
    private async Task<Guid> DonGiaoAsync(Guid? tenant, DateOnly tao, DateOnly? giao = null, DateOnly? xacNhan = null, DateTime? chuyenDelivered = null)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var don = new Order(id, "R2D2B-" + id.ToString("N")[..16], "web");
            don.AddLine(Guid.NewGuid(), "R2D2B", 1, 100_000m);

            if (chuyenDelivered is { } luc)
            {
                foreach (var buoc in new[]
                         {
                             FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                             FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                         })
                {
                    don.ChuyenThucHien(buoc, StatusActorType.Staff, Guid.NewGuid(), "XacNhanDon", occurredAtUtc: luc);
                }
            }

            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don);
            return true;
        }, tenant);

        await SuaAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""", id, Luc10h(tao));

        if (giao is { } g)
        {
            await GiaoAsync(tenant, id, Luc10h(xacNhan ?? g), Luc10h(g));
        }

        return id;
    }

    private Task HuyDonAsync(Guid donId) => SuaAsync("""update "OrdOrders" set "IsCancelled" = true where "Id" = $1""", donId);

    private async Task RebuildKhoangAsync(Guid tenant, DateOnly tu, DateOnly den)
    {
        for (var ngay = tu; ngay <= den; ngay = ngay.AddDays(1))
        {
            await RebuildTenantAsync(tenant, ngay);
        }
    }

    private async Task<List<(DateOnly Ngay, Guid Don)>> OCuaDonAsync(Guid tenant)
        => (await FactAsync(tenant)).Where(x => x.Nguon == NguonBaoCao.DonHang)
            .Select(x => (x.BusinessDate, x.DocumentId)).OrderBy(x => x.BusinessDate).ThenBy(x => x.DocumentId).ToList();

    /// <summary>Σ ô gộp = Σ fact theo từng ô: không dòng nào góp vào hai ô hay rơi khỏi mọi ô.</summary>
    private async Task KiemOBangFactAsync(Guid tenant)
        => Assert.Equal(
            (await FactAsync(tenant)).GroupBy(x => (x.BusinessDate, x.Nguon)).ToDictionary(g => g.Key, g => g.Sum(x => x.LineAmount)),
            await OAsync(tenant));

    private async Task<string?> MaLoiAsync(Func<Task> viec) => (await Assert.ThrowsAsync<BusinessException>(viec)).Code;

    // ── Log của job ──────────────────────────────────────────────────────────────────────────────────

    /// <summary>Gắn vào `ILoggerFactory` của Host đang chạy; chỉ giữ `Warning` của `TongHopBaoCaoService` cho tới khi dispose.</summary>
    private sealed class BatCanhBao : ILoggerProvider, ILogger
    {
        private readonly List<(string NoiDung, int? SoDon)> _dong = [];
        private volatile bool _dung;

        public ILogger CreateLogger(string categoryName)
            => categoryName == typeof(TongHopBaoCaoService).FullName ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => !_dung && logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var soDon = (state as IEnumerable<KeyValuePair<string, object?>>)?.FirstOrDefault(x => x.Key == "SoDon").Value;

            lock (_dong)
            {
                _dong.Add((formatter(state, exception), soDon is null ? null : Convert.ToInt32(soDon)));
            }
        }

        /// <summary>`SoDon` của từng log một loại, theo thứ tự.</summary>
        public List<int?> SoDon(string loai)
        {
            lock (_dong)
            {
                return _dong.Where(x => x.NoiDung.Contains(loai, StringComparison.Ordinal)).Select(x => x.SoDon).ToList();
            }
        }

        public void Dispose() => _dung = true;
    }

    private BatCanhBao NgheCanhBao()
    {
        var bat = new BatCanhBao();
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(bat);
        return bat;
    }

    // ═════════════════════════ TC-42 ═════════════════════════

    /// <summary>① mốc hãng 23:30 ngày 30/11 giờ VN, đối soát hôm sau ⇒ ô 30/11; ② hãng không báo mốc ⇒ ngày xác nhận; ⑦ chạy lại không đổi.</summary>
    [Fact]
    public async Task TC42_1_2_7_ngay_theo_moc_giao_gio_VN__trong_thi_theo_xac_nhan__chay_lai_khong_doi()
    {
        var tenant = Guid.NewGuid();
        var coMoc = await DonGiaoAsync(tenant, N28);
        await GiaoAsync(tenant, coMoc, new DateTime(2022, 12, 1, 2, 0, 0, DateTimeKind.Utc), new DateTime(2022, 11, 30, 16, 30, 0, DateTimeKind.Utc));
        var khongMoc = await DonGiaoAsync(tenant, N28);
        await GiaoAsync(tenant, khongMoc, new DateTime(2022, 11, 30, 17, 30, 0, DateTimeKind.Utc));

        await RebuildTenantAsync(tenant, D01);

        Assert.Equal([(N30, coMoc), (D01, khongMoc)], await OCuaDonAsync(tenant));
        var fact = (await FactAsync(tenant)).Select(x => x.Id).Order().ToList();

        Assert.Equal(0, await RebuildTenantAsync(tenant, D01));
        Assert.Equal(0, await RebuildTenantAsync(tenant, N30));

        Assert.Equal(fact, (await FactAsync(tenant)).Select(x => x.Id).Order());
        await KiemOBangFactAsync(tenant);
    }

    /// <summary>⑤ và TC-83 (a), (c): ngày giao đã chốt ⇒ ngày xác nhận, `OccurredAtUtc` vẫn là mốc giao; cả hai đã chốt ⇒ `0011`, fact cũ còn nguyên.</summary>
    [Fact]
    public async Task TC42_5_TC83_a_c_ngay_giao_DaChot_thi_vao_ngay_xac_nhan__ca_hai_DaChot_thi_0011()
    {
        var tenant = Guid.NewGuid();
        var don = await DonGiaoAsync(tenant, N28, giao: N30, xacNhan: D01);
        await ChotKyAsync(tenant, new DateOnly(2022, 11, 1), N30);

        await RebuildTenantAsync(tenant, D01);

        var fact = Assert.Single(await FactAsync(tenant));
        Assert.Equal((don, D01, Luc10h(N30)), (fact.DocumentId, fact.BusinessDate, fact.OccurredAtUtc));

        // Đơn thứ hai có fact ở ô mở 05/12, rồi cả ngày giao lẫn ngày xác nhận đều đã chốt.
        var donHai = await DonGiaoAsync(tenant, N28, giao: D05);
        await RebuildTenantAsync(tenant, D05);
        await SuaAsync("""update "ShpShipments" set "ConfirmedAtUtc" = $2, "ProviderDeliveredAtUtc" = $3 where "OrderId" = $1""", donHai, Luc10h(D01), Luc10h(N30));
        await ChotKyAsync(tenant, D01, D01);
        var truoc = await OCuaDonAsync(tenant);

        Assert.Equal(ReportingErrorCodes.KyDaChot, await MaLoiAsync(() => RebuildTenantAsync(tenant, D05)));

        Assert.Equal([(D01, don), (D05, donHai)], truoc);
        Assert.Equal(truoc, await OCuaDonAsync(tenant));
    }

    /// <summary>⑥ webhook báo `Delivered` nhưng chưa đối soát.</summary>
    [Fact]
    public async Task TC42_6_chi_co_webhook_Delivered__0_fact()
    {
        var tenant = Guid.NewGuid();
        var don = await DonGiaoAsync(tenant, D01);
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.OutForDelivery, tenant: tenant, dangCho: ShipmentStatus.Delivered, moc: Luc10h(D01));
        await SuaAsync("""update "ShpShipments" set "OrderId" = $2 where "Id" = $1""", v.ShipmentId, don);

        await RebuildTenantAsync(tenant, D01);

        Assert.Empty(await FactAsync(tenant));
        Assert.Empty(await GopAsync(tenant));
    }

    /// <summary>⑨ fact đã ở 30/11 rồi chốt tháng 11: tính lại 01/12 không ghi lại sang 01/12 và không gỡ dòng của kỳ đã chốt.</summary>
    [Fact]
    public async Task TC42_9_fact_o_ky_da_chot_giu_nguyen_khi_tinh_lai_ngay_xac_nhan()
    {
        var tenant = Guid.NewGuid();
        var don = await DonGiaoAsync(tenant, N28, giao: N30, xacNhan: D01);
        await RebuildTenantAsync(tenant, N30);
        var fact = Assert.Single(await FactAsync(tenant));
        await ChotKyAsync(tenant, new DateOnly(2022, 11, 1), N30);

        Assert.Equal(0, await RebuildTenantAsync(tenant, D01));

        var sau = Assert.Single(await FactAsync(tenant));
        Assert.Equal((fact.Id, don, N30), (sau.Id, sau.DocumentId, sau.BusinessDate));
        await KiemOBangFactAsync(tenant);
    }

    /// <summary>⑩ và TC-74: ô 30/11 nhận thêm đơn đối soát hôm sau thì ghi lại ĐỦ hai đơn, doanh thu và hai cột phí cùng ô.</summary>
    [Fact]
    public async Task TC42_10_TC74_o_ghi_lai_du_hai_don__doanh_thu_va_phi_cung_o_ngay_giao()
    {
        var tenant = Guid.NewGuid();
        var s1 = await DonGiaoAsync(tenant, N28, giao: N30);
        await SuaAsync("""update "OrdOrders" set "ChannelFeeAmount" = 1000, "ShippingFeeActual" = 15000 where "Id" = $1""", s1);
        await RebuildTenantAsync(tenant, N30);
        var lanMot = Assert.Single(await FactAsync(tenant)).Id;
        var s2 = await DonGiaoAsync(tenant, N28, giao: N30, xacNhan: D01);
        await SuaAsync("""update "OrdOrders" set "ChannelFeeAmount" = 2000, "ShippingFeeActual" = 20000 where "Id" = $1""", s2);

        await RebuildTenantAsync(tenant, D01);

        var fact = await FactAsync(tenant);
        Assert.Equal(new[] { s1, s2 }.Order(), fact.Select(x => x.DocumentId).Order());
        Assert.DoesNotContain(fact, x => x.Id == lanMot);
        var o = Assert.Single(await GopAsync(tenant));   // không có ô nào ở ngày tạo 28/11 hay ngày xác nhận 01/12
        Assert.Equal((N30, 200_000m, 3000m, 35_000m), (o.BusinessDate, o.Revenue, o.ChannelFeeAmount, o.ShippingFeeActualAmount));
    }

    /// <summary>⑪ ca A, qua worker: fact `WP-08` theo ngày tạo; O giao và đối soát hôm qua ⇒ chuyển ô, P chưa giao cũng rời ô cũ.</summary>
    [Fact]
    public async Task TC42_11A_fact_WP08_o_ky_mo__don_vua_giao_chuyen_o__don_chua_giao_roi_o_cu()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (cu, homQua) = (homNay.AddDays(-8), homNay.AddDays(-1));
        Guid o, p;

        using (DatCoMocGiao(false))
        {
            (o, p) = (await DonGiaoAsync(tenant, cu), await DonGiaoAsync(tenant, cu));
            await LuotTuDongAsync(tenant);
        }

        Assert.Equal(new[] { o, p }.Order(), (await OCuaDonAsync(tenant)).Where(x => x.Ngay == cu).Select(x => x.Don));
        await GiaoAsync(tenant, o, Luc10h(homQua));

        await LuotTuDongAsync(tenant);

        Assert.All(await NhatKyLuotAsync(tenant), x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal([(homQua, o)], await OCuaDonAsync(tenant));
        await KiemOBangFactAsync(tenant);
    }

    /// <summary>⑪ ca B: đơn nằm ở ngày xác nhận vì ngày giao đã chốt; mở kỳ rồi rebuild ⇒ về ngày giao. Lỗi ở ô cuối ⇒ cả S lùi.</summary>
    [Fact]
    public async Task TC42_11B_mo_lai_ky_roi_rebuild__don_ve_ngay_giao__loi_o_o_cuoi_thi_ca_S_lui()
    {
        var tenant = Guid.NewGuid();
        var don = await DonGiaoAsync(tenant, N28, giao: N30, xacNhan: D01);
        var conLai = await DonGiaoAsync(tenant, N28, giao: D01);
        await ChotKyAsync(tenant, new DateOnly(2022, 11, 1), N30);
        await RebuildTenantAsync(tenant, D01);
        Assert.Equal(new[] { (D01, don), (D01, conLai) }.OrderBy(x => x.Item2), await OCuaDonAsync(tenant));
        await SuaAsync("""update "RepPeriodCloses" set "Status" = $2, "ReopenReason" = 'TC-42 ca B, mở lại để rebuild', "ReopenedAtUtc" = now(), "ReopenedBy" = gen_random_uuid() where "TenantId" = $1""",
            tenant, (short)RepPeriodStatus.DaMoLai);
        var truoc = (await FactAsync(tenant)).Select(x => x.Id).Order().ToList();

        await using (var tao = ha.Nguon.CreateCommand(
                         $"""
                          create function r2d2b_loi() returns trigger language plpgsql as $f$ begin raise exception 'r2d2b'; end $f$;
                          create trigger r2d2b_loi before insert on "RptAggDailySales"
                          for each row when (new."TenantId" = '{tenant}' and new."BusinessDate" = date '{D01:yyyy-MM-dd}') execute function r2d2b_loi();
                          """))
        {
            await tao.ExecuteNonQueryAsync();
        }

        try
        {
            Assert.Contains("r2d2b", (await Assert.ThrowsAnyAsync<Exception>(() => RebuildTenantAsync(tenant, N30))).ToString(), StringComparison.Ordinal);
        }
        finally
        {
            await using var go = ha.Nguon.CreateCommand("""drop trigger r2d2b_loi on "RptAggDailySales"; drop function r2d2b_loi();""");
            await go.ExecuteNonQueryAsync();
        }

        Assert.Equal(truoc, (await FactAsync(tenant)).Select(x => x.Id).Order());

        await RebuildTenantAsync(tenant, N30);

        Assert.Equal([(N30, don), (D01, conLai)], await OCuaDonAsync(tenant));
        await KiemOBangFactAsync(tenant);
    }

    // ═════════════════════════ TC-44 ③, TC-83 (b) (d) — qua worker ═════════════════════════

    [Fact]
    public async Task TC44_3_don_da_giao_bi_huy__o_ngoai_ba_ngay_van_duoc_tinh_lai()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngayGiao = homNay.AddDays(-5);
        var don = await DonGiaoAsync(tenant, homNay.AddDays(-8), giao: ngayGiao, xacNhan: homNay.AddDays(-1));
        await LuotTuDongAsync(tenant);
        Assert.Equal([(ngayGiao, don)], await OCuaDonAsync(tenant));
        await HuyDonAsync(don);

        await LuotTuDongAsync(tenant);

        Assert.Empty(await FactAsync(tenant));
        Assert.Empty(await GopAsync(tenant));
        KiemNhatKy((await NhatKyLuotAsync(tenant))[1], ngayGiao, ngayGiao, 1, 0);
    }

    [Fact]
    public async Task TC83_b_giao_va_doi_soat_sau_luc_chot_cung_ngay__chua_co_fact__luot_tu_dong_Failed_0011()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await LuotTuDongAsync(tenant);
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-1));
        await DonGiaoAsync(tenant, homNay.AddDays(-3), giao: homNay.AddDays(-1));
        await HoaDonAsync(tenant, homNay);

        await LuotTuDongAsync(tenant);

        var loi = Assert.Single(await NhatKyLuotAsync(tenant));
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KyDaChot), (loi.Status, loi.LastErrorCode));
        Assert.Empty(await FactAsync(tenant));
    }

    [Fact]
    public async Task TC83_d_da_co_fact_trong_ky_da_chot__luot_doc_lai_thanh_cong__fact_giu_nguyen()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonGiaoAsync(tenant, homNay.AddDays(-6), giao: homNay.AddDays(-2), xacNhan: homNay.AddDays(-1));
        await LuotTuDongAsync(tenant);
        var fact = Assert.Single(await FactAsync(tenant));
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-1));
        await HoaDonAsync(tenant, homNay);

        await LuotTuDongAsync(tenant);

        var nhatKy = await NhatKyLuotAsync(tenant);
        Assert.Equal(2, nhatKy.Count);
        KiemNhatKy(nhatKy[1], homNay, homNay, 1, 1);
        Assert.Equal(fact.Id, Assert.Single(await FactAsync(tenant), x => x.Nguon == NguonBaoCao.DonHang).Id);
    }

    // ═════════════════════════ TC-97, TC-98 ═════════════════════════

    [Fact]
    public async Task TC97_don_chua_Delivered_van_vao_doanh_thu__moi_luot_mot_Warning__don_huy_0_fact()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var homQua = homNay.AddDays(-1);
        var don = await DonGiaoAsync(tenant, homQua, giao: homQua);
        await SuaAsync("""update "OrdOrders" set "FulfillmentStatus" = $2 where "Id" = $1""", don, (int)FulfillmentStatus.OutForDelivery);
        await HuyDonAsync(await DonGiaoAsync(tenant, homQua, giao: homQua));
        using var log = NgheCanhBao();

        await LuotTuDongAsync(tenant);
        await LuotTuDongAsync(tenant);

        Assert.Equal([(homQua, don)], await OCuaDonAsync(tenant));
        Assert.Single(await NhatKyLuotAsync(tenant));   // lượt hai không ghi lại ô nào mà vẫn đếm
        Assert.Equal([1, 1], log.SoDon(LogChuaDelivered));
    }

    [Fact]
    public async Task TC98_don_Delivered_khong_van_don_duoc_xac_nhan__0_fact__dem_trong_Warning__0_van_log()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var homQua = homNay.AddDays(-1);
        using var log = NgheCanhBao();

        // ② vận đơn xác nhận trước khoảng đọc lại, đơn chuyển `Delivered` trong khoảng. Mốc đã có nên khoảng là ba ngày.
        await TongHopTayAsync(tenant, homNay.AddDays(-29), homNay);
        await DonGiaoAsync(tenant, homNay.AddDays(-9), giao: homNay.AddDays(-7), chuyenDelivered: Luc10h(homQua));
        await LuotTuDongAsync(tenant);
        Assert.Equal([0, 0], log.SoDon(LogKhongVanDon));

        // ① không vận đơn; ③ vận đơn mới có webhook `Delivered`, chưa đối soát.
        await DonGiaoAsync(tenant, homNay.AddDays(-2), chuyenDelivered: Luc10h(homQua));
        await LuotTuDongAsync(tenant);
        var don = await DonGiaoAsync(tenant, homNay.AddDays(-2), chuyenDelivered: Luc10h(homQua));
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.OutForDelivery, tenant: tenant, dangCho: ShipmentStatus.Delivered, moc: Luc10h(homQua));
        await SuaAsync("""update "ShpShipments" set "OrderId" = $2 where "Id" = $1""", v.ShipmentId, don);
        await LuotTuDongAsync(tenant);

        Assert.Equal([0, 0, 1, 2], log.SoDon(LogKhongVanDon));
        Assert.Equal(4, log.SoDon(LogChuaDelivered).Count);
        Assert.Empty(await FactAsync(tenant));
    }

    // ═════════════════════════ TC-99 — cờ ═════════════════════════

    [Fact]
    public async Task TC99_1_co_tat__theo_ngay_tao_gom_ca_don_chua_giao__khong_log_hai_Warning()
    {
        using var co = DatCoMocGiao(false);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var chuaGiao = await DonGiaoAsync(tenant, homNay);
        var daGiao = await DonGiaoAsync(tenant, homNay.AddDays(-2), giao: homNay.AddDays(-1), chuyenDelivered: Luc10h(homNay.AddDays(-1)));
        using var log = NgheCanhBao();

        await LuotTuDongAsync(tenant);
        await RebuildTenantAsync(tenant, homNay);

        Assert.Equal([(homNay.AddDays(-2), daGiao), (homNay, chuaGiao)], await OCuaDonAsync(tenant));
        Assert.Empty(log.SoDon(LogChuaDelivered).Concat(log.SoDon(LogKhongVanDon)));
    }

    /// <summary>③ và ⑤: đổi cờ hai chiều rồi rebuild khoảng mở ⇒ không `23505`, không đếm hai lần.</summary>
    [Fact]
    public async Task TC99_3_5_doi_co_hai_chieu_roi_rebuild_khoang_mo__moi_don_dung_mot_o()
    {
        var tenant = Guid.NewGuid();
        var daGiao = await DonGiaoAsync(tenant, N28, giao: N30);
        var chuaGiao = await DonGiaoAsync(tenant, N28);
        var theoNgayTao = new[] { (N28, daGiao), (N28, chuaGiao) }.OrderBy(x => x.Item2).ToList();

        using (DatCoMocGiao(false))
        {
            await RebuildKhoangAsync(tenant, N28, D01);
            Assert.Equal(theoNgayTao, await OCuaDonAsync(tenant));
        }

        await RebuildKhoangAsync(tenant, N28, D01);
        Assert.Equal([(N30, daGiao)], await OCuaDonAsync(tenant));
        await KiemOBangFactAsync(tenant);

        using (DatCoMocGiao(false))
        {
            await RebuildKhoangAsync(tenant, N28, D01);
        }

        Assert.Equal(theoNgayTao, await OCuaDonAsync(tenant));
        await KiemOBangFactAsync(tenant);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC99_6_7_8_9_co_tat__chot_ky_0021__0_ky__ky_da_chot_van_tra_ban_cu__mo_lai_duoc(bool chiCoBanLe)
    {
        var (ngay, ngayDaChot) = (NgayMoi(), NgayMoi());
        var daChot = await RiengAsync(sp => ChotAsync(sp, ngayDaChot));
        using var co = DatCoMocGiao(false);
        await (chiCoBanLe ? GieoHoaDonAsync(ngay) : GieoDonAsync(ngay));
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));   // sạch lệch: không có cổng thì chốt được

        Assert.Equal(ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, await MaLoiAsync(() => RiengAsync(sp => ChotAsync(sp, ngay))));

        Assert.Equal((0L, 0L), (await DemKyAsync(ngay), await DemLechAsync(ngay)));
        var goiLai = await RiengAsync(sp => ChotAsync(sp, ngayDaChot));
        Assert.Equal((daChot.Id, true), (goiLai.Id, goiLai.AlreadyClosed));
        Assert.Equal(RepPeriodStatus.DaMoLai, (await RiengAsync(sp => MoLaiAsync(sp, daChot.Id, "Mở lại kỳ khi cờ mốc giao tắt"))).Status);
        Assert.Equal(ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, await MaLoiAsync(() => RiengAsync(sp => ChotAsync(sp, ngayDaChot))));
    }

    /// <summary>⑫ bằng cờ thật: fact vào ngày giao lúc cờ bật, chốt kỳ của ngày tạo, rồi tắt cờ.</summary>
    [Fact]
    public async Task TC99_12_tat_co_sau_khi_chot_ky_cua_ngay_tao__don_o_nguyen_ngay_giao__khong_0011()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngayGiao = homNay.AddDays(-1);
        var don = await DonGiaoAsync(tenant, homNay.AddDays(-8), giao: ngayGiao);
        await HoaDonAsync(tenant, homNay.AddDays(-8));
        await LuotTuDongAsync(tenant);
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-6));
        var daChot = (await FactAsync(tenant)).Where(x => x.BusinessDate <= homNay.AddDays(-6)).Select(x => x.Id).ToList();
        await HoaDonAsync(tenant, ngayGiao);
        using var co = DatCoMocGiao(false);
        using var log = NgheCanhBao();

        await LuotTuDongAsync(tenant);
        await RebuildTenantAsync(tenant, ngayGiao);

        Assert.All(await NhatKyLuotAsync(tenant), x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal([(ngayGiao, don)], await OCuaDonAsync(tenant));
        Assert.Equal(100_000m, (await OAsync(tenant))[(ngayGiao, NguonBaoCao.BanLe)]);
        Assert.Equal([1, 1], log.SoDon(LogGiuOMo));
        Assert.Single(daChot);
        Assert.Equal(daChot, (await FactAsync(tenant)).Where(x => x.BusinessDate <= homNay.AddDays(-6)).Select(x => x.Id));
    }

    /// <summary>⑬ tháng 10 còn chốt, tháng 11 mở lại, cờ đã tắt: đơn tạo tháng 10 ở nguyên, đơn tạo tháng 11 về ngày tạo.</summary>
    [Fact]
    public async Task TC99_13_mo_lai_thang_11_khi_thang_10_con_chot__rebuild_khong_0011()
    {
        var tenant = Guid.NewGuid();
        var (n05, t28) = (new DateOnly(2022, 11, 5), new DateOnly(2022, 10, 28));
        var donThang10 = await DonGiaoAsync(tenant, t28, giao: n05);
        var donThang11 = await DonGiaoAsync(tenant, N28, giao: D05);
        await RebuildTenantAsync(tenant, n05);
        await RebuildTenantAsync(tenant, D05);
        await ChotKyAsync(tenant, new DateOnly(2022, 10, 1), new DateOnly(2022, 10, 31));
        await ChotKyAsync(tenant, new DateOnly(2022, 11, 1), N30);
        using var co = DatCoMocGiao(false);
        await SuaAsync("""update "RepPeriodCloses" set "Status" = $3, "ReopenReason" = 'TC-99 (13), mở lại tháng 11 lúc cờ tắt', "ReopenedAtUtc" = now(), "ReopenedBy" = gen_random_uuid() where "TenantId" = $1 and "FromDate" = $2""",
            tenant, new DateOnly(2022, 11, 1), (short)RepPeriodStatus.DaMoLai);

        await RebuildKhoangAsync(tenant, new DateOnly(2022, 11, 1), D05);

        Assert.Equal([(n05, donThang10), (N28, donThang11)], await OCuaDonAsync(tenant));
        await KiemOBangFactAsync(tenant);
    }

    /// <summary>⑭ cờ tắt, đối chiếu thật: đơn giữ ở ô mở ⇒ 0 lệch; đơn tạo trong kỳ đã chốt chưa có fact ⇒ có lệch, không ném.</summary>
    [Fact]
    public async Task TC99_14_co_tat__doi_chieu_don_giu_o_ngay_giao_0_lech__don_chua_co_fact_trong_ky_chot_thi_lech()
    {
        var (tao, giao, chuaCoFact) = (new DateOnly(2021, 11, 28), new DateOnly(2021, 12, 5), new DateOnly(2021, 11, 15));
        await DonGiaoAsync(null, tao, giao: giao);
        await TrongUowAsync(sp => RebuildAsync(sp, giao));
        await ChotKyAsync(null, new DateOnly(2021, 11, 1), new DateOnly(2021, 11, 30));
        await DonGiaoAsync(null, chuaCoFact);
        using var co = DatCoMocGiao(false);

        Assert.Equal(0, (await RiengAsync(sp => DoiChieuAsync(sp, giao))).SoDongLech);
        Assert.Equal(3, (await RiengAsync(sp => DoiChieuAsync(sp, chuaCoFact))).SoDongLech);
    }

    // ═════════════════════════ Đối chiếu khi cờ bật ═════════════════════════

    /// <summary>
    /// Kỳ đã chốt có fact `WP-08` của đơn KHÔNG có vận đơn ⇒ 0 lệch (đừng dựng vận đơn giả: nó che lỗi này); đơn huỷ sau khi chốt ⇒ có
    /// lệch, không ném.
    /// </summary>
    [Fact]
    public async Task Doi_chieu_ky_da_chot__fact_WP08_khong_van_don_0_lech__don_huy_sau_khi_chot_thi_lech()
    {
        var (a, b) = (new DateOnly(2021, 3, 5), new DateOnly(2021, 3, 6));
        Guid huy;

        using (DatCoMocGiao(false))
        {
            await DonGiaoAsync(null, a);
            huy = await DonGiaoAsync(null, b);
            await TrongUowAsync(sp => RebuildAsync(sp, a));
            await TrongUowAsync(sp => RebuildAsync(sp, b));
        }

        await ChotKyAsync(null, a, b);
        await HuyDonAsync(huy);

        Assert.Equal(0, (await RiengAsync(sp => DoiChieuAsync(sp, a))).SoDongLech);
        Assert.Equal(3, (await RiengAsync(sp => DoiChieuAsync(sp, b))).SoDongLech);
    }

    /// <summary>Runbook §7.4: bật cờ mà chưa rebuild ⇒ `0014`; rebuild rồi thì chốt được, 0 lệch.</summary>
    [Fact]
    public async Task Bat_co__chua_rebuild_thi_0014__rebuild_roi_chot_ky_0_lech()
    {
        var ngay = NgayMoi();

        using (DatCoMocGiao(false))
        {
            await GieoDonAsync(ngay);   // không vận đơn
            await TrongUowAsync(sp => RebuildAsync(sp, ngay));
        }

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, await MaLoiAsync(() => RiengAsync(sp => ChotAsync(sp, ngay))));

        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        Assert.Equal(RepPeriodStatus.DaChot, (await RiengAsync(sp => ChotAsync(sp, ngay))).Status);
        Assert.Equal(0, await DemLechAsync(ngay));
        Assert.Empty((await AnhAsync(ngay)).FactId);
    }
}

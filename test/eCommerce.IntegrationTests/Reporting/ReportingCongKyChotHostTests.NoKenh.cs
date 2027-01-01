using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.Reporting.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.SettingManagement;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Nợ ca của lát `7b` (`REP-003`, hiệu suất kênh) trên Host và PostgreSQL thật: TC-58 (iii), TC-50 (i), TC-47, TC-42
/// (iii)(iv)(vi), TC-41 (iii)(iv), TC-30 phần nhãn "trong ngày". BR-REP-003-002, 003, 008, 011, 013. Mỗi ca một tenant mới.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private const string LyDoMoKenh = "Mở lại kỳ để kiểm sự kiện đã dời ngày";

    private async Task<Guid> TenantNoKenhAsync()
    {
        var tenant = await TenantDoiChieuAsync();

        foreach (var quyen in new[] { "eCommerce.Reports.PeriodReopen", "eCommerce.Reports.ChannelPerformance" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }

        return tenant;
    }

    private async Task<List<RptChannelDailyPerformance>> OKenhCuaAsync(Guid tenant)
        => (await DocKenhAsync(tenant)).O;

    /// <summary>`SnapshotHash` băm lại từ read-model `REP-002` của tenant, đúng công thức của chốt kỳ.</summary>
    private Task<string> BamLaiKyAsync(Guid tenant, DateOnly tu, DateOnly den)
        => TrongUowAsync(async sp =>
        {
            var fact = await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>()
                .GetListAsync(x => x.BusinessDate >= tu && x.BusinessDate <= den);
            var agg = await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>()
                .GetListAsync(x => x.BusinessDate >= tu && x.BusinessDate <= den);

            return BamKyChot.Bam(
                agg.Select(x => new DongKy(x.BusinessDate, x.Nguon, x.DocumentCount, x.LineCount, x.Quantity, x.Revenue)), fact.Count);
        }, tenant);

    // ═════════════════════════ TC-58 (iii) ═════════════════════════

    /// <summary>
    /// Huỷ của ngày thuộc `K` ghi sau giờ chốt `K` nên đã đếm vào ngày `s`; `s` thuộc `K2` đã chốt. Mở lại `K` thì sự kiện về
    /// ngày gốc, chốt lại `K` được, ô `s` đứng yên và đối chiếu mở đúng một dòng lệch ở `K2`. BR-REP-003-008.
    /// </summary>
    [Fact]
    public async Task TC58_iii_su_kien_da_doi_sang_K2_da_chot__mo_roi_chot_lai_K__mot_dong_lech_o_K2()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantNoKenhAsync(), await HomNayAsync());
        var (dauK, cuoiK, dauK2) = (homNay.AddDays(-10), homNay.AddDays(-5), homNay.AddDays(-4));
        // `s` cũ hơn lookback: sau khi mở lại, chỉ phần "kỳ vừa đổi" của tập ngày còn thấy sự kiện.
        var (goc, s) = (homNay.AddDays(-8), dauK2);

        var don = await DonKenhLucAsync(tenant, LucVn(goc, 9));
        await DonKenhLucAsync(tenant, LucVn(s, 9));
        await ChotKyLucAsync(tenant, dauK, cuoiK, LucVn(dauK2, 9));
        await HuyKenhAsync(tenant, don, LucVn(goc, 10), LucVn(s, 10));

        await NhipKenhAsync(tenant);

        var o = await OKenhCuaAsync(tenant);
        Assert.Equal((1, 1), (Assert.Single(o, x => x.BusinessDate == s).GrossOrders,
            Assert.Single(o, x => x.BusinessDate == s).CancelledOrders));
        Assert.Equal(1, o.Sum(x => x.CancelledOrders));

        await ChotKyLucAsync(tenant, dauK2, homNay.AddDays(-1), LucVn(homNay, 0));
        var kyK = Assert.Single(await KyTonAsync(tenant), x => x.FromDate == dauK);
        await TrongUowAsync(sp => MoLaiAsync(sp, kyK.Id, LyDoMoKenh), tenant);

        await NhipKenhAsync(tenant);

        var (luot, _, sauMo) = await DocKenhAsync(tenant);
        Assert.All(luot, x => Assert.Equal((RepRunStatus.Succeeded, (string?)null), (x.Status, x.LastErrorCode)));
        Assert.Equal(1, Assert.Single(sauMo, x => x.BusinessDate == goc).CancelledOrders);
        Assert.Equal(1, Assert.Single(sauMo, x => x.BusinessDate == s).CancelledOrders);   // ô của K2 đứng yên

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, dauK, cuoiK)).Status);

        var doiChieu = await L3KenhAsync(tenant, homNay);

        Assert.Equal(RepRunStatus.Succeeded, doiChieu.Status);
        var lech = Assert.Single(await LechKenhAsync(tenant));
        Assert.Equal((s, RepMismatchKind.SoChungTu, "web:-:CancelledOrders"), (lech.FactDate, lech.MismatchKind, lech.FactKey));
    }

    // ═════════════════════════ TC-50 (i) ═════════════════════════

    /// <summary>
    /// Đơn đối soát xác nhận TRƯỚC giờ chốt nhưng lúc chốt chưa có fact; ngày giao nằm trong kỳ, ngày xác nhận thì không. Hai lượt
    /// chạy sau chốt phải ghi đơn vào cùng một ngày, cùng số tiền (`D-720`). BR-REP-003-003, 008.
    /// </summary>
    [Fact]
    public async Task TC50_i_don_xac_nhan_truoc_luc_chot_chua_co_fact__REP002_va_REP003_cung_mot_ngay_lech_0_dong()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var cuoiKy = homNay.AddDays(-3);
        var ngayXacNhan = cuoiKy.AddDays(1);

        var don = await DonKenhLucAsync(tenant, LucVn(cuoiKy, 9));
        // Lượt trước khi đơn được xác nhận: đặt mốc, nên lượt sau chốt coi các ngày đã chốt là ngày đọc lại.
        await LuotTuDongAsync(tenant);
        await GiaoAsync(tenant, don, LucVn(ngayXacNhan, 10), LucVn(cuoiKy, 12));
        await ChotKyLucAsync(tenant, cuoiKy.AddDays(-5), cuoiKy, LucVn(cuoiKy.AddDays(2), 9));
        Assert.Empty(await FactAsync(tenant));

        await LuotTuDongAsync(tenant);
        await NhipKenhAsync(tenant);

        Assert.Equal(ngayXacNhan, Assert.Single(await FactAsync(tenant)).BusinessDate);
        var doanhThu = (await GopAsync(tenant))
            .Where(x => x.Nguon == NguonBaoCao.DonHang && x.Revenue != 0m)
            .Select(x => (x.BusinessDate, x.Revenue))
            .ToList();
        var (luot, _, o) = await DocKenhAsync(tenant);
        var kenh = o.Where(x => x.RevenueOrderCount > 0)
            .Select(x => (x.BusinessDate, Tien: x.GrossRevenueAmount - x.DiscountAmount))
            .ToList();

        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot).Status);
        Assert.Equal([(ngayXacNhan, 100_000m)], doanhThu);
        Assert.Equal(doanhThu, kenh);
    }

    // ═════════════════════════ TC-47 — khoá ô: rebuild ‖ L2 ═════════════════════════

    /// <summary>
    /// (i)(iv): lượt trước giữ giao dịch mở SAU khoá ô (bộ ghi mà rebuild gọi); L2 phải xếp hàng ở khoá ô, rồi tính theo nguồn lúc
    /// nó được khoá, kể cả đơn tạo trong lúc nó đang chờ. BR-REP-003-003.
    /// </summary>
    [Fact]
    public async Task TC47_i_iv_L2_cho_khoa_o_cua_luot_ghi_dang_mo__o_dung_mot_bo_dong_theo_nguon_moi()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonKenhLucAsync(tenant, VuaXong(homNay));

        await using var truoc = await MoAsync(sp => GhiOKenhAsync(sp, homNay), tenant);
        await DonKenhLucAsync(tenant, VuaXong(homNay));
        var l2 = NhipKenhAsync(tenant);

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianGiuO, l2), "L2 không chờ khoá ô.");
        await DonKenhLucAsync(tenant, VuaXong(homNay));
        await truoc.CommitAsync();
        await l2;

        var (luot, _, o) = await DocKenhAsync(tenant);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (Assert.Single(luot).Status, Assert.Single(luot).LastErrorCode));
        Assert.Equal((homNay, 3), (Assert.Single(o).BusinessDate, Assert.Single(o).GrossOrders));
    }

    /// <summary>(ii): giữ khoá ô quá hạn ⇒ lượt L2 `eCommerce:Lock:0001`, ô và mốc không đổi. Hạn rút còn 1 giây. BR-REP-003-003.</summary>
    [Fact]
    public async Task TC47_ii_khoa_o_giu_qua_han__L2_Lock_0001__o_va_moc_khong_doi()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonKenhLucAsync(tenant, VuaXong(homNay));
        await NhipKenhAsync(tenant);
        var mocTruoc = Assert.Single((await DocKenhAsync(tenant)).Moc).ReadThroughUtc;
        await DonKenhLucAsync(tenant, VuaXong(homNay));
        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;
        var han = tuyChon.ChoKhoaGhiGiay;

        await using var giu = await MoAsync(async sp =>
        {
            await sp.GetRequiredService<IKhoaBaoCao>().GiuOAsync(RepProjection.HieuSuatKenh, homNay);
            return true;
        }, tenant);

        try
        {
            tuyChon.ChoKhoaGhiGiay = 1;
            await NhipKenhAsync(tenant);
        }
        finally
        {
            tuyChon.ChoKhoaGhiGiay = han;
        }

        var (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal(2, luot.Count);
        Assert.Equal((RepRunStatus.Failed, eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa), (luot[1].Status, luot[1].LastErrorCode));
        Assert.Equal(1, Assert.Single(o).GrossOrders);
        Assert.Equal(mocTruoc, Assert.Single(moc).ReadThroughUtc);
    }

    // ═════════════════════════ TC-42 (iii)(iv)(vi) — cổng kỳ chốt, phần kênh ═════════════════════════

    /// <summary>Kỳ một ngày đã có fact và ô kênh, rồi thêm một đơn đã tổng hợp `REP-002` nhưng ô kênh còn cũ.</summary>
    private async Task<(Guid Tenant, DateOnly Ngay)> OKenhCuAsync()
    {
        var (tenant, ngay) = (await TenantNoKenhAsync(), (await HomNayAsync()).AddDays(-2));
        await DonCoOAsync(tenant, ngay);
        await DonAsync(tenant, ngay);
        await TongHopTayAsync(tenant, ngay, ngay);
        return (tenant, ngay);
    }

    /// <summary>
    /// (iii): L2 đã qua cổng kỳ chốt (giữ khoá shared) và còn đang ghi, rào bằng khoá ô ⇒ chốt kỳ chờ, đọc và băm sau commit.
    /// BR-REP-003-002, 008.
    /// </summary>
    [Fact]
    public async Task TC42_iii_kenh__chot_ky_cho_luot_L2_da_qua_cong_commit_roi_moi_doc()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = await OKenhCuAsync();

        await using var rao = await MoAsync(async sp =>
        {
            await sp.GetRequiredService<IKhoaBaoCao>().GiuOAsync(RepProjection.HieuSuatKenh, ngay);
            return true;
        }, tenant);
        var l2 = NhipKenhAsync(tenant);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianGiuO, l2), "L2 không tới được khoá ô.");

        var chot = ChotThatAsync(tenant, ngay, ngay);

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ lượt L2 còn mở.");
        await rao.CommitAsync();
        await l2;

        // `D-755` (2), `D-768` (1): ô kênh L2 vừa ghi chưa được so nên lượt này không chốt.
        var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Contains("vừa đổi sau khi đối chiếu", LyDoBamLai(doi));
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
        Assert.Empty(await LechTonAsync(tenant));
        var ky = await ChotThatAsync(tenant, ngay, ngay);

        var (luot, _, o) = await DocKenhAsync(tenant);
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot).Status);
        Assert.Equal(2, Assert.Single(o).GrossOrders);
        Assert.Equal((RepPeriodStatus.DaChot, await BamLaiKyAsync(tenant, ngay, ngay)), (ky.Status, ky.SnapshotHash));
        Assert.Empty(await LechKenhAsync(tenant));
    }

    /// <summary>(iv): chốt kỳ đang giữ khoá, lượt L2 tới sau phải chờ rồi `0011`, ô không đổi. BR-REP-003-002.</summary>
    [Fact]
    public async Task TC42_iv_kenh__L2_toi_khi_chot_ky_dang_giu_khoa__cho_roi_0011__o_khong_doi()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantNoKenhAsync(), (await HomNayAsync()).AddDays(-2));
        await DonCoOAsync(tenant, ngay);
        var truoc = Assert.Single(await OKenhCuaAsync(tenant));

        await using var chot = await MoAsync(sp => ChotAsync(sp, ngay), tenant);
        await DonKenhLucAsync(tenant, LucVn(ngay, 11));
        var l2 = NhipKenhAsync(tenant);

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, l2), "L2 không chờ lượt chốt kỳ còn mở.");
        await chot.CommitAsync();
        await l2;

        var (luot, _, o) = await DocKenhAsync(tenant);
        var loi = Assert.Single(luot);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KyDaChot), (loi.Status, loi.LastErrorCode));
        var sau = Assert.Single(o);
        Assert.Equal((truoc.RunId, 1), (sau.RunId, sau.GrossOrders));
        Assert.Equal((await chot.DaLam).SnapshotHash, await BamLaiKyAsync(tenant, ngay, ngay));
    }

    /// <summary>
    /// (vi): rebuild `{D1, D2}` dừng GIỮA hai UoW ngày (rào bằng khoá dòng lượt xếp sau UoW `D1`). Chốt kỳ không chờ; ô `D1` giữ số
    /// vừa commit; `D2` `0011`, lượt `PartiallySucceeded` tới `D1`. BR-REP-003-002.
    /// </summary>
    [Fact]
    public async Task TC42_vi_kenh__chot_ky_giua_hai_UoW_ngay_cua_rebuild__khong_cho__D2_0011()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantNoKenhAsync(), await HomNayAsync());
        var (d1, d2) = (homNay.AddDays(-3), homNay.AddDays(-2));
        await DonCoOAsync(tenant, d1);
        await DonCoOAsync(tenant, d2);
        await DonAsync(tenant, d1);
        await TongHopTayAsync(tenant, d1, d1);

        var lan = await TrongUowAsync(sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(
            new StartRebuildInput
            {
                FromDate = d1, ToDate = d2, Projection = RepProjection.HieuSuatKenh, Reason = "Rebuild kênh " + Guid.NewGuid()
            }), tenant);

        await using var raoD1 = await MoAsync(async sp =>
        {
            await sp.GetRequiredService<IKhoaBaoCao>().GiuOAsync(RepProjection.HieuSuatKenh, d1);
            return true;
        }, tenant);
        var worker = MotLuotWorkerAsync<ReportRebuildWorker>(tenant);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianGiuO, worker), "Rebuild không tới được khoá ô D1.");

        // Xếp hàng ở khoá dòng lượt trong lúc UoW D1 đang giữ nó: được khoá ngay khi D1 commit, trước UoW D2.
        var xepHang = MoAsync(async sp =>
        {
            await sp.GetRequiredService<IKhoaBaoCao>().GiuDongLuotAsync(lan.Id, 30);
            return true;
        }, tenant);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianDongLuot, xepHang));

        await raoD1.CommitAsync();
        await using var giuDong = await xepHang;
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianDongLuot, worker), "Rebuild không dừng giữa hai ngày.");

        var ky = await ChotThatAsync(tenant, d1, d2);

        Assert.Equal((RepPeriodStatus.DaChot, await BamLaiKyAsync(tenant, d1, d2)), (ky.Status, ky.SnapshotHash));
        var luc = await OKenhCuaAsync(tenant);
        Assert.Equal((lan.Id, 2), (Assert.Single(luc, x => x.BusinessDate == d1).RunId,
            Assert.Single(luc, x => x.BusinessDate == d1).GrossOrders));

        await giuDong.CommitAsync();
        await worker;

        var run = await DocLuotAsync(lan.Id, tenant);
        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, ReportingErrorCodes.KyDaChot, (DateOnly?)d1),
            (run.Status, run.LastErrorCode, run.CheckpointDate));
        Assert.NotEqual(lan.Id, Assert.Single(await OKenhCuaAsync(tenant), x => x.BusinessDate == d2).RunId);
    }

    // ═════════════════════════ TC-41 (iii)(iv) — phần kênh ═════════════════════════

    /// <summary>
    /// (iii): đơn thuộc kỳ đã chốt bị huỷ ở `D+5` ⇒ lượt không `0011`, ô `D` giữ nguyên, ô `D+5` đếm huỷ. Kèm một lượt huỷ xảy ra
    /// ngày `D`, ghi nhận `D+1` TRƯỚC giờ chốt: thuộc ảnh chốt nên ở lại ngày gốc, không dời sang `D+1`. BR-REP-003-011.
    /// </summary>
    [Fact]
    public async Task TC41_iii_huy_sau_khi_chot_ky__luot_khong_0011__o_ngay_goc_giu_nguyen__dem_o_ngay_huy()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (d, dHuy) = (homNay.AddDays(-8), homNay.AddDays(-3));
        var don = await DonKenhLucAsync(tenant, LucVn(d, 9));
        var donGhiTre = await DonKenhLucAsync(tenant, LucVn(d, 9));
        await HuyKenhAsync(tenant, donGhiTre, LucVn(d, 23), LucVn(d.AddDays(1), 8));
        await GhiKenhAsync(tenant, d);
        var truoc = Assert.Single(await OKenhCuaAsync(tenant));
        await ChotKyLucAsync(tenant, d.AddDays(-1), d, LucVn(d.AddDays(1), 9));
        await HuyKenhAsync(tenant, don, LucVn(dHuy, 10), LucVn(dHuy, 10));

        await NhipKenhAsync(tenant);

        var (luot, _, o) = await DocKenhAsync(tenant);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (Assert.Single(luot).Status, Assert.Single(luot).LastErrorCode));
        var goc = Assert.Single(o, x => x.BusinessDate == d);
        Assert.Equal((truoc.RunId, 2, 1), (goc.RunId, goc.GrossOrders, goc.CancelledOrders));
        Assert.DoesNotContain(o, x => x.BusinessDate == d.AddDays(1));
        Assert.Equal(1, Assert.Single(o, x => x.BusinessDate == dHuy).CancelledOrders);
    }

    /// <summary>
    /// (iv): shop `S` chỉ có một đơn ở `D2`, đơn rời shop ⇒ rebuild không để lại số cũ của `S`. Lỗi tiêm lúc ghi ô `D2` (trigger
    /// PostgreSQL theo tenant): `D1` đã commit số mới, `D2` không đổi, `D3` không chạy; chạy tiếp thì đủ. BR-REP-003-003, 011.
    /// </summary>
    [Fact]
    public async Task TC41_iv_rebuild_loi_o_ngay_thu_hai__D1_moi_D2_D3_khong_doi__chay_tiep_thi_het_so_cu_cua_shop()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantNoKenhAsync(), await HomNayAsync());
        var (d1, d2, d3) = (homNay.AddDays(-4), homNay.AddDays(-3), homNay.AddDays(-2));
        var shop = Guid.NewGuid();
        await DonAsync(tenant, d1);
        var donShop = await DonAsync(tenant, d2);
        await SuaAsync("""update "OrdOrders" set "ChannelShopId" = $2 where "Id" = $1""", donShop, shop);
        await DonAsync(tenant, d3);
        await TongHopTayAsync(tenant, d1, d3);
        foreach (var ngay in new[] { d1, d2, d3 })
        {
            await GhiKenhAsync(tenant, ngay);
        }

        var truoc = await OKenhCuaAsync(tenant);
        Assert.Equal(shop, Assert.Single(truoc, x => x.BusinessDate == d2).ChannelShopId);

        await DonAsync(tenant, d1);
        await DonAsync(tenant, d2);
        await DonAsync(tenant, d3);
        await SuaAsync("""update "OrdOrders" set "ChannelShopId" = null where "Id" = $1""", donShop);
        await TongHopTayAsync(tenant, d1, d3);

        var ten = "qa_n339_" + tenant.ToString("N");
        RepRunLog run;

        await using (var tao = ha.Nguon.CreateCommand(
            $"""
            create function {ten}() returns trigger language plpgsql as $$ begin raise exception 'qa tiem loi'; end $$;
            create trigger {ten} before insert on "RptChannelDailyPerformance" for each row
                when (new."TenantId" = '{tenant}'::uuid and new."BusinessDate" = date '{d2:yyyy-MM-dd}') execute function {ten}();
            """))
        {
            await tao.ExecuteNonQueryAsync();
        }

        try
        {
            run = await RebuildAsync(tenant, d1, d3, RepProjection.HieuSuatKenh);
        }
        finally
        {
            await using var bo = ha.Nguon.CreateCommand(
                $"""drop trigger {ten} on "RptChannelDailyPerformance"; drop function {ten}();""");
            await bo.ExecuteNonQueryAsync();
        }

        Assert.Equal((RepRunStatus.PartiallySucceeded, (DateOnly?)d1), (run.Status, run.CheckpointDate));
        var giua = await OKenhCuaAsync(tenant);
        Assert.Equal((run.Id, 2), (Assert.Single(giua, x => x.BusinessDate == d1).RunId,
            Assert.Single(giua, x => x.BusinessDate == d1).GrossOrders));

        foreach (var ngay in new[] { d2, d3 })
        {
            var (cu, moi) = (Assert.Single(truoc, x => x.BusinessDate == ngay), Assert.Single(giua, x => x.BusinessDate == ngay));
            Assert.Equal((cu.Id, cu.ChannelShopId, 1), (moi.Id, moi.ChannelShopId, moi.GrossOrders));
        }

        await TrongUowAsync(sp => sp.GetRequiredService<IReportAdminAppService>().ResumeRebuildAsync(run.Id), tenant);
        await MotLuotWorkerAsync<ReportRebuildWorker>(tenant);

        Assert.Equal(RepRunStatus.Succeeded, (await DocLuotAsync(run.Id, tenant)).Status);
        var sau = await OKenhCuaAsync(tenant);
        Assert.DoesNotContain(sau, x => x.ChannelShopId == shop);
        Assert.Equal(
            [(d1, 2), (d2, 2), (d3, 2)],
            sau.OrderBy(x => x.BusinessDate).Select(x => (x.BusinessDate, x.GrossOrders)));
    }

    // ═════════════════════════ Màn kênh: nhãn "trong ngày" và lượt gần nhất ═════════════════════════

    /// <summary>TC-30 phần nhãn: công tắc tắt hoặc nhịp job quá thưa thì màn kênh KHÔNG ghi "trong ngày". BR-REP-003-013.</summary>
    [Theory]
    [InlineData(null, null, true)]
    [InlineData("Reporting.KenhTrongNgay", "false", false)]
    [InlineData("Reporting.NhipJobPhut", "30", false)]
    public async Task TC30_man_kenh__IsIntraday_theo_cong_tac_va_nhip(string? ten, string? giaTri, bool mongDoi)
    {
        var tenant = await TenantDocKenhAsync();

        // `NhipJobPhut` chỉ đặt được ở phạm vi toàn hệ thống nên trả lại mặc định sau ca.
        Task DatAsync(string? moi) => ten is null
            ? Task.CompletedTask
            : TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<ISettingManager>().SetGlobalAsync(ten, moi);
                return true;
            });

        try
        {
            await DatAsync(giaTri);

            Assert.Equal(mongDoi, (await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(Ba(1), Ba(31))))).IsIntraday);
        }
        finally
        {
            await DatAsync(null);
        }
    }

    /// <summary>Lượt ĐỐI CHIẾU không phải lượt ghi: màn kênh chưa có lượt ghi nào thì vẫn trống, dù đối chiếu đã chạy.</summary>
    [Fact]
    public async Task Kenh_LatestRunStatus_bo_qua_luot_doi_chieu()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantNoKenhAsync(), (await HomNayAsync()).AddDays(-2));
        await DonCoOAsync(tenant, ngay);

        await DoiChieuThatAsync(tenant, ngay, ngay, RepProjection.HieuSuatKenh);

        Assert.Contains(await LuotDoiChieuAsync(tenant), x => x.Projection == RepProjection.HieuSuatKenh);
        var doc = await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(ngay, ngay)));
        Assert.Equal(((RepRunStatus?)null, (DateTime?)null), (doc.LatestRunStatus, doc.LastSuccessAtUtc));
    }
}

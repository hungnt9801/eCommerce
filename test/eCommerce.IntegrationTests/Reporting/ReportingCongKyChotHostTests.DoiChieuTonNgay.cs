using System.Collections.Concurrent;
using System.Globalization;
using eCommerce.Inventory;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §9.1 lát 5a trên Host thật + PostgreSQL: đối chiếu và chốt kỳ với bộ so `TonKhoNgay` thật (sổ cái, adapter giá
/// vốn, EF, khoá và unique index dòng lệch mở). Mỗi ca một tenant mới. TC-08, TC-46, TC-53; `D-578`, `D-722`, `D-728`, `D-741`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private async Task<Guid> TenantDoiChieuAsync()
    {
        var tenant = await TenantTonMoiAsync();
        await SuaAsync(
            """
            insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
            values (gen_random_uuid(), $1, 'eCommerce.Reports.Reconcile', 'R', 'admin')
            """, tenant);
        return tenant;
    }

    /// <summary>Giá vốn ĐÃ DUYỆT, hiệu lực từ <paramref name="tu"/> (trống ⇒ từ trước mọi ngày của ca).</summary>
    private Task GieoGiaTonAsync(Guid tenant, string sku, decimal gia, DateOnly? tu = null)
        => SuaAsync(
            """
            insert into "PrcCostPrices"
                ("Id","TenantId","Sku","AmountValue","CurrencyCode","EffectiveFrom","ApprovedBy","ApprovedAtUtc",
                 "ExtraProperties","ConcurrencyStamp","CreationTime")
            values (gen_random_uuid(), $1, $2, $3, 'VND', $4, gen_random_uuid(), now(), '{}', 'r5a', now())
            """, tenant, sku, gia, tu ?? new DateOnly(2000, 1, 1));

    private Task DoiGiaTonAsync(Guid tenant, decimal gia)
        => SuaAsync("""update "PrcCostPrices" set "AmountValue" = $2 where "TenantId" = $1""", tenant, gia);

    private Task<KyChotDto> ChotThatAsync(Guid tenant, DateOnly tu, DateOnly den)
        => TrongUowAsync(sp => sp.GetRequiredService<IReportAdminAppService>().ClosePeriodAsync(
            new ClosePeriodInput { FromDate = tu, ToDate = den, Reason = LyDoChot }), tenant);

    private async Task ChotBiChanAsync(Guid tenant, DateOnly tu, DateOnly den)
    {
        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChotThatAsync(tenant, tu, den));
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
    }

    private Task<KetQuaDoiChieuDto> DoiChieuThatAsync(
        Guid tenant, DateOnly tu, DateOnly den, RepProjection? phepChieu = RepProjection.TonKhoNgay)
        => TrongUowAsync(sp => sp.GetRequiredService<IReportAdminAppService>().RunReconciliationAsync(
            new RunReconciliationInput { FromDate = tu, ToDate = den, Projection = phepChieu }), tenant);

    private Task<List<RepConsistencyCheck>> LechTonAsync(Guid tenant)
        => TrongUowAsync(
            async sp => (await sp.GetRequiredService<IRepository<RepConsistencyCheck, Guid>>().GetListAsync())
                .OrderBy(x => x.FactDate).ThenBy(x => x.FactKey, StringComparer.Ordinal).ToList(),
            tenant);

    private Task<List<RepPeriodClose>> KyTonAsync(Guid tenant)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().GetListAsync(), tenant);

    private Task<List<RepRunLog>> LuotDoiChieuAsync(Guid tenant)
        => TrongUowAsync(
            sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetListAsync(x => x.JobName == RepRunLog.TenJob.Reconcile),
            tenant);

    /// <summary>TC-08 (ii)(iii)(iv)(vi)(vii), TC-46 (ii)(iii), R4.</summary>
    [Fact]
    public async Task TC08_TC46_lech_mot_dong_chi_phat_hien_luc_chot__0014_lui_ca_giao_dich__rebuild_roi_chot_ngay_thi_dong()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 1, ngay);
        await GieoGiaTonAsync(tenant, "A", 101m);
        await GhiTuLauAsync(tenant);

        // R4: kỳ chưa có số `TonKhoNgay` thì chưa chốt được.
        await ChotBiChanAsync(tenant, ngay, ngay);

        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);                     // `0014` kế tiếp chỉ còn do `TonKhoNgay`
        await DoiGiaTonAsync(tenant, 100m);                                 // read-model 101, nguồn 100: lệch 1 đồng

        // Lệch chỉ được thấy TRONG lần chốt: 0014 và lùi cả giao dịch.
        await ChotBiChanAsync(tenant, ngay, ngay);
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
        Assert.Empty(await LechTonAsync(tenant));
        Assert.Empty(await LuotDoiChieuAsync(tenant));

        var kq = await DoiChieuThatAsync(tenant, ngay, ngay);

        Assert.Equal((1, 1, 1), (kq.SoNgayDaSo, kq.SoDongLech, kq.SoDongLechMoi));
        var dong = Assert.Single(await LechTonAsync(tenant));
        Assert.Equal((RepProjection.TonKhoNgay, RepMismatchKind.GiaTri, ngay, (DateTime?)null),
            (dong.Projection, dong.MismatchKind, dong.FactDate, dong.ResolvedAtUtc));
        Assert.Equal(0, decimal.Compare(dong.Delta!.Value, 1m));
        var luot = Assert.Single(await LuotDoiChieuAsync(tenant));
        Assert.Equal((RepProjection.TonKhoNgay, RepRunStatus.Succeeded, (Guid?)luot.Id), (luot.Projection, luot.Status, dong.DetectedByRunId));

        await DoiGiaTonAsync(tenant, 98m);                                  // vẫn lệch, số khác
        var lan2 = await DoiChieuThatAsync(tenant, ngay, ngay);
        Assert.Equal((1, 0, 0), (lan2.SoDongLech, lan2.SoDongLechMoi, lan2.SoDongDaDong));

        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);
        Assert.Null(Assert.Single(await LechTonAsync(tenant)).ResolvedAtUtc);    // rebuild không tự đóng

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
        var daDong = Assert.Single(await LechTonAsync(tenant));
        Assert.NotNull(daDong.ResolvedAtUtc);
        Assert.Null(daDong.ResolvedBy);

        var lan3 = await DoiChieuThatAsync(tenant, ngay, ngay);
        Assert.Equal((0, 0), (lan3.SoDongLech, lan3.SoDongDaDong));
        Assert.Equal(daDong.ResolvedAtUtc, Assert.Single(await LechTonAsync(tenant)).ResolvedAtUtc);
    }

    /// <summary>`D-728` ⑥ (i)(ii), phần `TonKhoNgay`; SKU dài 64 ký tự để `FactKey` chạm độ dài lớn nhất của cột.</summary>
    [Fact]
    public async Task D728_i_ii_gia_von_duyet_muon_chan_chot_ky__rebuild_thi_chot_duoc__SKU_khong_gia_von_khong_chan()
    {
        var (tenant, ngay, dai) = (await TenantDoiChieuAsync(), NgayMoi(), new string('K', 64));
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, dai, 3, ngay);
        await NhapAsync(tenant, kho, "KHONG-GIA", 5, ngay);
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);

        // Chưa có giá vốn ở cả hai vế ⇒ khớp.
        var truoc = await DoiChieuThatAsync(tenant, ngay, ngay);
        Assert.Equal((0, 0), (truoc.SoDongLech, truoc.SoDongLechMoi));

        await GieoGiaTonAsync(tenant, dai, 100m, ngay.AddDays(-10));
        await DoiChieuThatAsync(tenant, ngay, ngay);

        var dong = Assert.Single(await LechTonAsync(tenant));
        Assert.Equal((RepMismatchKind.GiaTri, $"{kho:N}:{dai}:InventoryValueAmount"), (dong.MismatchKind, dong.FactKey));
        Assert.Equal(((decimal?)300m, (decimal?)null, (decimal?)null), (dong.ExpectedValue, dong.ActualValue, dong.Delta));
        await ChotBiChanAsync(tenant, ngay, ngay);

        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
        Assert.NotNull(Assert.Single(await LechTonAsync(tenant)).ResolvedAtUtc);
    }

    /// <summary>`D-728` ⑥ (iii)(iv).</summary>
    [Fact]
    public async Task D728_iii_iv_doi_gia_von_thi_Delta_bang_chenh_lech__doi_sau_khi_chot_thi_o_giu_nguyen_va_chot_ky_sau_duoc()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, ngay);
        await GhiTuLauAsync(tenant);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await RebuildTonNgayAsync(tenant, ngay, ngay.AddDays(1));

        await DoiGiaTonAsync(tenant, 120m);
        await DoiChieuThatAsync(tenant, ngay, ngay);
        var dong = Assert.Single(await LechTonAsync(tenant));
        Assert.Equal(((decimal?)1200m, (decimal?)1000m, (decimal?)-200m), (dong.ExpectedValue, dong.ActualValue, dong.Delta));

        await DoiGiaTonAsync(tenant, 100m);
        Assert.Equal(1, (await DoiChieuThatAsync(tenant, ngay, ngay)).SoDongDaDong);
        await RebuildVongQuayAsync(tenant, ngay, ngay);
        await ChotThatAsync(tenant, ngay, ngay);
        var anh = BamAnhTon(await AnhTonNgayAsync(tenant, ngay));

        await DoiGiaTonAsync(tenant, 120m);
        var sauChot = await DoiChieuThatAsync(tenant, ngay, ngay);

        Assert.Equal((1, 1), (sauChot.SoDongLech, sauChot.SoDongLechMoi));
        Assert.Equal(anh, BamAnhTon(await AnhTonNgayAsync(tenant, ngay)));
        await RebuildTonNgayAsync(tenant, ngay.AddDays(1), ngay.AddDays(1));
        await RebuildVongQuayAsync(tenant, ngay.AddDays(1), ngay.AddDays(1));
        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay.AddDays(1), ngay.AddDays(1))).Status);
        Assert.Equal(ngay, Assert.Single(await LechTonAsync(tenant), x => x.ResolvedAtUtc == null).FactDate);
    }

    /// <summary>TC-53, `D-722` ⑥ phần dòng lệch ở kỳ chốt: đối chiếu gọi bằng tay (làn L3 là lát 5b).</summary>
    [Fact]
    public async Task TC53_but_toan_lui_vao_thang_da_chot__o_giu_nguyen__dong_lech_mo_o_ngay_cuoi_thang__chot_thang_sau_duoc()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        var (dauM, cuoiM) = (new DateOnly(2023, 3, 1), new DateOnly(2023, 3, 31));
        var (dauSau, cuoiSau) = (cuoiM.AddDays(1), new DateOnly(2023, 4, 30));
        await NhapAsync(tenant, kho, "A", 5, dauM.AddDays(-9));
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, dauM, cuoiM);
        await RebuildVongQuayAsync(tenant, dauM, cuoiM);
        await ChotThatAsync(tenant, dauM, cuoiM);
        var anhCuoiM = BamAnhTon(await AnhTonNgayAsync(tenant, cuoiM));

        await NhapAsync(tenant, kho, "A", 10, dauM.AddDays(14));
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, dauSau, cuoiSau);
        await RebuildVongQuayAsync(tenant, dauSau, cuoiSau);

        var ngayMoDau = Assert.Single(await AnhTonNgayAsync(tenant, dauSau));
        var ngayKe = Assert.Single(await AnhTonNgayAsync(tenant, dauSau.AddDays(1)));
        Assert.Equal((15m, ngayMoDau.ClosingOnHand), (ngayMoDau.OpeningQty, ngayKe.OpeningQty));
        Assert.Equal(anhCuoiM, BamAnhTon(await AnhTonNgayAsync(tenant, cuoiM)));

        await DoiChieuThatAsync(tenant, cuoiM, cuoiM);

        var mo = await LechTonAsync(tenant);
        Assert.Equal(
            [(cuoiM, "ClosingAvailable", (decimal?)-10m), (cuoiM, "ClosingOnHand", (decimal?)-10m)],
            mo.Select(x => (x.FactDate, x.FactKey.Split(':')[^1], x.Delta)));

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, dauSau, cuoiSau)).Status);
        Assert.All(await LechTonAsync(tenant), x => Assert.Null(x.ResolvedAtUtc));
    }

    /// <summary>TC-08 (xii) trên unique index dòng mở thật: lượt sau chèn tiếp, không trùng khoá, không đóng nhầm.</summary>
    [Fact]
    public async Task TC08_xii_500_SKU_tren_PostgreSQL__200_400_500_dong_mo__0_dong_bi_dong()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapNhieuAsync(tenant, kho, ngay, Enumerable.Range(0, 500).Select(i => $"N{i:0000}"));
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await SuaAsync(
            """
            update "RptInventoryDailySnapshots" set "ClosingOnHand" = "ClosingOnHand" + 1 where "TenantId" = $1
            """, tenant);

        var quaTungLan = new List<(int Lech, int Moi, int Dong, int Mo)>();

        for (var lan = 0; lan < 3; lan++)
        {
            var kq = await DoiChieuThatAsync(tenant, ngay, ngay);
            var mo = (await LechTonAsync(tenant)).Count(x => x.ResolvedAtUtc == null);
            quaTungLan.Add((kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong, mo));
        }

        Assert.Equal([(500, 200, 0, 200), (500, 200, 0, 400), (500, 100, 0, 500)], quaTungLan);
        var tatCa = await LechTonAsync(tenant);
        Assert.Equal(500, tatCa.Count);
        Assert.Equal(500, tatCa.Select(x => x.FactKey).Distinct().Count());

        await ChotBiChanAsync(tenant, ngay, ngay);
        Assert.Equal(500, (await LechTonAsync(tenant)).Count(x => x.ResolvedAtUtc == null));
    }

    /// <summary>TC-46 (viii), `D-741`, `R10` trên Host thật: phép lọc phép chiếu của câu đếm phải dịch được sang SQL.</summary>
    [Fact]
    public async Task TC46_viii_D741_cong_tac_tat__chi_dinh_TonKhoNgay_0013__mac_dinh_van_chay__chot_ky_bo_qua_dong_lech_REP003()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 2, ngay);
        await GhiTuLauAsync(tenant);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);
        await DoiGiaTonAsync(tenant, 110m);
        await DoiChieuThatAsync(tenant, ngay, ngay);
        await ChotBiChanAsync(tenant, ngay, ngay);                           // công tắc bật: dòng lệch chặn

        var tuyChon = TuyChonBaoCao;
        var cu = tuyChon.BaoCaoTonKhoKenh;
        tuyChon.BaoCaoTonKhoKenh = false;
        using var traLai = new HoanTac(() => tuyChon.BaoCaoTonKhoKenh = cu);
        var soLuot = (await LuotDoiChieuAsync(tenant)).Count;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => DoiChieuThatAsync(tenant, ngay, ngay));
        Assert.Equal(ReportingErrorCodes.KhongHoTroRebuild, loi.Code);
        Assert.Equal(soLuot, (await LuotDoiChieuAsync(tenant)).Count);

        await DoiChieuThatAsync(tenant, ngay, ngay, phepChieu: null);
        Assert.Equal(
            [RepProjection.BanHang, RepProjection.TonKho],
            (await LuotDoiChieuAsync(tenant)).Where(x => x.Projection != RepProjection.TonKhoNgay)
                .Select(x => x.Projection).Order());
        Assert.Equal(soLuot + 2, (await LuotDoiChieuAsync(tenant)).Count);

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
        var dong = Assert.Single(await LechTonAsync(tenant));
        Assert.Equal((RepProjection.TonKhoNgay, (DateTime?)null), (dong.Projection, dong.ResolvedAtUtc));
    }

    /// <summary>NFR-013: trên UoW thật, log "Chốt kỳ xong" chỉ ra SAU khi giao dịch chốt commit.</summary>
    [Fact]
    public async Task NFR013_log_chot_ky_xong_chi_ra_sau_khi_giao_dich_commit()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var log = new NghePhep("Chốt kỳ xong " + ngay.ToString(CultureInfo.InvariantCulture));
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(log);

        await using var chot = await MoAsync(
            sp => sp.GetRequiredService<IReportAdminAppService>().ClosePeriodAsync(
                new ClosePeriodInput { FromDate = ngay, ToDate = ngay, Reason = LyDoChot }),
            tenant);

        Assert.Equal(RepPeriodStatus.DaChot, (await chot.DaLam).Status);
        Assert.Empty(log.Dong);

        await chot.CommitAsync();

        var (muc, noi) = Assert.Single(log.Dong);
        Assert.Equal(LogLevel.Information, muc);
        Assert.Matches(@"DurationMs \d+, BalanceMs \d+, MovementMs \d+, CostMs \d+, ReadModelMs \d+\.", noi);
    }

    /// <summary>
    /// `D-744` ⑥ (viii), `D-755` ⑥ (vii): bút toán lùi commit SAU lượt so, TRƯỚC lúc có khoá 3201 ⇒ `409`, bấm lại thì `0014`.
    /// Rào: một lượt ghi giữ khoá SHARED nên chốt kỳ đứng ở `GiuDeChotAsync`, lúc đó lượt so đã xong.
    /// </summary>
    [Fact]
    public async Task D744_viii_but_toan_lui_chen_giua_luot_quet_truoc_va_khoa__quet_lai__0014()
    {
        var (tenant, ngay, kho) = await KyDaTinhSoAsync();

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), tenant);
        var chot = ChotThatAsync(tenant, ngay, ngay);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ khoá 3201.");

        await NhapAsync(tenant, kho, "A", 10, ngay.AddDays(-1));
        await ghi.CommitAsync();

        // `D-755` (2), `D-768` (1): dưới khoá không quét lại, chỉ báo bấm lại; 0 dòng ghi.
        var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Contains("bút toán kho", LyDoBamLai(doi));
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
        Assert.Empty(await LechTonAsync(tenant));

        await GhiTuLauAsync(tenant);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChotThatAsync(tenant, ngay, ngay));
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
    }

    /// <summary>
    /// Vế log của (viii): `0014` không có log "Chốt kỳ xong", nên dùng cặp bút toán lùi triệt tiêu nhau (giữ rồi nhả): lần đầu
    /// `409`, số dư không đổi nên bấm lại chốt được.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D744_viii_log_BalanceRescanned_false__bam_lai_sau_but_toan_lui_chen_giua(bool chen)
    {
        var (tenant, ngay, kho) = await KyDaTinhSoAsync();
        var log = new NghePhep("Chốt kỳ xong " + ngay.ToString(CultureInfo.InvariantCulture));
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(log);

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), tenant);
        var chot = ChotThatAsync(tenant, ngay, ngay);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ khoá 3201.");

        if (chen)
        {
            var at = Gio(ngay.AddDays(-1));
            await NhaChoTonAsync(tenant, await GiuChoTonAsync(tenant, kho, "A", 1, at), at);
        }

        await ghi.CommitAsync();

        if (chen)
        {
            var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
            Assert.Contains("bút toán kho", LyDoBamLai(doi));
            Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
            await GhiTuLauAsync(tenant);
            chot = ChotThatAsync(tenant, ngay, ngay);
        }

        Assert.Equal(RepPeriodStatus.DaChot, (await chot).Status);

        // Cả hai nhánh: lượt chốt được không có vòng so lại nào phải đọc lại số dư (`D-769`).
        Assert.Contains("BalanceRescanned False,", Assert.Single(log.Dong).Noi);
    }

    /// <summary>Một kỳ một ngày đã tính số; bút toán gieo được lùi giờ GHI ra khỏi biên 15 phút của câu kiểm lại.</summary>
    private async Task<(Guid Tenant, DateOnly Ngay, Guid Kho)> KyDaTinhSoAsync()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 5, ngay);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);
        await GhiTuLauAsync(tenant);
        return (tenant, ngay, kho);
    }

    /// <summary>Một phiếu nhập nhiều dòng: một lần ghi sổ thay cho mỗi SKU một chứng từ.</summary>
    private Task<bool> NhapNhieuAsync(Guid tenant, Guid kho, DateOnly ngay, IEnumerable<string> cacSku)
        => TrongUowAsync(async sp =>
        {
            var ct = new StockDocument(
                Guid.NewGuid(), StockDocumentType.GoodsReceipt, "L5A-" + Guid.NewGuid().ToString("N")[..16], kho, Gio(ngay), null);
            await sp.GetRequiredService<IRepository<StockDocument, Guid>>().InsertAsync(ct, autoSave: true);
            await sp.GetRequiredService<IRepository<StockDocumentLine, Guid>>()
                .InsertManyAsync(cacSku.Select(sku => new StockDocumentLine(Guid.NewGuid(), ct.Id, sku, 1m)).ToList(), autoSave: true);
            await sp.GetRequiredService<StockPostingService>().GhiSoAsync(ct.Id, Gio(ngay));
            return true;
        }, tenant);

    /// <summary>Gom các dòng log có chứa <paramref name="dau"/>.</summary>
    private sealed class NghePhep(string dau) : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<(LogLevel Muc, string Noi)> _dong = new();

        public List<(LogLevel Muc, string Noi)> Dong => _dong.ToList();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var noi = formatter(state, exception);

            if (noi.Contains(dau, StringComparison.Ordinal))
            {
                _dong.Enqueue((logLevel, noi));
            }
        }

        public void Dispose()
        {
        }
    }
}

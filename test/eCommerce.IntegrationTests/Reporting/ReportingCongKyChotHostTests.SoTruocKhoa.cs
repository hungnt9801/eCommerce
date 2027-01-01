using System.Globalization;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát 8c — so trước khoá, xác nhận dưới khoá trên Host thật + PostgreSQL (`REP-003-arch` §5.7.4; `D-755` ⑥,
/// `D-769` ⑥). Chen bằng rào, không ngủ: hoặc một lượt ghi giữ khoá SHARED để chốt kỳ đứng ở khoá 3201 (lượt so đã xong), hoặc
/// cổng dấu vân bọc ngoài chạy một việc ngay trước lần đọc thứ hai (mọi phép so của vòng đầu đã xong, chưa xin khoá).
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static string LyDoBamLai(BusinessException loi)
    {
        Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        return (string)loi.Data["lyDo"]!;
    }

    private sealed class CongDauVanRao(ICongDauVan that, Func<Task> giuaVongSo) : ICongDauVan
    {
        public int SoLanDoc { get; private set; }

        public async Task<IReadOnlyList<DauVanO>> DocAsync(PhamViDauVan phamVi, CancellationToken ct = default)
        {
            if (++SoLanDoc == 2)
            {
                // Việc chen vào là của "người khác": không cho UoW đang mở của lượt chốt (`AsyncLocal`) đi theo.
                Task viec;

                using (ExecutionContext.SuppressFlow())
                {
                    viec = Task.Run(giuaVongSo, ct);
                }

                await viec;
            }

            return await that.DocAsync(phamVi, ct);
        }
    }

    /// <summary>
    /// Chốt kỳ bằng app service dựng tay quanh cổng dấu vân có rào; mọi phần còn lại là của Host. Dựng tay nên không qua
    /// interceptor: UoW do <see cref="TrongUowAsync{T}"/> mở. Trả số lần đọc dấu vân (một vòng so ⇒ 3).
    /// </summary>
    private Task<(KyChotDto Ky, int SoLanDoc)> ChotCoRaoAsync(Guid? tenant, DateOnly tu, DateOnly den, Func<Task> giuaVongSo)
        => TrongUowAsync(async sp =>
        {
            var cong = new CongDauVanRao(sp.GetRequiredService<ICongDauVan>(), giuaVongSo);
            var doiChieu = ActivatorUtilities.CreateInstance<DoiChieuBaoCaoService>(sp, cong);
            var admin = ActivatorUtilities.CreateInstance<ReportAdminAppService>(sp, doiChieu);
            admin.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();

            var ky = await admin.ClosePeriodAsync(new ClosePeriodInput { FromDate = tu, ToDate = den, Reason = LyDoChot });
            return (ky, cong.SoLanDoc);
        }, tenant);

    private Task<IReadOnlyList<DauVanO>> DocDauVanAsync(Guid? tenant, PhamViDauVan phamVi)
        => TrongUowAsync(sp => sp.GetRequiredService<ICongDauVan>().DocAsync(phamVi), tenant);

    // ═════════════════════════ D-755 ⑥ (i)(ii) — ô gộp và ô kênh đổi ═════════════════════════

    [Fact]
    public async Task D755_i_o_gop_doi_sau_vong_so_cuoi__truoc_khoa__409_khong_chot__bam_lai_thi_0014()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync());
        var chot = RiengAsync(sp => ChotAsync(sp, ngay));
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ khoá 3201.");

        await SuaAsync(
            """update "RptAggDailySales" set "Revenue" = "Revenue" + 1 where "TenantId" is null and "BusinessDate" = $1""", ngay);
        await ghi.CommitAsync();

        var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Contains("vừa đổi sau khi đối chiếu", LyDoBamLai(doi));
        Assert.Equal((0L, 0L), (await DemKyAsync(ngay), await DemLechAsync(ngay)));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => RiengAsync(sp => ChotAsync(sp, ngay)));
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
    }

    /// <summary>
    /// (ii) đổi trong lúc còn so ngoài khoá: số mới sai ⇒ `0014`; số mới đúng ⇒ chốt được, hash bằng băm tính lại từ DB. Vòng
    /// so lại phải đọc số MỚI của đúng dòng đã đọc ở vòng đầu.
    /// </summary>
    [Theory]
    [InlineData("RptAggDailySales", "Revenue", false)]
    [InlineData("RptAggDailySales", "Revenue", true)]
    [InlineData("RptChannelDailyPerformance", "GrossOrders", false)]
    [InlineData("RptChannelDailyPerformance", "GrossOrders", true)]
    public async Task D755_ii_o_gop_va_o_kenh_doi_trong_luc_so__vong_so_lai_thay_so_moi(string bang, string cot, bool soMoiDung)
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = (await TenantNoKenhAsync(), (await HomNayAsync()).AddDays(-2));
        await DonCoOAsync(tenant, ngay);
        var log = new NghePhep("Chốt kỳ xong " + ngay.ToString(CultureInfo.InvariantCulture));
        ha.Di.GetRequiredService<ILoggerFactory>().AddProvider(log);
        var sua = $"""update "{bang}" set "{cot}" = "{cot}" + $3 where "TenantId" = $1 and "BusinessDate" = $2""";

        if (soMoiDung)
        {
            await SuaAsync(sua, tenant, ngay, 1);      // vòng đầu thấy sai, rào sửa lại đúng
        }

        Task<(KyChotDto Ky, int SoLanDoc)> Chot()
            => ChotCoRaoAsync(tenant, ngay, ngay, () => SuaAsync(sua, tenant, ngay, soMoiDung ? -1 : 1));

        if (!soMoiDung)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(Chot);
            Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
            Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
            return;
        }

        var (ky, soLanDoc) = await Chot();

        Assert.Equal((RepPeriodStatus.DaChot, await BamLaiKyAsync(tenant, ngay, ngay)), (ky.Status, ky.SnapshotHash));
        Assert.Equal(4, soLanDoc);                     // hai vòng so rồi xác nhận dưới khoá
        var noi = Assert.Single(log.Dong).Noi;
        Assert.Contains("CompareRounds 2, RecomparedDays 1,", noi);
        Assert.Contains("BalanceRescanned True,", noi);
        Assert.Empty(await LechTonAsync(tenant));
    }

    // ═════════════════════════ D-755 ⑥ (iii)(v) — cổng dấu vân ═════════════════════════

    /// <summary>Một tenant có dòng ở cả năm bảng `Rpt*` của ngày Chủ nhật gần nhất đã qua.</summary>
    private async Task<(Guid Tenant, DateOnly ChuNhat)> NamBangAsync()
    {
        var homNay = await HomNayAsync();
        var chuNhat = homNay.AddDays(-(homNay.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)homNay.DayOfWeek));
        var tenant = await TenantNoKenhAsync();
        await DonCoOAsync(tenant, chuNhat);
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 5, chuNhat);
        await RebuildTonNgayAsync(tenant, chuNhat, chuNhat);
        await RebuildVongQuayAsync(tenant, chuNhat, chuNhat);
        return (tenant, chuNhat);
    }

    /// <summary>(iii): sửa một cột bằng SQL, giữ `Id` và số dòng ⇒ dấu vân của đúng ô đó đổi, ở từng bảng trong năm bảng.</summary>
    [Theory]
    [InlineData(BangDauVan.AnhTon, "RptInventoryDailySnapshots", "ClosingOnHand", "BusinessDate")]
    [InlineData(BangDauVan.FactBan, "RptFactSalesLines", "Quantity", "BusinessDate")]
    [InlineData(BangDauVan.OGop, "RptAggDailySales", "Revenue", "BusinessDate")]
    [InlineData(BangDauVan.OKenh, "RptChannelDailyPerformance", "GrossOrders", "BusinessDate")]
    [InlineData(BangDauVan.VongQuay, "RptInventoryTurnover", "ClosingQty", "PeriodEnd")]
    public async Task D755_iii_sua_mot_cot_giu_Id__dau_van_cua_dung_o_do_doi(BangDauVan bang, string ten, string cot, string cotNgay)
    {
        using var co = DatCoMocGiao(true);
        var (tenant, chuNhat) = await NamBangAsync();
        var phamVi = PhamViDauVan.Tinh(chuNhat, chuNhat, coRep003: true);
        var truoc = await DocDauVanAsync(tenant, phamVi);
        Assert.Equal(
            Enum.GetValues<BangDauVan>(), truoc.Where(x => x.Ngay == chuNhat).Select(x => x.Bang).Distinct().Order());

        await SuaAsync(
            $"""update "{ten}" set "{cot}" = "{cot}" + 1 where "TenantId" = $1 and "{cotNgay}" = $2""", tenant, chuNhat);
        var sau = await DocDauVanAsync(tenant, phamVi);

        var khac = sau.Except(truoc).ToList();
        Assert.Equal((bang, chuNhat), (Assert.Single(khac).Bang, khac[0].Ngay));
        Assert.Equal(truoc.Single(x => x.Bang == bang && x.Ngay == chuNhat).SoDong, khac[0].SoDong);
    }

    [Fact]
    public async Task D755_v_hai_tenant_va_tenant_trong_khong_anh_huong_nhau__cong_tac_tat_chi_doc_hai_bang()
    {
        using var co = DatCoMocGiao(true);
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));
        Guid a = await TenantNoKenhAsync(), b = await TenantNoKenhAsync();
        await DonCoOAsync(a, ngay);
        await DonCoOAsync(b, ngay);
        var phamVi = new PhamViDauVan(ngay, ngay, ngay, ngay, CoRep003: true);

        async Task<(HashSet<DauVanO> Host, HashSet<DauVanO> A, HashSet<DauVanO> B)> BaAsync()
            => ((await DocDauVanAsync(null, phamVi)).ToHashSet(), (await DocDauVanAsync(a, phamVi)).ToHashSet(),
                (await DocDauVanAsync(b, phamVi)).ToHashSet());

        var truoc = await BaAsync();
        Assert.All(new[] { truoc.Host, truoc.A, truoc.B }, x => Assert.Contains(x, o => o.Bang == BangDauVan.OGop));

        await SuaAsync("""update "RptAggDailySales" set "Revenue" = "Revenue" + 1 where "TenantId" = $1""", b);
        var sauB = await BaAsync();
        Assert.Equal((true, true, false), (sauB.Host.SetEquals(truoc.Host), sauB.A.SetEquals(truoc.A), sauB.B.SetEquals(truoc.B)));

        await SuaAsync(
            """update "RptAggDailySales" set "Revenue" = "Revenue" + 1 where "TenantId" is null and "BusinessDate" = $1""", ngay);
        var sauHost = await BaAsync();
        Assert.Equal(
            (false, true, true), (sauHost.Host.SetEquals(sauB.Host), sauHost.A.SetEquals(sauB.A), sauHost.B.SetEquals(sauB.B)));

        var tat = await DocDauVanAsync(a, phamVi with { CoRep003 = false });
        Assert.Equal([BangDauVan.FactBan, BangDauVan.OGop], tat.Select(x => x.Bang).Distinct().Order());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => RiengAsync(sp => sp.GetRequiredService<ICongDauVan>().DocAsync(phamVi)));
    }

    // ═════════════════════════ D-755 ⑥ (iv) — ảnh tồn tháng trước cùng quý ═════════════════════════

    [Fact]
    public async Task D755_iv_anh_ton_thang_truoc_cung_quy_doi__409_khong_lot()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, new DateOnly(2022, 9, 20));
        await GieoGiaTonAsync(tenant, "A", 100m);
        await DungXongAsync(tenant, Q4Tu.AddDays(-1), Q4Den, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, T12Tu, Q4Den, RepProjection.VongQuay);
        await GhiTuLauAsync(tenant);

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), tenant);
        var chot = ChotThatAsync(tenant, T12Tu, Q4Den);
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ khoá 3201.");

        await SuaAsync(
            """
            update "RptInventoryDailySnapshots" set "ClosingOnHand" = "ClosingOnHand" + 1
            where "TenantId" = $1 and "BusinessDate" = $2
            """, tenant, new DateOnly(2022, 10, 15));
        await ghi.CommitAsync();

        var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Contains("vừa đổi sau khi đối chiếu", LyDoBamLai(doi));
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
    }

    // ═════════════════════════ D-755 ⑥ (vi) — dòng lệch mở sau vòng so ═════════════════════════

    [Fact]
    public async Task D755_vi_doi_chieu_tay_mo_dong_lech_sau_khi_ngay_da_so__dong_van_mo__0014()
    {
        var ngay = NgayMoi();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChotCoRaoAsync(null, ngay, ngay, async () =>
        {
            await GieoHoaDonAsync(ngay);               // nguồn đổi sau khi chốt kỳ đã so ngày này
            var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay));
            Assert.Equal(3, kq.SoDongLechMoi);
        }));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal(0, await DemKyAsync(ngay));
        await KiemMoCaAsync(ngay, 3);
    }

    // ═════════════════════════ D-755 ⑥ (viii), D-769 ⑥ (i)(iii) — danh sách kỳ đã chốt ═════════════════════════

    /// <summary>
    /// Đơn có vận đơn giao trong kỳ đang chốt nhưng fact ở kỳ khác đã chốt. Kỳ kia đổi ngay ở DB (lượt chốt đang giữ khoá
    /// Redis), chưa tính lại nên dấu vân trong khoảng không đổi: chỉ danh sách kỳ thấy.
    /// </summary>
    [Theory]
    [InlineData(true)]      // mở lại ⇒ bấm lại `0014`: đơn nay thuộc kỳ đang chốt
    [InlineData(false)]     // mở rồi chốt lại, cùng `Id` ⇒ bấm lại chốt được
    public async Task D769_i_iii_ky_khac_doi_trong_luc_so__409_khong_chot(bool moLai)
    {
        using var co = DatCoMocGiao(true);
        var (tenant, homNay) = (await TenantNoKenhAsync(), await HomNayAsync());
        var (d1, d2) = (homNay.AddDays(-5), homNay.AddDays(-3));
        var don = await DonCoOAsync(tenant, d1);
        var kyKia = await ChotThatAsync(tenant, d1, d1);
        Assert.Equal(RepPeriodStatus.DaChot, kyKia.Status);
        await SuaAsync("""update "ShpShipments" set "ConfirmedAtUtc" = $2 where "OrderId" = $1""", don, Luc10h(d2));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ChotCoRaoAsync(tenant, d2, d2, () => moLai
            ? SuaAsync("""update "RepPeriodCloses" set "Status" = $2 where "Id" = $1""", kyKia.Id, (short)RepPeriodStatus.Mo)
            : SuaAsync(
                """update "RepPeriodCloses" set "ClosedAtUtc" = "ClosedAtUtc" + interval '1 minute' where "Id" = $1""",
                kyKia.Id)));

        Assert.Contains("Danh sách kỳ đã chốt vừa đổi", LyDoBamLai(loi));
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.FromDate == d2 && x.Status == RepPeriodStatus.DaChot);

        if (moLai)
        {
            await ChotBiChanAsync(tenant, d2, d2);
        }
        else
        {
            Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, d2, d2)).Status);
        }
    }

    /// <summary>`D-769` ⑥ (ii): fact của một ngày mở NGOÀI khoảng đổi trong lúc so ⇒ vẫn chốt, một vòng.</summary>
    [Fact]
    public async Task D769_ii_fact_ngay_mo_ngoai_khoang_doi_trong_luc_so__van_DaChot_mot_vong()
    {
        using var co = DatCoMocGiao(true);
        var tenant = await TenantNoKenhAsync();
        var (ngoai, ngay) = (new DateOnly(2022, 9, 1), new DateOnly(2022, 9, 7));    // thứ Năm, rồi thứ Tư tuần sau
        await DonCoOAsync(tenant, ngoai);
        await DonCoOAsync(tenant, ngay);

        var (ky, soLanDoc) = await ChotCoRaoAsync(tenant, ngay, ngay, () => SuaAsync(
            """update "RptFactSalesLines" set "Quantity" = "Quantity" + 1 where "TenantId" = $1 and "BusinessDate" = $2""",
            tenant, ngoai));

        Assert.Equal((RepPeriodStatus.DaChot, 3), (ky.Status, soLanDoc));
    }

    // ═════════════════════════ §5.7.4 ca (D) ═════════════════════════

    /// <summary>
    /// Đối chiếu tay so khớp, đóng ba dòng nhưng chưa commit; hoá đơn mới làm lệch đúng ba khoá đó. Chốt kỳ thấy lệch, dòng còn
    /// mở lúc so nên không chèn mới, rồi chờ khoá 3203; lúc đếm thì hết dòng mở ⇒ vẫn `0014`.
    /// </summary>
    [Fact]
    public async Task D755_D_luot_nay_con_thay_lech_ma_doi_chieu_vua_dong_het_dong__van_0014()
    {
        var ngay = await NgayDaLechAsync();
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        await using var doiChieu = await MoAsync(sp => DoiChieuAsync(sp, ngay));
        Assert.Equal(3, (await doiChieu.DaLam).SoDongDaDong);
        await GieoHoaDonAsync(ngay);

        var chot = RiengAsync(sp => ChotAsync(sp, ngay));
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianDoiChieu, chot), "Chốt kỳ không chờ lượt đối chiếu còn mở.");
        await doiChieu.CommitAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal(0, await DemKyAsync(ngay));
        await KiemDongTuDongCaAsync(ngay, 3);
    }
}

using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `10`, TC-36 (`D-184`, `D-575`, `BR-REP-003-001`) trên PostgreSQL + Redis thật. Quyền qua HTTP:
/// `ReportingCongKyChotHttpTests.Drift.cs`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private async Task<Guid> TenantDriftAsync(bool capDrift = true)
    {
        var tenant = await TenantTonMoiAsync();

        foreach (var quyen in capDrift
                     ? new[] { "eCommerce.Reports.DriftInspect" }
                     : new[] { "eCommerce.Reports.Reconcile" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }

        return tenant;
    }

    private Task<DriftReportDto> DriftAsync(Guid tenant, DateOnly tu, DateOnly den, RepProjection? phepChieu = null)
        => DriftTheoAsync(tenant, new GetDriftInput { TuNgay = tu, DenNgay = den, Projection = phepChieu });

    private Task<DriftReportDto> DriftTheoAsync(Guid tenant, GetDriftInput input)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            return await sp.GetRequiredService<IReportAdminAppService>().GetDriftAsync(input);
        });

    /// <summary>Số dòng và dấu vân nội dung của MỌI bảng `Rep*`, `Rpt*` (mọi tenant): thêm, xoá, sửa đều đổi.</summary>
    private async Task<SortedDictionary<string, (long SoDong, string DauVan)>> AnhBangBaoCaoAsync()
    {
        var bang = new List<string>();

        await using (var cmd = ha.Nguon.CreateCommand(
            """select tablename::text from pg_tables where schemaname = 'public' and (tablename like 'Rep%' or tablename like 'Rpt%')"""))
        await using (var doc = await cmd.ExecuteReaderAsync())
        {
            while (await doc.ReadAsync())
            {
                bang.Add(doc.GetString(0));
            }
        }

        var ket = new SortedDictionary<string, (long, string)>(StringComparer.Ordinal);

        foreach (var ten in bang)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                $"""select count(*), md5(coalesce(string_agg(t::text, '|' order by t::text), '')) from "{ten}" t""");
            await using var doc = await cmd.ExecuteReaderAsync();
            Assert.True(await doc.ReadAsync());
            ket.Add(ten, (doc.GetInt64(0), doc.GetString(1)));
        }

        return ket;
    }

    [Fact]
    public async Task TC36_D184_nguon_lech_1_dong__drift_thay_lech_1__khong_ghi_bang_Rep_Rpt_nao()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        var don = await DonAsync(tenant, d);
        await TongHopTayAsync(tenant, d, d);

        var truocKhiLech = await DriftAsync(tenant, d, d, RepProjection.BanHang);
        await SuaAsync("""update "OrdOrderLines" set "UnitPrice" = "UnitPrice" + 1 where "OrderId" = $1""", don);
        var truoc = await AnhBangBaoCaoAsync();

        var banHang = await DriftAsync(tenant, d, d, RepProjection.BanHang);
        var moiPhepChieu = await DriftAsync(tenant, d.AddDays(-1), d);

        Assert.Equal((1, 0, 0), (truocKhiLech.SoNgayDaSo, truocKhiLech.SoDongLech, truocKhiLech.Items.Count));
        Assert.Equal(1, banHang.SoNgayDaSo);
        Assert.NotEmpty(banHang.Items);
        Assert.Equal(banHang.Items.Count, banHang.SoDongLech);
        Assert.All(banHang.Items, x => Assert.Equal((d, RepProjection.BanHang, 1m), (x.FactDate, x.Projection, Math.Abs(x.Delta!.Value))));
        Assert.True(moiPhepChieu.SoDongLech >= banHang.SoDongLech);

        var sau = await AnhBangBaoCaoAsync();
        Assert.Superset(
            new HashSet<string> { "RepRunLogs", "RepConsistencyChecks", "RptWatermarks", "RptAggDailySales" }, sau.Keys.ToHashSet());
        Assert.Equal(truoc, sau);
    }

    [Fact]
    public async Task TC36_lan_cung_phep_chieu_dang_giu_khoa__Lock_0001__phep_chieu_khac_van_so_duoc()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        var khoa = ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Aggregate, tenant, RepProjection.BanHang);

        await using (var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(khoa, TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftAsync(tenant, d, d, RepProjection.BanHang));
            Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
            var ton = await DriftAsync(tenant, d, d, RepProjection.TonKhoNgay);
            Assert.Equal(1, ton.SoNgayDaSo + ton.NgayKhongSoDuoc.Count);
        }

        Assert.Equal(1, (await DriftAsync(tenant, d, d, RepProjection.BanHang)).SoNgayDaSo);
    }

    [Fact]
    public async Task TC36_khoang_31_ngay_so_du__32_ngay_0003__thieu_DriftInspect_bi_chan_o_app_service()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);

        Assert.Equal(31, (await DriftAsync(tenant, d.AddDays(-30), d, RepProjection.BanHang)).SoNgayDaSo);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftAsync(tenant, d.AddDays(-31), d, RepProjection.BanHang));
        Assert.Equal(ReportingErrorCodes.KhoangQuaDai, loi.Code);

        var chiDoiChieu = await TenantDriftAsync(capDrift: false);
        await Assert.ThrowsAsync<AbpAuthorizationException>(() => DriftAsync(chiDoiChieu, d, d, RepProjection.BanHang));
    }

    // Các ca dưới lấy ngày theo hôm nay trên tenant mới, không gọi `NgayMoi()`: bộ đếm đó dùng chung cả lớp.

    /// <summary>Trần 200 dòng tính riêng từng (phép chiếu, ngày, loại); tổng là số thật (§6.1 "API drift").</summary>
    [Fact]
    public async Task TC36_tran_200_dong_moi_ngay_moi_loai__201_thi_biCatTran__soDongLech_la_tong_that__200_thi_khong_cat()
    {
        const RepProjection ton = RepProjection.TonKhoNgay;
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        var kho = await KhoTonAsync(tenant);
        await NhapNhieuAsync(tenant, kho, d, Enumerable.Range(0, 201).Select(i => $"T{i:0000}"));
        await RebuildTonNgayAsync(tenant, d, d.AddDays(1));
        await SuaAsync(
            """update "RptInventoryDailySnapshots" set "ClosingOnHand" = "ClosingOnHand" + 1 where "TenantId" = $1""", tenant);
        // Giá duyệt sau khi dựng ảnh ⇒ thêm một dòng loại khác mỗi ngày.
        await GieoGiaTonAsync(tenant, "T0000", 100m);

        var vuot = await DriftAsync(tenant, d, d.AddDays(1), ton);

        Assert.Equal((2, 404, 402, true), (vuot.SoNgayDaSo, vuot.SoDongLech, vuot.Items.Count, vuot.BiCatTran));
        Assert.Equal(
            [
                (d, RepMismatchKind.SoLuong, 200), (d, RepMismatchKind.GiaTri, 1),
                (d.AddDays(1), RepMismatchKind.SoLuong, 200), (d.AddDays(1), RepMismatchKind.GiaTri, 1)
            ],
            vuot.Items.GroupBy(x => (x.FactDate, x.MismatchKind))
                .Select(g => (g.Key.FactDate, g.Key.MismatchKind, g.Count()))
                .OrderBy(x => x.FactDate).ThenBy(x => x.MismatchKind));

        await SuaAsync(
            """
            update "RptInventoryDailySnapshots" set "ClosingOnHand" = "ClosingOnHand" - 1
            where "TenantId" = $1 and "Sku" = 'T0200'
            """, tenant);

        var dung = await DriftAsync(tenant, d, d.AddDays(1), ton);

        Assert.Equal((402, 402, false), (dung.SoDongLech, dung.Items.Count, dung.BiCatTran));
    }

    /// <summary>
    /// Hôm nay: ba phép chiếu `REP-003` "không so được", `BanHang` vẫn so (đơn chưa tổng hợp phải hiện lệch), `TonKho` chỉ
    /// so được hôm nay.
    /// </summary>
    [Fact]
    public async Task TC36_hom_nay__ba_phep_chieu_REP003_khong_so_duoc__BanHang_van_so()
    {
        using var co = DatCoMocGiao(false);
        var tenant = await TenantDriftAsync();
        var homNay = await HomNayAsync();
        var homQua = homNay.AddDays(-1);
        await DonAsync(tenant, homNay);

        var kq = await DriftAsync(tenant, homQua, homNay);

        Assert.Equal(
            [
                (homQua, RepProjection.TonKho),
                (homNay, RepProjection.TonKhoNgay), (homNay, RepProjection.VongQuay), (homNay, RepProjection.HieuSuatKenh)
            ],
            kq.NgayKhongSoDuoc.Select(x => (x.FactDate, x.Projection)).OrderBy(x => x.FactDate).ThenBy(x => x.Projection));
        Assert.Equal(6, kq.SoNgayDaSo);
        Assert.All(kq.Items, x => Assert.Equal((homNay, RepProjection.BanHang), (x.FactDate, x.Projection)));
        var doanhThu = Assert.Single(kq.Items, x => x.MismatchKind == RepMismatchKind.DoanhThu);
        Assert.Equal(((decimal?)100_000m, (decimal?)0m, (decimal?)-100_000m),
            (doanhThu.ExpectedValue, doanhThu.ActualValue, doanhThu.Delta));
        Assert.Equal(kq.Items.Count, kq.SoDongLech);
    }

    [Fact]
    public async Task TC36_0002__thieu_ngay__khoang_nguoc__ngay_tuong_lai__hom_nay_van_nhan()
    {
        var tenant = await TenantDriftAsync();
        var homNay = await HomNayAsync();
        var d = homNay.AddDays(-9);

        (DateOnly? Tu, DateOnly? Den)[] sai =
        [
            (null, d), (d, null), (null, null),
            (d, d.AddDays(-1)),
            (homNay, homNay.AddDays(1)), (homNay.AddDays(1), homNay.AddDays(1))
        ];

        foreach (var (tu, den) in sai)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftTheoAsync(
                tenant, new GetDriftInput { TuNgay = tu, DenNgay = den, Projection = RepProjection.BanHang }));
            Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        }

        Assert.Equal(1, (await DriftAsync(tenant, homNay, homNay, RepProjection.BanHang)).SoNgayDaSo);
    }

    /// <summary>`D-741`: công tắc tắt ⇒ chỉ định phép chiếu `REP-003` nhận `0013`, để trống chỉ còn `BanHang`, `TonKho`.</summary>
    [Fact]
    public async Task TC36_cong_tac_tat__chi_dinh_REP003_0013__de_trong_chi_BanHang_TonKho()
    {
        RepProjection[] rep003 = [RepProjection.TonKhoNgay, RepProjection.VongQuay, RepProjection.HieuSuatKenh];
        using var co = DatCoMocGiao(false);
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        await DonAsync(tenant, d);

        var bat = await DriftAsync(tenant, d, d);
        Assert.Equal((4, 1), (bat.SoNgayDaSo, bat.NgayKhongSoDuoc.Count));

        var tuyChon = TuyChonBaoCao;
        var cu = tuyChon.BaoCaoTonKhoKenh;
        tuyChon.BaoCaoTonKhoKenh = false;
        using var traLai = new HoanTac(() => tuyChon.BaoCaoTonKhoKenh = cu);

        foreach (var phepChieu in rep003)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftAsync(tenant, d, d, phepChieu));
            Assert.Equal((ReportingErrorCodes.KhongHoTroRebuild, phepChieu.ToString()),
                (loi.Code, (string?)loi.Data["projection"]));
        }

        var tat = await DriftAsync(tenant, d, d);

        Assert.Equal(1, tat.SoNgayDaSo);
        var khongSo = Assert.Single(tat.NgayKhongSoDuoc);
        Assert.Equal((d, RepProjection.TonKho), (khongSo.FactDate, khongSo.Projection));
        Assert.NotEmpty(tat.Items);
        Assert.All(tat.Items, x => Assert.Equal(RepProjection.BanHang, x.Projection));
    }
}

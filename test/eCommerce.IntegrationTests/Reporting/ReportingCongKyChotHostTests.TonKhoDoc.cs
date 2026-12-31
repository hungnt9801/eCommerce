using eCommerce.Reporting;
using eCommerce.Reporting.Inventory;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `9a` — đường đọc tồn kho luân chuyển trên PostgreSQL thật (`D-757`, `D-758`, `D-759`, TC-12, TC-19, TC-40,
/// `D-724` (3)). Dòng read-model gieo thẳng; mỗi ca một tenant mới. Quyền và JSON qua HTTP: `…HttpTests.TonKho`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static readonly KyVongQuay ThangBa = new(LoaiKyVongQuay.Thang, new(2025, 3, 1), new(2025, 3, 31));
    private static readonly Guid KhoMot = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid KhoHai = Guid.Parse("22222222-0000-0000-0000-000000000002");

    private async Task<Guid> TenantDocTonAsync()
    {
        var tenant = await TenantTonMoiAsync();

        foreach (var quyen in new[] { "eCommerce.Reports.InventoryTurnover", "eCommerce.Reports.GrossMargin" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }

        return tenant;
    }

    private Task<T> DocTonAsync<T>(Guid tenant, Func<IInventoryTurnoverReportAppService, Task<T>> viec)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            return await viec(sp.GetRequiredService<IInventoryTurnoverReportAppService>());
        });

    private static GetInventoryTurnoverInput VongThangBa() => new() { Ngay = ThangBa.Tu.AddDays(9) };

    private static GetSlowMovingInput ChamThangBa() => new() { Ngay = ThangBa.Tu.AddDays(9) };

    /// <summary>Dòng vòng quay; `giaTri` trống ⇔ `CostMissing` (ba số tiền và hai số chia cùng trống).</summary>
    private static RptInventoryTurnover Dong(
        Guid tenant, string sku, MovementClass lop, int? ngayTon = null, decimal tonCuoi = 5m, decimal? giaTri = 10m,
        Guid? kho = null, KyVongQuay? ky = null)
        => new(
            Guid.NewGuid(), tenant, ky ?? ThangBa,
            new DongVongQuay(
                kho ?? KhoMot, sku, tonCuoi + 2m, tonCuoi, tonCuoi + 1m,
                giaTri is null ? null : 7m, giaTri is null ? null : giaTri + 3m, giaTri,
                giaTri is null || ngayTon is null ? null : 0.428155m, giaTri is null ? null : ngayTon, lop, 31),
            Guid.NewGuid());

    private Task<bool> GieoVongAsync(Guid tenant, params RptInventoryTurnover[] dong) => ChenVongAsync(tenant, dong);

    private Task<bool> GieoLechAsync(Guid tenant, RepProjection phepChieu, DateOnly ngay)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RepConsistencyCheck, Guid>>().InsertAsync(RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), ngay, phepChieu, RepMismatchKind.SoDong, "QA-" + Guid.NewGuid().ToString("N"), 1m, 0m,
                DateTime.UtcNow));
            return true;
        }, tenant);

    private Task<bool> GieoAnhAsync(Guid tenant, DateOnly ngay, string sku, Guid kho, decimal dau = 4m)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().InsertAsync(new RptInventoryDailySnapshot(
                Guid.NewGuid(), tenant, ngay, new TonNgay(dau, 20m, 6m, 1m, -2m, 3m, 5m, new SoDuKho(kho, sku, 15m, 2m, 1m, 1m)),
                null, DateTime.UtcNow, Guid.NewGuid()));
            return true;
        }, tenant);

    private static IEnumerable<(string, Guid)> Khoa(IEnumerable<InventoryTurnoverDto> dong) => dong.Select(x => (x.Sku, x.WarehouseId));

    // ═════════════════════════ D-757 ═════════════════════════

    [Fact]
    public async Task D757_i_iii_hang_cham__khong_ban_xep_dau__roi_ngay_ton_giam__hai_route_cung_tap_va_so_Unclassified()
    {
        var tenant = await TenantDocTonAsync();
        await GieoVongAsync(tenant,
            Dong(tenant, "A-120", MovementClass.Slow, ngayTon: 120),
            Dong(tenant, "M-200", MovementClass.Slow, ngayTon: 200),
            Dong(tenant, "Y-KHONGBAN", MovementClass.Dead, tonCuoi: 9m),
            Dong(tenant, "Z-KHONGBAN", MovementClass.Dead, tonCuoi: 5m),
            Dong(tenant, "B-NHANH", MovementClass.Fast, ngayTon: 5),
            Dong(tenant, "C-THUONG", MovementClass.Moving, ngayTon: 40),
            Dong(tenant, "U1", MovementClass.Unclassified, giaTri: null),
            Dong(tenant, "U1", MovementClass.Unclassified, giaTri: null, kho: KhoHai),
            Dong(tenant, "U2", MovementClass.Unclassified, giaTri: null),
            Dong(tenant, "U-HET", MovementClass.Unclassified, tonCuoi: 0m, giaTri: null));
        string[] thuTu = ["Y-KHONGBAN", "Z-KHONGBAN", "M-200", "A-120"];

        // Người gọi có `GrossMargin`: thứ tự của route không tiền không đổi theo quyền.
        var soLuong = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(ChamThangBa()));
        var tien = await DocTonAsync(tenant, x => x.GetSlowMovingCostAsync(ChamThangBa()));

        Assert.Equal(thuTu, soLuong.Items.Select(x => x.Sku));
        Assert.Equal((4L, 2), (soLuong.TotalCount, soLuong.UnclassifiedSkuCount));
        Assert.Equal((4L, 2), (tien.TotalCount, tien.UnclassifiedSkuCount));
        Assert.Equal(thuTu.Order(), tien.Items.Select(x => x.Sku).Order());

        var trangHai = ChamThangBa();
        (trangHai.SkipCount, trangHai.MaxResultCount) = (2, 1);
        var trang = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(trangHai));
        Assert.Equal(("M-200", 4L, 2), (Assert.Single(trang.Items).Sku, trang.TotalCount, trang.UnclassifiedSkuCount));

        var khoHai = ChamThangBa();
        khoHai.WarehouseId = KhoHai;
        var theoKho = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(khoHai));
        Assert.Equal((0L, 1), (theoKho.TotalCount, theoKho.UnclassifiedSkuCount));
    }

    [Fact]
    public async Task D757_ii_hang_cham_co_gia_von__gia_tri_giam__dong_trong_xuong_cuoi__cung_trong_thi_nhu_ban_so_luong()
    {
        var tenant = await TenantDocTonAsync();
        await GieoVongAsync(tenant,
            Dong(tenant, "A-TRONG", MovementClass.Dead, tonCuoi: 2m, giaTri: null),
            Dong(tenant, "B-100", MovementClass.Slow, ngayTon: 200, giaTri: 100m),
            Dong(tenant, "C-900", MovementClass.Slow, ngayTon: 120, giaTri: 900m),
            Dong(tenant, "D-TRONG", MovementClass.Dead, tonCuoi: 8m, giaTri: null));

        var kq = await DocTonAsync(tenant, x => x.GetSlowMovingCostAsync(ChamThangBa()));

        Assert.Equal(["C-900", "B-100", "D-TRONG", "A-TRONG"], kq.Items.Select(x => x.Sku));
        Assert.Equal([900m, 100m, null, null], kq.Items.Select(x => x.ClosingValueAmount));
        Assert.Equal([900m, 100m, null, null], kq.Items.Select(x => x.InventoryValueAmount));
    }

    // ═════════════════════════ D-758 ═════════════════════════

    [Theory]
    [InlineData(RepProjection.TonKhoNgay, "2025-02-28", false, true, false)]   // (i) ngày PeriodStart − 1
    [InlineData(RepProjection.TonKhoNgay, "2025-02-27", false, false, false)]  // (ii)
    [InlineData(RepProjection.VongQuay, "2025-02-28", false, false, false)]    // (iii) ô của kỳ trước
    [InlineData(RepProjection.VongQuay, "2025-03-31", false, true, false)]     // (iv)
    [InlineData(RepProjection.HieuSuatKenh, "2025-03-15", false, false, false)] // (v)
    [InlineData(RepProjection.TonKhoNgay, "2025-02-28", true, false, false)]   // (vi) dòng đã đóng
    [InlineData(RepProjection.TonKhoNgay, "2025-03-31", false, true, true)]
    [InlineData(RepProjection.TonKhoNgay, "2025-04-01", false, false, false)]
    [InlineData(RepProjection.BanHang, "2025-03-15", false, false, false)]
    public async Task D758_HasOpenMismatch__chi_phep_chieu_cua_man__khong_theo_bo_loc(
        RepProjection phepChieu, string ngay, bool daDong, bool coVongQuay, bool coTonNgay)
    {
        var tenant = await TenantDocTonAsync();
        await GieoLechAsync(tenant, phepChieu, DateOnly.ParseExact(ngay, "yyyy-MM-dd"));

        if (daDong)
        {
            await SuaAsync("""update "RepConsistencyChecks" set "ResolvedAtUtc" = now() where "TenantId" = $1""", tenant);
        }

        var vong = VongThangBa();
        (vong.Sku, vong.WarehouseId) = ("KHONG-CO", KhoHai);
        var cham = ChamThangBa();
        cham.WarehouseId = KhoHai;

        bool[] coKy =
        [
            (await DocTonAsync(tenant, x => x.GetTurnoverAsync(vong))).HasOpenMismatch,
            (await DocTonAsync(tenant, x => x.GetTurnoverCostAsync(vong))).HasOpenMismatch,
            (await DocTonAsync(tenant, x => x.GetSlowMovingAsync(cham))).HasOpenMismatch,
            (await DocTonAsync(tenant, x => x.GetSlowMovingCostAsync(cham))).HasOpenMismatch
        ];
        var ngayTon = await DocTonAsync(tenant, x => x.GetDailySnapshotsAsync(
            new GetInventoryDailyInput { TuNgay = ThangBa.Tu, DenNgay = ThangBa.Den, Sku = "KHONG-CO" }));

        Assert.Equal([coVongQuay, coVongQuay, coVongQuay, coVongQuay], coKy);
        Assert.Equal(coTonNgay, ngayTon.HasOpenMismatch);
    }

    // ═════════════════════════ D-759 ⑥ (2) / TC-14 ═════════════════════════

    [Fact]
    public async Task D759_TC14_BatBuocCoGiaVon__xet_ca_ky_khong_theo_bo_loc__ca_hai_route__0018()
    {
        var tenant = await TenantDocTonAsync();
        await GieoVongAsync(tenant,
            Dong(tenant, "A", MovementClass.Moving, ngayTon: 40, giaTri: 500m),
            Dong(tenant, "B", MovementClass.Unclassified, giaTri: null, kho: KhoHai));
        var batBuoc = VongThangBa();
        (batBuoc.Sku, batBuoc.WarehouseId, batBuoc.BatBuocCoGiaVon) = ("A", KhoMot, true);

        var soLuong = await Assert.ThrowsAsync<BusinessException>(() => DocTonAsync(tenant, x => x.GetTurnoverAsync(batBuoc)));
        var tien = await Assert.ThrowsAsync<BusinessException>(() => DocTonAsync(tenant, x => x.GetTurnoverCostAsync(batBuoc)));

        Assert.All(new[] { soLuong, tien }, loi =>
        {
            Assert.Equal(ReportingErrorCodes.ThieuGiaVon, loi.Code);
            var lyDo = (string)loi.Data["lyDo"]!;
            Assert.Contains("giá vốn", lyDo, StringComparison.Ordinal);
            Assert.Contains("kho xuất", lyDo, StringComparison.Ordinal);
            Assert.Contains("ảnh tồn", lyDo, StringComparison.Ordinal);
        });

        var khongBatBuoc = VongThangBa();
        khongBatBuoc.Sku = "A";
        var kq = await DocTonAsync(tenant, x => x.GetTurnoverCostAsync(khongBatBuoc));
        Assert.Equal((decimal?)500m, Assert.Single(kq.Items).ClosingValueAmount);

        // Kỳ chưa có dòng nào ⇒ rỗng, không `0018`.
        var kyKhac = new GetInventoryTurnoverInput { Ngay = new DateOnly(2025, 1, 15), BatBuocCoGiaVon = true };
        Assert.Empty((await DocTonAsync(tenant, x => x.GetTurnoverAsync(kyKhac))).Items);
    }

    // ═════════════════════════ Kỳ đang chạy, kỳ rỗng (TC-19, D-723 (4)) ═════════════════════════

    [Fact]
    public async Task D723_4_ky_dang_chay__rong_du_bang_co_dong__khong_0018__khong_chon_ngay_thi_lay_ky_da_ket_thuc()
    {
        var tenant = await TenantDocTonAsync();
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var dangChay = KyVongQuay.ChuaNgay(LoaiKyVongQuay.Thang, homNay);
        await GieoVongAsync(tenant, Dong(tenant, "DANG", MovementClass.Dead, giaTri: null, ky: dangChay));

        var vong = new GetInventoryTurnoverInput { Ngay = homNay, BatBuocCoGiaVon = true };
        var cham = new GetSlowMovingInput { Ngay = homNay };
        var soLuong = await DocTonAsync(tenant, x => x.GetTurnoverAsync(vong));
        var tien = await DocTonAsync(tenant, x => x.GetTurnoverCostAsync(vong));
        var hangCham = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(cham));
        var hangChamTien = await DocTonAsync(tenant, x => x.GetSlowMovingCostAsync(cham));

        Assert.Equal((true, 0L, 0, dangChay.Tu, dangChay.Den), (soLuong.PeriodNotEnded, soLuong.TotalCount, soLuong.Items.Count, soLuong.TuNgay, soLuong.DenNgay));
        Assert.Equal((true, 0), (tien.PeriodNotEnded, tien.Items.Count));
        Assert.Equal((true, 0, 0), (hangCham.PeriodNotEnded, hangCham.Items.Count, hangCham.UnclassifiedSkuCount));
        Assert.Equal((true, 0, 0), (hangChamTien.PeriodNotEnded, hangChamTien.Items.Count, hangChamTien.UnclassifiedSkuCount));

        var macDinh = await DocTonAsync(tenant, x => x.GetTurnoverAsync(new GetInventoryTurnoverInput()));
        Assert.False(macDinh.PeriodNotEnded);
        Assert.True(macDinh.DenNgay < homNay);
        Assert.True(KyVongQuay.ChuaNgay(LoaiKyVongQuay.Thang, macDinh.DenNgay.AddDays(1)).Den >= homNay);
    }

    [Fact]
    public async Task TC19_ky_rong__200_rong__latestRunStatus_theo_phep_chieu_cua_man()
    {
        var tenant = await TenantDocTonAsync();
        var mot = new GetInventoryDailyInput { TuNgay = ThangBa.Den, DenNgay = ThangBa.Den };

        var truoc = await DocTonAsync(tenant, x => x.GetTurnoverAsync(VongThangBa()));
        Assert.Equal((0L, null, false), (truoc.TotalCount, truoc.LatestRunStatus, truoc.PeriodNotEnded));

        await DungXongAsync(tenant, ThangBa.Den, ThangBa.Den, RepProjection.VongQuay);

        var vong = await DocTonAsync(tenant, x => x.GetTurnoverAsync(VongThangBa()));
        var cham = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(ChamThangBa()));
        var ngay = await DocTonAsync(tenant, x => x.GetDailySnapshotsAsync(mot));
        Assert.Equal((0L, (RepRunStatus?)RepRunStatus.Succeeded), (vong.TotalCount, vong.LatestRunStatus));
        Assert.Equal((0L, (RepRunStatus?)RepRunStatus.Succeeded), (cham.TotalCount, cham.LatestRunStatus));
        Assert.Equal((0L, null), (ngay.TotalCount, ngay.LatestRunStatus));
    }

    // ═════════════════════════ Lọc, số tiền, tồn theo ngày ═════════════════════════

    [Fact]
    public async Task Vong_quay__loc_sku_kho_phan_loai_phan_trang__tien_chep_nguyen__thieu_gia_von_la_trong()
    {
        var tenant = await TenantDocTonAsync();
        await GieoVongAsync(tenant,
            Dong(tenant, "B", MovementClass.Moving, ngayTon: 40, giaTri: 500.25m),
            Dong(tenant, "A", MovementClass.Fast, ngayTon: 3, giaTri: 100m, kho: KhoHai),
            Dong(tenant, "A", MovementClass.Dead, giaTri: null),
            Dong(tenant, "A", MovementClass.Fast, ky: new(LoaiKyVongQuay.Tuan, new(2025, 3, 3), new(2025, 3, 9))));

        async Task<InventoryTurnoverCostPageDto> Loc(Action<GetInventoryTurnoverInput> sua)
        {
            var input = VongThangBa();
            sua(input);
            return await DocTonAsync(tenant, x => x.GetTurnoverCostAsync(input));
        }

        var tatCa = await Loc(_ => { });
        Assert.Equal([("A", KhoMot), ("A", KhoHai), ("B", KhoMot)], Khoa(tatCa.Items));
        Assert.Equal((3L, ThangBa.Tu, ThangBa.Den), (tatCa.TotalCount, tatCa.TuNgay, tatCa.DenNgay));

        var trong = tatCa.Items[0];
        Assert.Equal((null, null, null, null, true), (trong.CogsAmount, trong.OpeningValueAmount, trong.ClosingValueAmount, trong.InventoryValueAmount, trong.CostMissing));
        var b = tatCa.Items[2];
        Assert.Equal((7m, 503.25m, 500.25m, 500.25m, "VND"), (b.CogsAmount, b.OpeningValueAmount, b.ClosingValueAmount, b.InventoryValueAmount, b.Currency));
        Assert.Equal((7m, 5m, 6m, 0.428155m, 40, 31), (b.OpeningQty, b.ClosingQty, b.AverageQty, b.TurnoverRatio, b.DaysOfInventory, b.CoveredDays));

        Assert.Equal(2L, (await Loc(x => x.Sku = " A ")).TotalCount);
        Assert.Equal(("A", KhoHai), Assert.Single(Khoa((await Loc(x => x.WarehouseId = KhoHai)).Items)));
        Assert.Equal(("B", KhoMot), Assert.Single(Khoa((await Loc(x => x.MovementClass = MovementClass.Moving)).Items)));

        var trang = await Loc(x => (x.SkipCount, x.MaxResultCount) = (1, 1));
        Assert.Equal((3L, ("A", KhoHai)), (trang.TotalCount, Assert.Single(Khoa(trang.Items))));
    }

    [Fact]
    public async Task Ton_theo_ngay__mot_sku_nhieu_ngay_hoac_moi_sku_mot_ngay__so_chep_nguyen__sap_va_phan_trang()
    {
        var tenant = await TenantDocTonAsync();
        var (n1, n2) = (ThangBa.Tu.AddDays(4), ThangBa.Tu.AddDays(5));
        await GieoAnhAsync(tenant, n2, "A", KhoMot, dau: 11m);
        await GieoAnhAsync(tenant, n1, "A", KhoHai);
        await GieoAnhAsync(tenant, n1, "A", KhoMot);
        await GieoAnhAsync(tenant, n1, "B", KhoMot);

        Task<InventoryDailySnapshotPageDto> Doc(GetInventoryDailyInput input) => DocTonAsync(tenant, x => x.GetDailySnapshotsAsync(input));

        var theoSku = await Doc(new() { TuNgay = ThangBa.Tu, DenNgay = ThangBa.Den, Sku = " A " });
        Assert.Equal([(n1, "A", KhoMot), (n1, "A", KhoHai), (n2, "A", KhoMot)], theoSku.Items.Select(x => (x.BusinessDate, x.Sku, x.WarehouseId)));
        var d = theoSku.Items[2];
        Assert.Equal(
            (11m, 20m, 6m, 1m, -2m, 3m, 5m, 15m, 2m, 11m),
            (d.OpeningQty, d.ReceiptQty, d.SaleQty, d.ReturnQty, d.AdjustmentDelta, d.TransferInQty, d.TransferOutQty, d.ClosingOnHand, d.ClosingReserved, d.ClosingAvailable));

        var motNgay = await Doc(new() { TuNgay = n1, DenNgay = n1 });
        Assert.Equal((3L, false), (motNgay.TotalCount, motNgay.ReadModelBeforeChannelReport));
        Assert.Equal(["A", "A", "B"], motNgay.Items.Select(x => x.Sku));

        var loc = await Doc(new() { TuNgay = n1, DenNgay = n1, WarehouseId = KhoHai });
        Assert.Equal((1L, KhoHai), (loc.TotalCount, Assert.Single(loc.Items).WarehouseId));

        var trang = await Doc(new() { TuNgay = n1, DenNgay = n1, SkipCount = 2, MaxResultCount = 1 });
        Assert.Equal((3L, "B"), (trang.TotalCount, Assert.Single(trang.Items).Sku));
    }

    // ═════════════════════════ D-724 (3) ═════════════════════════

    [Fact]
    public async Task D724_dem_dong_ban_trong_kho_cua_SKU_trong_ky__bon_route()
    {
        var tenant = await TenantDocTonAsync();
        var (n1, n2, ngoaiKy) = (new DateOnly(2025, 3, 5), new DateOnly(2025, 3, 6), new DateOnly(2025, 4, 2));
        await DonKhongKhoAsync(tenant, "S", 2, n1);
        await DonKhongKhoAsync(tenant, "S", 1, n2);
        await DonKhongKhoAsync(tenant, "S", 1, ngoaiKy);
        await HoaDonKhoAsync(tenant, KhoMot, "S", 1, n2);
        await HoaDonKhoAsync(tenant, KhoMot, "T", 1, n2);
        await DungXongAsync(tenant, n1, n2, RepProjection.BanHang);
        await DungXongAsync(tenant, ngoaiKy, ngoaiKy, RepProjection.BanHang);
        await GieoVongAsync(tenant,
            Dong(tenant, "S", MovementClass.Dead, giaTri: null),
            Dong(tenant, "S", MovementClass.Dead, giaTri: null, kho: KhoHai),
            Dong(tenant, "T", MovementClass.Dead));

        IReadOnlyList<InventoryTurnoverDto>[] bon =
        [
            (await DocTonAsync(tenant, x => x.GetTurnoverAsync(VongThangBa()))).Items,
            [.. (await DocTonAsync(tenant, x => x.GetTurnoverCostAsync(VongThangBa()))).Items],
            (await DocTonAsync(tenant, x => x.GetSlowMovingAsync(ChamThangBa()))).Items,
            [.. (await DocTonAsync(tenant, x => x.GetSlowMovingCostAsync(ChamThangBa()))).Items]
        ];

        Assert.All(bon, dong =>
        {
            Assert.Equal(3, dong.Count);
            Assert.All(dong, x => Assert.Equal(x.Sku == "S" ? 2 : 0, x.FactLinesWithoutWarehouse));
        });
    }

    // ═════════════════════════ TC-40, cờ kỳ chốt ═════════════════════════

    [Fact]
    public async Task TC40_ky_da_chot_o_thieu_cot_phi__ReadModelBeforeGrossMargin__ky_mo__FeesNotAggregated__chot_truoc_bao_cao()
    {
        var tenant = await TenantDocTonAsync();
        var (d, e) = (new DateOnly(2025, 3, 10), new DateOnly(2025, 4, 10));

        foreach (var ngay in new[] { d, e })
        {
            await HoaDonKhoAsync(tenant, KhoMot, "P", 1, ngay);
            await DungXongAsync(tenant, ngay, ngay, RepProjection.BanHang);
        }

        await ChotThatAsync(tenant, d, d);
        await ChotThatAsync(tenant, ThangBa.Den, ThangBa.Den);
        await SuaAsync(
            """
            update "RptAggDailySales" set "ChannelFeeAmount" = null, "ShippingFeeActualAmount" = null,
                "SettlementPendingCount" = null, "ShippingFeeMissingCount" = null, "ChannelFeeMissingCount" = null
            where "TenantId" = $1
            """, tenant);

        var thangBa = await DocTonAsync(tenant, x => x.GetTurnoverAsync(VongThangBa()));
        var thangTu = await DocTonAsync(tenant, x => x.GetSlowMovingAsync(new GetSlowMovingInput { Ngay = e }));

        Assert.Equal((true, false, true), (thangBa.ReadModelBeforeGrossMargin, thangBa.FeesNotAggregated, thangBa.ReadModelBeforeChannelReport));
        Assert.Equal((false, true, false), (thangTu.ReadModelBeforeGrossMargin, thangTu.FeesNotAggregated, thangTu.ReadModelBeforeChannelReport));

        // Ngày đã chốt: cả tenant không có ảnh ⇒ cờ; có ảnh của SKU khác thì bộ lọc không bật cờ.
        var loc = new GetInventoryDailyInput { TuNgay = d, DenNgay = d, Sku = "KHONG-CO" };
        var chuaCoAnh = await DocTonAsync(tenant, x => x.GetDailySnapshotsAsync(loc));
        await GieoAnhAsync(tenant, d, "P", KhoMot);
        var coAnh = await DocTonAsync(tenant, x => x.GetDailySnapshotsAsync(loc));

        Assert.Equal((true, true), (chuaCoAnh.ReadModelBeforeChannelReport, chuaCoAnh.ReadModelBeforeGrossMargin));
        Assert.Equal((false, 0L), (coAnh.ReadModelBeforeChannelReport, coAnh.TotalCount));
    }

    // ═════════════════════════ TC-12 ═════════════════════════

    [Fact]
    public async Task TC12_hai_tenant__A_khong_thay_dong_co_va_so_dem_cua_B__nam_route()
    {
        var a = await TenantDocTonAsync();
        var b = await TenantDocTonAsync();
        var ngay = new DateOnly(2025, 3, 7);
        await GieoVongAsync(a, Dong(a, "CHUNG", MovementClass.Dead, tonCuoi: 1m, giaTri: 11m));
        await GieoVongAsync(b,
            Dong(b, "CHUNG", MovementClass.Dead, tonCuoi: 99m, giaTri: 999m, kho: KhoHai),
            Dong(b, "RIENG-B", MovementClass.Unclassified, giaTri: null));
        await GieoAnhAsync(a, ngay, "CHUNG", KhoMot);
        await GieoAnhAsync(b, ngay, "CHUNG", KhoHai);
        await GieoLechAsync(b, RepProjection.TonKhoNgay, ngay);
        await DonKhongKhoAsync(b, "CHUNG", 1, ngay);
        await DungXongAsync(b, ngay, ngay, RepProjection.BanHang);

        var vong = VongThangBa();
        vong.BatBuocCoGiaVon = true;   // Dòng thiếu giá vốn của B không chặn A.
        var soLuong = await DocTonAsync(a, x => x.GetTurnoverAsync(vong));
        var tien = await DocTonAsync(a, x => x.GetTurnoverCostAsync(vong));
        var cham = await DocTonAsync(a, x => x.GetSlowMovingAsync(ChamThangBa()));
        var chamTien = await DocTonAsync(a, x => x.GetSlowMovingCostAsync(ChamThangBa()));
        var anh = await DocTonAsync(a, x => x.GetDailySnapshotsAsync(new GetInventoryDailyInput { TuNgay = ngay, DenNgay = ngay }));

        foreach (var (tong, dong) in new[]
        {
            (soLuong.TotalCount, soLuong.Items.Cast<InventoryTurnoverDto>().ToList()), (tien.TotalCount, [.. tien.Items]),
            (cham.TotalCount, [.. cham.Items]), (chamTien.TotalCount, [.. chamTien.Items])
        })
        {
            var x = Assert.Single(dong);
            Assert.Equal((1L, KhoMot, 1m, 0), (tong, x.WarehouseId, x.ClosingQty, x.FactLinesWithoutWarehouse));
        }

        Assert.Equal((0, 0), (cham.UnclassifiedSkuCount, chamTien.UnclassifiedSkuCount));
        Assert.Equal((1L, KhoMot), (anh.TotalCount, Assert.Single(anh.Items).WarehouseId));
        Assert.Equal([false, false, false, false, false],
            new[] { soLuong.HasOpenMismatch, tien.HasOpenMismatch, cham.HasOpenMismatch, chamTien.HasOpenMismatch, anh.HasOpenMismatch });
        Assert.True((await DocTonAsync(b, x => x.GetTurnoverAsync(VongThangBa()))).HasOpenMismatch);
    }
}

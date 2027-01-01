using System.Diagnostics;
using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.SettingManagement;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §9.1 lát 8 trên Host thật + PostgreSQL: rebuild và đối chiếu `VongQuay`, chốt kỳ, cổng ghi
/// <see cref="ICongGhiVongQuay"/> và ca pool đầy (`D-746` ⑥). Mỗi ca một tenant mới nên dùng ngày CỐ ĐỊNH trong quá khứ: mọi ca
/// đều có ngày cuối kỳ cần thiết, không phụ thuộc thứ tự chạy. TC-54, TC-55; `D-723`, `D-724`, `D-752`, `D-753` ⑥.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    // Tuần 05–11/09/2022 và 12–18/09/2022 (thứ Hai tới Chủ nhật), không trùng cuối tháng.
    private static readonly DateOnly Cn04 = new(2022, 9, 4);
    private static readonly DateOnly T2 = new(2022, 9, 5);
    private static readonly DateOnly F8 = new(2022, 9, 8);
    private static readonly DateOnly Cn11 = new(2022, 9, 11);
    private static readonly DateOnly Cn18 = new(2022, 9, 18);

    private static readonly DateOnly Q4Tu = new(2022, 10, 1);
    private static readonly DateOnly T10Den = new(2022, 10, 31);
    private static readonly DateOnly T11Tu = new(2022, 11, 1);
    private static readonly DateOnly T11Den = new(2022, 11, 30);
    private static readonly DateOnly T12Tu = new(2022, 12, 1);
    private static readonly DateOnly Q4Den = new(2022, 12, 31);

    private Task<bool> XuatBanAsync(Guid tenant, Guid kho, string sku, decimal soLuong, DateOnly ngay)
        => TrongUowAsync(async sp =>
        {
            var ct = new StockDocument(
                Guid.NewGuid(), StockDocumentType.GoodsIssue, "VQ-" + Guid.NewGuid().ToString("N")[..16], kho, Gio(ngay), null,
                StockDocumentMode.Retail);
            await sp.GetRequiredService<IRepository<StockDocument, Guid>>().InsertAsync(ct, autoSave: true);
            await sp.GetRequiredService<IRepository<StockDocumentLine, Guid>>()
                .InsertAsync(new StockDocumentLine(Guid.NewGuid(), ct.Id, sku, soLuong), autoSave: true);
            await sp.GetRequiredService<StockPostingService>().GhiSoAsync(ct.Id, Gio(ngay));
            return true;
        }, tenant);

    /// <summary>Hoá đơn quầy ở đúng kho: nguồn của fact giá vốn bán có kho.</summary>
    private async Task HoaDonKhoAsync(Guid tenant, Guid kho, string sku, decimal soLuong, DateOnly ngay)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var hoaDon = new RetailBill(id, "VQ-" + id.ToString("N")[..16], Guid.NewGuid(), kho, Guid.NewGuid());
            hoaDon.HoanTat(
                [new RetailBillLine(Guid.NewGuid(), id, sku, soLuong, 1_000m)],
                [new RetailBillPayment(Guid.NewGuid(), id, RetailPaymentMethod.Cash, soLuong * 1_000m)]);

            await sp.GetRequiredService<IRepository<RetailBill, Guid>>().InsertAsync(hoaDon);
            await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().InsertManyAsync(hoaDon.Lines);
            return true;
        }, tenant);

        await SuaAsync("""update "PosRetailBills" set "CreationTime" = $2 where "Id" = $1""", id, Gio(ngay));
    }

    /// <summary>Đơn online chưa có kho (`Order.WarehouseId` trống).</summary>
    private async Task<Guid> DonKhongKhoAsync(Guid tenant, string sku, int soLuong, DateOnly ngay)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var don = new Order(id, "VQ-" + id.ToString("N")[..16], "web");
            don.AddLine(Guid.NewGuid(), sku, soLuong, 1_000m);
            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don);
            return true;
        }, tenant);

        await SuaAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""", id, Gio(ngay));
        await GiaoNeuCoBatAsync(tenant, id, ngay);
        return id;
    }

    private async Task DungXongAsync(Guid tenant, DateOnly tu, DateOnly den, RepProjection phepChieu)
        => Assert.Equal(RepRunStatus.Succeeded, (await RebuildAsync(tenant, tu, den, phepChieu)).Status);

    private Task<List<RptInventoryTurnover>> VongAsync(Guid tenant)
        => TrongUowAsync(
            async sp => (await sp.GetRequiredService<IRepository<RptInventoryTurnover, Guid>>().GetListAsync())
                .OrderBy(x => x.PeriodEnd).ThenBy(x => x.PeriodStart).ThenBy(x => x.Sku, StringComparer.Ordinal)
                .ThenBy(x => x.WarehouseId).ToList(),
            tenant);

    private async Task<RptInventoryTurnover> VongAsync(Guid tenant, DateOnly tu, DateOnly den, string sku)
        => Assert.Single(await VongAsync(tenant), x => x.PeriodStart == tu && x.PeriodEnd == den && x.Sku == sku);

    private async Task<(int Lech, int Moi)> DoiChieuVongAsync(Guid tenant, DateOnly ngay)
    {
        var kq = await DoiChieuThatAsync(tenant, ngay, ngay, RepProjection.VongQuay);
        Assert.Equal(1, kq.SoNgayDaSo);
        return (kq.SoDongLech, kq.SoDongLechMoi);
    }

    private static (decimal?, decimal?, decimal?, decimal?, int?) NamSo(RptInventoryTurnover x)
        => (x.CogsAmount, x.OpeningValueAmount, x.ClosingValueAmount, x.TurnoverRatio, x.DaysOfInventory);

    private static readonly (decimal?, decimal?, decimal?, decimal?, int?) NamSoTrong = (null, null, null, null, null);

    // ═════════════════════════ TC-54 / D-723 ⑥ ═════════════════════════

    [Fact]
    public async Task TC54_i_D723_thang_10_11_da_chot__ghi_quy_4__dong_thang_giu_nguyen_Id__ghi_lai_o_thi_thay()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, new DateOnly(2022, 9, 20));
        await GhiTuLauAsync(tenant);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await DungXongAsync(tenant, Q4Tu.AddDays(-1), Q4Den, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Q4Tu, T11Den, RepProjection.VongQuay);
        await ChotThatAsync(tenant, Q4Tu, T10Den);
        await ChotThatAsync(tenant, T11Tu, T11Den);
        var daChot = (await VongAsync(tenant)).Select(x => x.Id).Order().ToList();
        Assert.Single(await VongAsync(tenant), x => x.PeriodStart == Q4Tu && x.PeriodEnd == T10Den);

        await DungXongAsync(tenant, T12Tu, Q4Den, RepProjection.VongQuay);

        var quy = await VongAsync(tenant, Q4Tu, Q4Den, "A");
        Assert.Equal((10m, 10m, false), (quy.OpeningQty, quy.ClosingQty, quy.CostMissing));
        Assert.Equal(daChot, (await VongAsync(tenant)).Where(x => x.PeriodEnd <= T11Den).Select(x => x.Id).Order());

        // Ghi lại cùng ô `PeriodEnd` thì thay dòng cũ, không chèn thêm; dòng tháng đã chốt vẫn nguyên.
        await DungXongAsync(tenant, T12Tu, Q4Den, RepProjection.VongQuay);

        Assert.NotEqual(quy.Id, (await VongAsync(tenant, Q4Tu, Q4Den, "A")).Id);
        Assert.Equal(daChot, (await VongAsync(tenant)).Where(x => x.PeriodEnd <= T11Den).Select(x => x.Id).Order());
    }

    [Fact]
    public async Task TC54_ii_iii_D723_thieu_dong_thi_chot_ky_0014__rebuild_roi_chot__da_chot_thi_ghi_lai_0011()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, T12Tu.AddDays(-5));
        await GhiTuLauAsync(tenant);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await DungXongAsync(tenant, T12Tu.AddDays(-1), Q4Den, RepProjection.TonKhoNgay);

        await ChotBiChanAsync(tenant, T12Tu, Q4Den);
        Assert.Empty(await VongAsync(tenant));
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);

        await DungXongAsync(tenant, T12Tu, Q4Den, RepProjection.VongQuay);
        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, T12Tu, Q4Den)).Status);
        var anh = (await VongAsync(tenant)).Select(x => x.Id).Order().ToList();
        Assert.NotEmpty(anh);

        var quaApi = await Assert.ThrowsAsync<BusinessException>(
            () => RebuildAsync(tenant, Q4Den, Q4Den, RepProjection.VongQuay));
        // Lượt đã xếp hàng trước lúc chốt đi thẳng vào bộ ghi: cổng dưới khoá vẫn chặn.
        var quaBoGhi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(
            async sp => await sp.GetServices<IBoGhiO>().Single(x => x.Projection == RepProjection.VongQuay).GhiNgayAsync(
                Q4Den, await sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), Guid.NewGuid(), default),
            tenant));

        Assert.Equal((ReportingErrorCodes.KyDaChot, ReportingErrorCodes.KyDaChot), (quaApi.Code, quaBoGhi.Code));
        Assert.Equal(anh, (await VongAsync(tenant)).Select(x => x.Id).Order());
    }

    /// <summary>Phần số của TC-54 (iv); API và màn hình thuộc lát 9a.</summary>
    [Fact]
    public async Task TC54_iv_D723_4_ky_dang_chay_khong_co_dong__lan_dem_va_rebuild()
    {
        var tenant = await TenantTonMoiAsync();
        var kho = await KhoTonAsync(tenant);
        var homNay = NgayKinhDoanh.TuUtc(DateTime.UtcNow);
        await NhapAsync(tenant, kho, "A", 10, homNay.AddDays(-40));

        await NhipLanAsync(tenant, homNay);

        var dong = await VongAsync(tenant);
        Assert.Contains(dong, x => x.PeriodEnd.DayOfWeek == DayOfWeek.Sunday);
        Assert.All(dong, x => Assert.True(x.PeriodEnd < homNay, $"Kỳ {x.PeriodStart}..{x.PeriodEnd} chưa kết thúc."));

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => RebuildAsync(tenant, homNay.AddDays(-1), homNay, RepProjection.VongQuay));
        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Equal(dong.Count, (await VongAsync(tenant)).Count);
    }

    /// <summary>TC-54 (v): unique index dòng lệch mở không được gộp dòng của quý vào dòng của tháng.</summary>
    [Fact]
    public async Task TC54_v_thang_va_quy_cung_PeriodEnd_cung_lech__hai_dong_lech__chot_ky_0014()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, T12Tu.AddDays(-5));
        await GhiTuLauAsync(tenant);
        await DungXongAsync(tenant, T12Tu.AddDays(-1), Q4Den, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, T12Tu, Q4Den, RepProjection.VongQuay);
        await SuaAsync(
            """
            update "RptInventoryTurnover" set "OpeningQty" = "OpeningQty" + 1 where "TenantId" = $1 and "PeriodEnd" = $2
            """, tenant, Q4Den);

        Assert.Equal((2, 2), await DoiChieuVongAsync(tenant, Q4Den));

        Assert.Equal(
            [$"H:{kho:N}:A:OpeningQty", $"Q:{kho:N}:A:OpeningQty"],
            (await LechTonAsync(tenant)).Select(x => x.FactKey));
        await ChotBiChanAsync(tenant, T12Tu, Q4Den);
    }

    /// <summary>`D-728` ⑥ (i) đủ chuỗi: giá vốn duyệt muộn phải tính lại cả ảnh tồn lẫn vòng quay mới chốt được.</summary>
    [Fact]
    public async Task D728_i_gia_von_duyet_muon__rebuild_anh_ton_chua_du__rebuild_them_vong_quay_thi_chot_duoc()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 3, Cn04);
        await GhiTuLauAsync(tenant);
        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);
        Assert.Equal((0, 0), await DoiChieuVongAsync(tenant, Cn11));

        await GieoGiaTonAsync(tenant, "A", 100m);
        // Giá trị đầu kỳ của vòng quay lấy từ ảnh ngày `PeriodStart − 1`, nên ảnh đó cũng phải tính lại.
        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);
        await ChotBiChanAsync(tenant, T2, Cn11);
        await DoiChieuVongAsync(tenant, Cn11);
        Assert.Contains(await LechTonAsync(tenant), x => x.Projection == RepProjection.VongQuay && x.ResolvedAtUtc == null);

        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, T2, Cn11)).Status);
        Assert.All(await LechTonAsync(tenant), x => Assert.NotNull(x.ResolvedAtUtc));
    }

    // ═════════════════════════ D-752 ⑥ ═════════════════════════

    /// <summary>
    /// (ii)(iv) = TC-54 (vi)(viii). Tuần 1: tồn đầu 10, bán 5, giá vốn 100 ⇒ 10 ngày tồn; tuần 2: tồn đầu 5, bán 2 ⇒ 14 ngày.
    /// </summary>
    [Fact]
    public async Task D752_ii_iv_doi_Setting_nguong__0_dong_lech_va_chot_duoc__ky_mo_rebuild_ra_nhan_moi__sua_so_ngay_van_lech()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, Cn04);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await HoaDonKhoAsync(tenant, kho, "A", 5, F8);
        await XuatBanAsync(tenant, kho, "A", 5, F8);
        await HoaDonKhoAsync(tenant, kho, "A", 2, F8.AddDays(7));
        await XuatBanAsync(tenant, kho, "A", 2, F8.AddDays(7));
        await GhiTuLauAsync(tenant);
        await DungXongAsync(tenant, T2, Cn18, RepProjection.BanHang);
        await DungXongAsync(tenant, T2, Cn18, RepProjection.HieuSuatKenh);
        await DungXongAsync(tenant, Cn04, Cn18, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn18, RepProjection.VongQuay);
        var tuan1 = await VongAsync(tenant, T2, Cn11, "A");
        Assert.Equal(((decimal?)500m, (decimal?)1000m, (decimal?)500m, (decimal?)0.666667m, (int?)10), NamSo(tuan1));
        Assert.Equal(MovementClass.Fast, tuan1.MovementClass);
        var tuan2 = await VongAsync(tenant, T2.AddDays(7), Cn18, "A");
        Assert.Equal(((int?)14, MovementClass.Fast), (tuan2.DaysOfInventory, tuan2.MovementClass));

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ISettingManager>()
                .SetForTenantAsync(tenant, ReportingSettingNames.MovementClassThresholds, "5,12,20");
            return true;
        });

        Assert.Equal((0, 0), await DoiChieuVongAsync(tenant, Cn11));
        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, T2, Cn11)).Status);
        Assert.Equal(MovementClass.Fast, (await VongAsync(tenant, T2, Cn11, "A")).MovementClass);

        await DungXongAsync(tenant, Cn18, Cn18, RepProjection.VongQuay);
        Assert.Equal(MovementClass.Slow, (await VongAsync(tenant, T2.AddDays(7), Cn18, "A")).MovementClass);

        await SuaAsync(
            """
            update "RptInventoryTurnover" set "DaysOfInventory" = 15 where "TenantId" = $1 and "PeriodEnd" = $2
            """, tenant, Cn18);
        Assert.Equal((1, 1), await DoiChieuVongAsync(tenant, Cn18));
        Assert.Equal($"T:{kho:N}:A:DaysOfInventory", Assert.Single(await LechTonAsync(tenant)).FactKey);
        await ChotBiChanAsync(tenant, T2.AddDays(7), Cn18);
    }

    /// <summary>(iii) = TC-54 (vii).</summary>
    [Fact]
    public async Task D752_iii_dong_Dead_theo_so_luong_sua_thanh_Unclassified__mot_dong_GiaTri_MovementClass__chot_ky_0014()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, Cn04);
        await GhiTuLauAsync(tenant);
        await GieoGiaTonAsync(tenant, "A", 100m);
        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);
        var dong = await VongAsync(tenant, T2, Cn11, "A");
        Assert.Equal((MovementClass.Dead, (int?)null), (dong.MovementClass, dong.DaysOfInventory));

        await SuaAsync(
            """update "RptInventoryTurnover" set "MovementClass" = 4 where "TenantId" = $1""", tenant);

        Assert.Equal((1, 1), await DoiChieuVongAsync(tenant, Cn11));
        var lech = Assert.Single(await LechTonAsync(tenant));
        Assert.Equal((RepMismatchKind.GiaTri, $"T:{kho:N}:A:MovementClass"), (lech.MismatchKind, lech.FactKey));
        await ChotBiChanAsync(tenant, T2, Cn11);
    }

    // ═════════════════════════ D-753 ⑥ — ảnh tồn bắt đầu giữa kỳ (F = 08/09) ═════════════════════════

    /// <summary>
    /// (i)(ii)(v)(vi) = TC-54 (ix)(x)(xiii)(xiv). `BANHET` nhập trước kỳ, bán hết ngày 06 (trước F). <paramref name="coSkuKhac"/>:
    /// còn SKU khác có tồn đầu ngày F, hoặc mọi tồn đầu ngày F bằng `0` (phải hỏi sổ cái).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task D753_i_ii_v_vi_anh_ton_bat_dau_giua_ky(bool coSkuKhac)
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "BANHET", 10, Cn04.AddDays(-3));
        await GieoGiaTonAsync(tenant, "BANHET", 100m);
        await HoaDonKhoAsync(tenant, kho, "BANHET", 10, T2.AddDays(1));
        await XuatBanAsync(tenant, kho, "BANHET", 10, T2.AddDays(1));

        if (coSkuKhac)
        {
            await NhapAsync(tenant, kho, "CON", 3, Cn04.AddDays(-3));
        }

        await NhapAsync(tenant, kho, "MOI", 4, F8.AddDays(1));
        await GieoGiaTonAsync(tenant, "MOI", 100m);
        await HoaDonKhoAsync(tenant, kho, "MOI", 2, F8.AddDays(2));
        await XuatBanAsync(tenant, kho, "MOI", 2, F8.AddDays(2));
        await DungXongAsync(tenant, T2, Cn11, RepProjection.BanHang);
        await DungXongAsync(tenant, F8, Cn11, RepProjection.TonKhoNgay);

        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        var banHet = await VongAsync(tenant, T2, Cn11, "BANHET");
        Assert.Equal((0m, 0m, true, 4), (banHet.OpeningQty, banHet.ClosingQty, banHet.CostMissing, banHet.CoveredDays));
        Assert.Equal(NamSoTrong, NamSo(banHet));
        var moi = await VongAsync(tenant, T2, Cn11, "MOI");
        Assert.False(moi.CostMissing);
        Assert.Equal(((decimal?)200m, (decimal?)0m, (decimal?)200m, (decimal?)2m, (int?)4), NamSo(moi));
        Assert.Equal((0, 0), await DoiChieuVongAsync(tenant, Cn11));

        // Tính từ `PeriodStart`: tồn đầu kỳ 10 mà chưa có giá trị, vẫn thiếu.
        await DungXongAsync(tenant, T2, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);
        banHet = await VongAsync(tenant, T2, Cn11, "BANHET");
        Assert.Equal((10m, true), (banHet.OpeningQty, banHet.CostMissing));

        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);
        banHet = await VongAsync(tenant, T2, Cn11, "BANHET");
        Assert.False(banHet.CostMissing);
        Assert.Equal(((decimal?)1000m, (decimal?)1000m, (decimal?)0m, (decimal?)2m, (int?)4), NamSo(banHet));
    }

    /// <summary>
    /// (iii) = TC-54 (xi). Bút toán đầu tiên của tenant lúc 18:00 UTC ngày 07, tức 01:00 giờ VN ngày F: mốc "trước F" phải là đầu
    /// ngày F theo giờ kinh doanh.
    /// </summary>
    [Fact]
    public async Task D753_iii_but_toan_dau_tien_dung_ngay_F__khong_CostMissing()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await ChungTuKhoAsync(tenant, kho, "A", StockDocumentType.GoodsReceipt, 5, Gio(F8.AddDays(-1), 18));
        await GieoGiaTonAsync(tenant, "A", 100m);
        await DungXongAsync(tenant, F8, Cn11, RepProjection.TonKhoNgay);

        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        var dong = await VongAsync(tenant, T2, Cn11, "A");
        Assert.Equal((0m, 5m, false), (dong.OpeningQty, dong.ClosingQty, dong.CostMissing));
        Assert.Equal(((decimal?)0m, (decimal?)500m), (dong.OpeningValueAmount, dong.ClosingValueAmount));
        Assert.Equal((0, 0), await DoiChieuVongAsync(tenant, Cn11));
    }

    /// <summary>(iv) = TC-54 (xii): F = `PeriodStart`; rồi tenant có ảnh `PeriodStart − 1` mà SKU mới không có.</summary>
    [Fact]
    public async Task D753_iv_F_bang_PeriodStart_hoac_co_anh_truoc_ky__khong_CostMissing()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "BANHET", 10, Cn04.AddDays(-3));
        await XuatBanAsync(tenant, kho, "BANHET", 10, Cn04.AddDays(-2));
        await GieoGiaTonAsync(tenant, "BANHET", 100m);
        await DungXongAsync(tenant, T2, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        var banHet = await VongAsync(tenant, T2, Cn11, "BANHET");
        Assert.Equal((false, (decimal?)0m), (banHet.CostMissing, banHet.OpeningValueAmount));

        await NhapAsync(tenant, kho, "MOI", 4, F8.AddDays(-1));
        await GieoGiaTonAsync(tenant, "MOI", 100m);
        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        var moi = await VongAsync(tenant, T2, Cn11, "MOI");
        Assert.Equal((false, (decimal?)0m, (decimal?)400m), (moi.CostMissing, moi.OpeningValueAmount, moi.ClosingValueAmount));
    }

    // ═════════════════════════ TC-55 / D-724 ⑥ ═════════════════════════

    /// <summary>Phần số của TC-55; nhãn màn hình và tệp xuất thuộc lát 9a, F1.</summary>
    [Fact]
    public async Task TC55_D724_don_trong_kho__moi_kho_cua_SKU_CostMissing__SKU_khac_co_so__fact_co_kho_roi_rebuild_thi_co_so()
    {
        var tenant = await TenantDoiChieuAsync();
        var khoA = await KhoTonAsync(tenant);
        var khoB = await KhoTonAsync(tenant);
        await NhapAsync(tenant, khoA, "S", 10, Cn04);
        await NhapAsync(tenant, khoB, "S", 4, Cn04);
        await NhapAsync(tenant, khoA, "KHAC", 2, Cn04);
        await GieoGiaTonAsync(tenant, "S", 100m);
        await GieoGiaTonAsync(tenant, "KHAC", 100m);
        await HoaDonKhoAsync(tenant, khoA, "S", 3, T2.AddDays(1));
        await XuatBanAsync(tenant, khoA, "S", 3, T2.AddDays(1));
        await HoaDonKhoAsync(tenant, khoA, "KHAC", 1, T2.AddDays(1));
        await XuatBanAsync(tenant, khoA, "KHAC", 1, T2.AddDays(1));
        var don = await DonKhongKhoAsync(tenant, "S", 5, T2.AddDays(2));
        await DungXongAsync(tenant, T2, Cn11, RepProjection.BanHang);
        await DungXongAsync(tenant, Cn04, Cn11, RepProjection.TonKhoNgay);

        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        var dong = await VongAsync(tenant);
        var a = Assert.Single(dong, x => x.Sku == "S" && x.WarehouseId == khoA);
        var b = Assert.Single(dong, x => x.Sku == "S" && x.WarehouseId == khoB);
        Assert.Equal((true, true), (a.CostMissing, b.CostMissing));
        Assert.Equal((NamSoTrong, NamSoTrong), (NamSo(a), NamSo(b)));
        Assert.Equal((10m, 7m, 4m, 4m), (a.OpeningQty, a.ClosingQty, b.OpeningQty, b.ClosingQty));
        Assert.Equal((MovementClass.Unclassified, MovementClass.Dead), (a.MovementClass, b.MovementClass));
        Assert.Equal((decimal?)100m, Assert.Single(dong, x => x.Sku == "KHAC").CogsAmount);

        await SuaAsync("""update "OrdOrders" set "WarehouseId" = $2 where "Id" = $1""", don, khoB);
        await DungXongAsync(tenant, T2, Cn11, RepProjection.BanHang);
        await DungXongAsync(tenant, Cn11, Cn11, RepProjection.VongQuay);

        dong = await VongAsync(tenant);
        a = Assert.Single(dong, x => x.Sku == "S" && x.WarehouseId == khoA);
        b = Assert.Single(dong, x => x.Sku == "S" && x.WarehouseId == khoB);
        Assert.Equal((false, (decimal?)300m, false, (decimal?)500m), (a.CostMissing, a.CogsAmount, b.CostMissing, b.CogsAmount));
    }

    // ═════════════════════════ Cổng ghi vòng quay (`REP-003-arch` §5.3) ═════════════════════════

    private static RptInventoryTurnover DongVong(Guid? tenant, string sku, bool thieu = false)
        => new(
            Guid.NewGuid(), tenant, new KyVongQuay(LoaiKyVongQuay.Thang, new DateOnly(2019, 3, 1), new DateOnly(2019, 3, 31)),
            new DongVongQuay(
                Guid.Parse("cccccccc-0000-0000-0000-000000000002"), sku, 10.125m, 2.5m, 6.313m,
                thieu ? null : 1234m, thieu ? null : 5678m, thieu ? null : 90m,
                thieu ? null : 0.428155m, thieu ? null : 72, thieu ? MovementClass.Unclassified : MovementClass.Moving, 31),
            Guid.NewGuid());

    private Task<bool> ChenVongAsync(Guid? tenant, IReadOnlyList<RptInventoryTurnover> dong, bool transactional = true)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ICongGhiVongQuay>().ChenAsync(dong);
            return true;
        }, tenant, transactional);

    private async Task<long> DemVongAsync(Guid tenant)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select count(*) from "RptInventoryTurnover" where "TenantId" = $1""");
        cmd.Parameters.AddWithValue(tenant);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task Lat8_cong_ghi_vong_quay__doc_lai_bang_EF_moi_cot_bang_ke_ca_null__CacCot_bang_model()
    {
        var tenant = Guid.NewGuid();
        var vao = new[] { DongVong(tenant, "A"), DongVong(tenant, "B", thieu: true) };

        await ChenVongAsync(tenant, vao);

        var ra = await VongAsync(tenant);
        var cot = await TrongUowAsync(async sp =>
        {
            var db = await sp.GetRequiredService<IRepository<RptInventoryTurnover, Guid>>().GetDbContextAsync();
            return db.Model.FindEntityType(typeof(RptInventoryTurnover))!.GetProperties()
                .Select(x => (Ten: x.GetColumnName(), x.PropertyInfo)).ToList();
        });

        Assert.Equal(cot.Select(x => x.Ten).Order(StringComparer.Ordinal), CongGhiVongQuay.CacCot.Order(StringComparer.Ordinal));
        Assert.Equal(2, ra.Count);

        foreach (var (a, b) in vao.Zip(ra))     // cả hai xếp A, B
        {
            foreach (var p in cot)
            {
                Assert.Equal((p.Ten, p.PropertyInfo!.GetValue(a)), (p.Ten, p.PropertyInfo!.GetValue(b)));
            }
        }
    }

    [Fact]
    public async Task Lat8_cong_ghi_vong_quay__ngoai_giao_dich_va_dong_tenant_khac__nem__0_dong()
    {
        var tenant = Guid.NewGuid();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ChenVongAsync(tenant, [DongVong(tenant, "A")], transactional: false));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChenVongAsync(tenant, [], transactional: false));

        var khac = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ChenVongAsync(tenant, [DongVong(tenant, "A"), DongVong(khac, "B")]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChenVongAsync(tenant, [DongVong(null, "H")]));

        Assert.Equal((0L, 0L), (await DemVongAsync(tenant), await DemVongAsync(khac)));
    }

    // ═════════════════════════ Pool đầy (`D-746` ⑥) ═════════════════════════

    private async Task ChoSoPhienChoKhoaKyAsync(long soPhien)
    {
        for (var dongHo = Stopwatch.StartNew(); ;)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                """
                select count(*) from pg_locks
                where locktype = 'advisory' and not granted and classid::bigint = $1
                  and database = (select oid from pg_database where datname = current_database())
                """);
            cmd.Parameters.AddWithValue((long)ReportingLockKeys.KhongGianKyChot);

            if ((long)(await cmd.ExecuteScalarAsync())! == soPhien)
            {
                return;
            }

            Assert.True(dongHo.Elapsed < TimeSpan.FromSeconds(20), $"Không thấy {soPhien} phiên chờ khoá kỳ chốt.");
            await Task.Delay(15);
        }
    }

    /// <summary>
    /// Pool 3 kết nối: chốt kỳ và hai lượt ghi chiếm hết. Lượt chốt vẫn xong vì dưới khoá nó không mở kết nối thứ hai
    /// (`D-755`, `D-768` (2); rủi ro K11 của `REP-003-arch` hết). Gọi lại vẫn ra kỳ đã chốt.
    /// </summary>
    [Fact]
    public async Task D746_pool_day_luc_chot_ba_ngay__van_chot_duoc__duoi_khoa_khong_mo_ket_noi_thu_hai()
    {
        var tenant = await TenantDoiChieuAsync();
        var den = T2.AddDays(2);
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 5, T2);
        await DungXongAsync(tenant, T2, den, RepProjection.TonKhoNgay);
        await DungXongAsync(tenant, T2, den, RepProjection.VongQuay);
        await GhiTuLauAsync(tenant);

        var ketNoi = ha.Di.GetRequiredService<IOptionsMonitor<AbpDbConnectionOptions>>().CurrentValue.ConnectionStrings;
        var goc = ketNoi.Default;
        Exception? loi;

        try
        {
            ketNoi.Default = new NpgsqlConnectionStringBuilder(goc)
            {
                MaxPoolSize = 3, Timeout = 3, ApplicationName = "rep003-pool-day"
            }.ConnectionString;

            Task<bool>[] ghi;

            await using (var rao = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), tenant))
            {
                var chot = ChotThatAsync(tenant, T2, den);
                await ChoSoPhienChoKhoaKyAsync(1);
                ghi = Enumerable.Range(0, 2).Select(_ => TrongUowAsync(async sp =>
                {
                    await sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync();
                    return true;
                }, tenant)).ToArray();
                await ChoSoPhienChoKhoaKyAsync(2);        // chốt kỳ + một lượt ghi; lượt ghi thứ hai xếp hàng ở pool
                await Task.Delay(500);

                await rao.CommitAsync();
                loi = await Record.ExceptionAsync(() => chot);
            }

            await Task.WhenAll(ghi);

            Assert.Null(loi);
            Assert.Single(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);

            Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, T2, den)).Status);
        }
        finally
        {
            ketNoi.Default = goc;
        }
    }
}

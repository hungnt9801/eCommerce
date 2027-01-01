using eCommerce.Inventory;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §9.1 lát 4a trên Host thật + PostgreSQL: rebuild `TonKhoNgay` qua API và worker. Mỗi ca một tenant mới nên
/// sổ cái chỉ có bút toán của ca đó. Bút toán đi qua dịch vụ kho thật, giờ nghiệp vụ là tham số `at`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static DateTime Gio(DateOnly ngay, int gio = 3) => ngay.ToDateTime(new TimeOnly(gio, 0), DateTimeKind.Utc);

    /// <summary>Tenant mới, `admin` có quyền rebuild và chốt kỳ.</summary>
    private async Task<Guid> TenantTonMoiAsync()
    {
        var tenant = Guid.NewGuid();
        await CapQuyenBaoCaoAsync(tenant);
        return tenant;
    }

    private async Task<Guid> KhoTonAsync(Guid tenant)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>()
                .InsertAsync(new Warehouse(id, "L4A-" + id.ToString("N")[..16], "Kho kiểm thử tồn ngày"), autoSave: true);
            return true;
        }, tenant);

        return id;
    }

    private Task<bool> ChungTuKhoAsync(
        Guid tenant, Guid kho, string sku, StockDocumentType loai, decimal soLuong, DateTime at, Guid? khoDich = null)
        => TrongUowAsync(async sp =>
        {
            var ct = new StockDocument(Guid.NewGuid(), loai, "L4A-" + Guid.NewGuid().ToString("N")[..16], kho, at, khoDich);
            await sp.GetRequiredService<IRepository<StockDocument, Guid>>().InsertAsync(ct, autoSave: true);
            await sp.GetRequiredService<IRepository<StockDocumentLine, Guid>>()
                .InsertAsync(new StockDocumentLine(Guid.NewGuid(), ct.Id, sku, soLuong), autoSave: true);
            await sp.GetRequiredService<StockPostingService>().GhiSoAsync(ct.Id, at);
            return true;
        }, tenant);

    private Task<bool> NhapAsync(Guid tenant, Guid kho, string sku, decimal soLuong, DateOnly ngay)
        => ChungTuKhoAsync(tenant, kho, sku, StockDocumentType.GoodsReceipt, soLuong, Gio(ngay));

    private Task<Guid> GiuChoTonAsync(Guid tenant, Guid kho, string sku, int soLuong, DateTime at)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<StockReservationService>()
            .GiuChoAsync(kho, sku, soLuong, at, TimeSpan.FromDays(3650), "Test", Guid.NewGuid().ToString("N"), null)).Id, tenant);

    private Task<bool> NhaChoTonAsync(Guid tenant, Guid giuCho, DateTime at)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<StockReservationService>().NhaChoAsync(giuCho, at, ReservationStatus.Released);
            return true;
        }, tenant);

    /// <summary>Đẩy giờ GHI của mọi bút toán đã có ra ngoài cửa sổ chồng 5 phút.</summary>
    private async Task GhiTuLauAsync(Guid tenant)
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """update "InvStockLedger" set "CreationTime" = now() - interval '1 day' where "TenantId" = $1""");
        cmd.Parameters.AddWithValue(tenant);
        await cmd.ExecuteNonQueryAsync();
    }

    private Task<RepRunLog> RebuildTonNgayAsync(Guid tenant, DateOnly tu, DateOnly den)
        => RebuildAsync(tenant, tu, den, RepProjection.TonKhoNgay);

    /// <summary>
    /// Sau ảnh tồn, trước chốt kỳ (`REP-003-arch` §7.3): kỳ vòng quay kết thúc trong khoảng mà thiếu dòng thì `0014`
    /// (`D-723` (3)). Khoảng không có ngày cuối kỳ ghi 0 dòng.
    /// </summary>
    private async Task RebuildVongQuayAsync(Guid tenant, DateOnly tu, DateOnly den)
        => Assert.Equal(RepRunStatus.Succeeded, (await RebuildAsync(tenant, tu, den, RepProjection.VongQuay)).Status);

    private async Task<RepRunLog> RebuildAsync(Guid tenant, DateOnly tu, DateOnly den, RepProjection phepChieu)
    {
        var lan = await TrongUowAsync(
            sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(new StartRebuildInput
            {
                FromDate = tu, ToDate = den, Projection = phepChieu, Reason = "Rebuild tồn ngày " + Guid.NewGuid()
            }),
            tenant);
        Assert.False(lan.AlreadyRequested);

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        return await DocLuotAsync(lan.Id, tenant);
    }

    private Task<List<RptInventoryDailySnapshot>> AnhTonNgayAsync(Guid tenant, DateOnly ngay)
        => TrongUowAsync(
            async sp => (await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>()
                    .GetListAsync(x => x.BusinessDate == ngay))
                .OrderBy(x => x.WarehouseId).ThenBy(x => x.Sku, StringComparer.Ordinal).ToList(),
            tenant);

    private static string BamAnhTon(IEnumerable<RptInventoryDailySnapshot> dong)
        => string.Join('\n', dong.Select(x => string.Join('|',
            x.BusinessDate, x.WarehouseId, x.Sku, x.OpeningQty, x.ReceiptQty, x.SaleQty, x.ReturnQty, x.AdjustmentDelta,
            x.TransferInQty, x.TransferOutQty, x.ClosingOnHand, x.ClosingReserved, x.ClosingAvailable, x.InventoryValueAmount,
            x.Currency, x.CostMissing)));

    [Fact]
    public async Task TC04_TC05_TC09_chay_lai_khong_nhan_ban__them_but_toan_thi_thay_dong__muoi_lan_cung_so__tenant_khac_khong_bi_xoa()
    {
        var (tenant, khac, ngay) = (await TenantTonMoiAsync(), await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        var khoKhac = await KhoTonAsync(khac);
        await NhapAsync(tenant, kho, "A", 10, ngay);
        await NhapAsync(tenant, kho, "B", 5, ngay.AddDays(-1));
        await NhapAsync(khac, khoKhac, "A", 99, ngay);
        await RebuildTonNgayAsync(khac, ngay, ngay);
        var cuaKhac = BamAnhTon(await AnhTonNgayAsync(khac, ngay));

        var lan1 = await RebuildTonNgayAsync(tenant, ngay, ngay);
        var lan2 = await RebuildTonNgayAsync(tenant, ngay, ngay);

        Assert.Equal((RepRunStatus.Succeeded, 2L, 2L), (lan2.Status, lan1.RowsWritten, lan2.RowsWritten));
        Assert.Equal(2, (await AnhTonNgayAsync(tenant, ngay)).Count);

        await NhapAsync(tenant, kho, "A", 3, ngay);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        var dong = await AnhTonNgayAsync(tenant, ngay);
        Assert.Equal(
            [("A", 0m, 13m, 13m, true), ("B", 5m, 0m, 5m, true)],
            dong.Select(x => (x.Sku, x.OpeningQty, x.ReceiptQty, x.ClosingOnHand, x.CostMissing)));

        var bam = BamAnhTon(dong);
        for (var i = 0; i < 10; i++)
        {
            await RebuildTonNgayAsync(tenant, ngay, ngay);
            Assert.Equal(bam, BamAnhTon(await AnhTonNgayAsync(tenant, ngay)));
        }

        Assert.Equal(cuaKhac, BamAnhTon(await AnhTonNgayAsync(khac, ngay)));
    }

    [Fact]
    public async Task TC27_chuyen_kho__hai_dong_theo_hai_kho()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var khoA = await KhoTonAsync(tenant);
        var khoB = await KhoTonAsync(tenant);
        await NhapAsync(tenant, khoA, "A", 8, ngay.AddDays(-1));
        await ChungTuKhoAsync(tenant, khoA, "A", StockDocumentType.StockTransfer, 5, Gio(ngay), khoB);

        await RebuildTonNgayAsync(tenant, ngay, ngay);

        var dong = await AnhTonNgayAsync(tenant, ngay);
        var a = Assert.Single(dong, x => x.WarehouseId == khoA);
        var b = Assert.Single(dong, x => x.WarehouseId == khoB);
        Assert.Equal((8m, 5m, 0m, 3m), (a.OpeningQty, a.TransferOutQty, a.TransferInQty, a.ClosingOnHand));
        Assert.Equal((0m, 0m, 5m, 5m), (b.OpeningQty, b.TransferOutQty, b.TransferInQty, b.ClosingOnHand));
    }

    [Fact]
    public async Task TC46_i_rebuild_TonKhoNgay_khong_dung_toi_fact_va_tong_hop_doanh_thu()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 4, ngay);
        await DonAsync(tenant, ngay);
        Assert.Equal(RepRunStatus.Succeeded, (await RebuildAsync(tenant, ngay, ngay, RepProjection.BanHang)).Status);

        async Task<(List<Guid> Fact, List<Guid> Gop, decimal DoanhThu)> DoanhThuAsync()
        {
            var gop = await GopAsync(tenant);
            return ((await FactAsync(tenant)).Select(x => x.Id).Order().ToList(),
                gop.Select(x => x.Id).Order().ToList(), gop.Sum(x => x.Revenue));
        }

        var truoc = await DoanhThuAsync();
        Assert.NotEmpty(truoc.Fact);
        Assert.NotEmpty(truoc.Gop);

        // Đơn thứ hai chưa được tổng hợp: lượt tồn kho mà rẽ sang đường doanh thu thì fact và ô gộp đổi.
        await DonAsync(tenant, ngay);

        var run = await RebuildTonNgayAsync(tenant, ngay, ngay);

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        Assert.Single(await AnhTonNgayAsync(tenant, ngay));
        var sau = await DoanhThuAsync();
        Assert.Equal(truoc.Fact, sau.Fact);
        Assert.Equal(truoc.Gop, sau.Gop);
        Assert.Equal(truoc.DoanhThu, sau.DoanhThu);
    }

    /// <summary>TC-13 phần tồn trên adapter giá vốn thật và cột thật: CHECK `GiaTri_CoCo` chặn cờ lệch giá trị.</summary>
    [Fact]
    public async Task TC13_gia_von_da_duyet_cua_tenant_vao_gia_tri_ton__chua_duyet_thi_trong__0_la_0()
    {
        var (tenant, khac, ngay) = (await TenantTonMoiAsync(), await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "DUYET", 3, ngay);
        await NhapAsync(tenant, kho, "CHUA", 3, ngay);
        await NhapAsync(tenant, kho, "KHONG0", 3, ngay);
        await NhapAsync(tenant, kho, "CUA-KHAC", 3, ngay);
        await GieoGiaVonChuaDuyetAsync(tenant, ngay.AddDays(-5), "DUYET", 33_333.5m);
        await GieoGiaVonChuaDuyetAsync(tenant, ngay.AddDays(-5), "KHONG0", 0m);
        await GieoGiaVonChuaDuyetAsync(khac, ngay.AddDays(-5), "CUA-KHAC", 1_000m);
        await SuaAsync(
            """
            update "PrcCostPrices" set "ApprovedBy" = gen_random_uuid(), "ApprovedAtUtc" = now()
            where "TenantId" in ($1, $2)
            """, tenant, khac);
        await GieoGiaVonChuaDuyetAsync(tenant, ngay.AddDays(-5), "CHUA", 500m);

        var run = await RebuildTonNgayAsync(tenant, ngay, ngay);

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        // 3 × 33.333,5 = 100.000,5 ⇒ 100.001 (làm tròn một lần, tới đồng).
        Assert.Equal(
            [("CHUA", null, true), ("CUA-KHAC", null, true), ("DUYET", 100_001m, false), ("KHONG0", (decimal?)0m, false)],
            (await AnhTonNgayAsync(tenant, ngay)).Select(x => (x.Sku, x.InventoryValueAmount, x.CostMissing)));
    }

    [Fact]
    public async Task TC52_ii_giu_cho_cuoi_ngay_cong_tu_so_cai__khong_lay_InvItems()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, ngay.AddDays(-1));
        var giu = await GiuChoTonAsync(tenant, kho, "A", 5, Gio(ngay));
        await NhaChoTonAsync(tenant, giu, Gio(ngay.AddDays(1)));

        await RebuildTonNgayAsync(tenant, ngay, ngay);

        var dong = Assert.Single(await AnhTonNgayAsync(tenant, ngay));
        Assert.Equal((10m, 5m, 5m), (dong.ClosingOnHand, dong.ClosingReserved, dong.ClosingAvailable));
    }

    [Fact]
    public async Task TC52_v_nha_ghi_lui_ve_truoc_luc_giu__0006__luot_loi__khong_co_o()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, ngay.AddDays(-2));
        var giu = await GiuChoTonAsync(tenant, kho, "A", 5, Gio(ngay));
        await NhaChoTonAsync(tenant, giu, Gio(ngay.AddDays(-1)));

        var run = await RebuildTonNgayAsync(tenant, ngay.AddDays(-1), ngay);

        Assert.Equal((RepRunStatus.Failed, (string?)ReportingErrorCodes.TonKhoAm), (run.Status, run.LastErrorCode));
        Assert.Empty(await AnhTonNgayAsync(tenant, ngay.AddDays(-1)));
        Assert.Empty(await AnhTonNgayAsync(tenant, ngay));
    }

    [Fact]
    public async Task TC52_vi_but_toan_lui_commit_chen_giua_hai_ngay__ngay_sau_dung_so_cai()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, ngay.AddDays(-1));
        await GhiTuLauAsync(tenant);
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(
                new RepRunLog(id, RepRunLog.TenJob.Rebuild, RepProjection.TonKhoNgay, ngay, ngay.AddDays(2), 3,
                    "Lượt có bút toán lùi chen giữa", null, "l4a-" + id), autoSave: true);
            return true;
        }, tenant);
        var boGhi = new BoGhiCoDau[1];

        await ChayKhungAsync(id, tenant, new GomLog(), boGhi,
            trongLucGhi: d => d == ngay.AddDays(1) ? NhapAsync(tenant, kho, "A", 7, ngay.AddDays(-1)) : Task.CompletedTask);

        Assert.Equal((RepRunStatus.Succeeded, 3), ((await DocLuotAsync(id, tenant)).Status, (await DocLuotAsync(id, tenant)).WindowsDone));
        Assert.Equal(10m, Assert.Single(await AnhTonNgayAsync(tenant, ngay)).ClosingOnHand);
        Assert.Equal(17m, Assert.Single(await AnhTonNgayAsync(tenant, ngay.AddDays(1))).OpeningQty);
        Assert.Equal(17m, Assert.Single(await AnhTonNgayAsync(tenant, ngay.AddDays(2))).ClosingOnHand);
    }

    /// <summary>`D-722` ⑥ phần `OpeningQty` (TC-53). Dòng lệch ở kỳ chốt và chốt kỳ kế là việc của lát 5.</summary>
    [Fact]
    public async Task TC53_nhap_lui_vao_ky_chot__o_ky_chot_dung_yen__ngay_mo_dau_tien_theo_so_cai()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 100, ngay);
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, ngay, ngay.AddDays(1));
        await TrongUowAsync(sp => ChotAsync(sp, ngay), tenant);

        await NhapAsync(tenant, kho, "A", 10, ngay);
        var run = await RebuildTonNgayAsync(tenant, ngay.AddDays(1), ngay.AddDays(1));

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        Assert.Equal(100m, Assert.Single(await AnhTonNgayAsync(tenant, ngay)).ClosingOnHand);
        Assert.Equal(110m, Assert.Single(await AnhTonNgayAsync(tenant, ngay.AddDays(1))).OpeningQty);
    }

    [Fact]
    public async Task D738_cong_tac_tat__luot_da_xep_hang_Failed_0013__khong_con_Queued_Running()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(
                new RepRunLog(id, RepRunLog.TenJob.Rebuild, RepProjection.TonKhoNgay, ngay, ngay, 1,
                    "Xếp hàng trước khi tắt công tắc", null, "d738-" + id), autoSave: true);
            return true;
        }, tenant);
        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;

        try
        {
            tuyChon.BaoCaoTonKhoKenh = false;
            await MotLuotWorkerAsync<ReportRebuildWorker>();
        }
        finally
        {
            tuyChon.BaoCaoTonKhoKenh = true;
        }

        var run = await DocLuotAsync(id, tenant);
        Assert.Equal(
            (RepRunStatus.Failed, (string?)ReportingErrorCodes.KhongHoTroRebuild, 0),
            (run.Status, run.LastErrorCode, run.WindowsDone));
        await using var cmd = ha.Nguon.CreateCommand(
            """select count(*) from "RepRunLogs" where "Projection" >= 2 and "Status" in (0, 1)""");
        Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync())!);
        Assert.Empty(await AnhTonNgayAsync(tenant, ngay));
    }
}

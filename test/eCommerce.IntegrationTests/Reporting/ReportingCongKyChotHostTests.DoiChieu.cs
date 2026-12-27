using System.Diagnostics;
using eCommerce.Kernel.Locking;
using eCommerce.Pos;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` lát 2b2 (`D-695`, `D-696`, `REP-002-arch` §4.4) — TC-95, TC-96 (cũng là TC-27, TC-28 của `REP-001`): chốt kỳ đếm cả lệch
/// vừa thấy, đối chiếu lại tự đóng dòng đã khớp. Bộ giả đếm thẳng trong bộ nhớ nên không bắt được hai lỗi này; phải là
/// PostgreSQL thật. Dùng chung hạ tầng (hai giao dịch thật, `pg_locks`) với phần lát 2b.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private const string KhoaDoiChieu = "report:pg:doi-chieu";

    /// <summary>Một hoá đơn bán lẻ 1 dòng × 100.000, tạo lúc 10:00 giờ VN của ngày; chưa tổng hợp.</summary>
    private async Task GieoHoaDonAsync(DateOnly ngay)
    {
        var hoaDon = new RetailBill(
            Guid.NewGuid(), "R2B2-" + Guid.NewGuid().ToString("N")[..16], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        hoaDon.HoanTat(
            [new RetailBillLine(Guid.NewGuid(), hoaDon.Id, "R2B2-SKU", 1m, 100_000m)],
            [new RetailBillPayment(Guid.NewGuid(), hoaDon.Id, RetailPaymentMethod.Cash, 100_000m)]);

        // `Lines` không ánh xạ EF ⇒ chèn dòng riêng, như app service bán lẻ.
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RetailBill, Guid>>().InsertAsync(hoaDon);
            await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().InsertManyAsync(hoaDon.Lines);
            return true;
        });

        await using var cmd = ha.Nguon.CreateCommand("""update "PosRetailBills" set "CreationTime" = $2 where "Id" = $1""");
        cmd.Parameters.AddWithValue(hoaDon.Id);
        cmd.Parameters.AddWithValue(ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    private static Task<KetQuaDoiChieuDto> DoiChieuAsync(
        IServiceProvider sp, DateOnly ngay, RepProjection projection = RepProjection.BanHang)
        => sp.GetRequiredService<IReportAdminAppService>().RunReconciliationAsync(
            new RunReconciliationInput { FromDate = ngay, ToDate = ngay, Projection = projection });

    /// <summary>Mọi dòng lệch của ngày, đọc bằng kết nối riêng ⇒ chỉ thấy bản đã commit.</summary>
    private async Task<List<(Guid Id, short Loai, DateTime? DongLuc, Guid? DongBoi)>> LechAsync(DateOnly ngay)
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """
            select "Id", "MismatchKind", "ResolvedAtUtc", "ResolvedBy" from "RepConsistencyChecks"
            where "FactDate" = $1 order by "MismatchKind", "Id"
            """);
        cmd.Parameters.AddWithValue(ngay);

        await using var doc = await cmd.ExecuteReaderAsync();
        var ket = new List<(Guid, short, DateTime?, Guid?)>();

        while (await doc.ReadAsync())
        {
            ket.Add((doc.GetGuid(0), doc.GetInt16(1),
                doc.IsDBNull(2) ? null : doc.GetDateTime(2), doc.IsDBNull(3) ? null : doc.GetGuid(3)));
        }

        return ket;
    }

    /// <summary>Gieo một hoá đơn rồi đối chiếu ⇒ ba dòng lệch mở đã commit (số dòng, doanh thu, số chứng từ).</summary>
    private async Task<DateOnly> NgayDaLechAsync()
    {
        var ngay = NgayMoi();
        await GieoHoaDonAsync(ngay);

        var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay));
        Assert.Equal((3, 3, 0), (kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));

        Assert.Equal([(short)0, (short)1, (short)2], (await LechAsync(ngay)).Select(x => x.Loai));
        await KiemMoCaAsync(ngay, 3);
        return ngay;
    }

    private async Task KiemMoCaAsync(DateOnly ngay, int soDong)
    {
        var lech = await LechAsync(ngay);
        Assert.Equal(soDong, lech.Count);
        Assert.All(lech, x => Assert.Null(x.DongLuc));
    }

    /// <summary>Mọi dòng đã đóng tự động: có giờ, `ResolvedBy` trống.</summary>
    private async Task KiemDongTuDongCaAsync(DateOnly ngay, int soDong)
    {
        var lech = await LechAsync(ngay);
        Assert.Equal(soDong, lech.Count);
        Assert.All(lech, x => Assert.NotNull(x.DongLuc));
        Assert.All(lech, x => Assert.Null(x.DongBoi));
    }

    /// <summary>
    /// Rebuild đúng đường người vận hành đi: xếp hàng rồi cho worker thật xử lý. Gọi thẳng `TongHopBaoCaoService` sẽ không thấy việc
    /// đóng dòng nếu ai đó thêm nó vào worker.
    /// </summary>
    private async Task RebuildQuaWorkerAsync(DateOnly ngay)
    {
        var run = await RiengAsync(sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(
            new StartRebuildInput
            {
                FromDate = ngay, ToDate = ngay, Projection = RepProjection.BanHang, Reason = "Rebuild qua worker cho TC-96"
            }));
        Assert.False(run.AlreadyRequested);

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var cuoi = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(run.Id));
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (cuoi.Status, cuoi.LastErrorCode));
    }

    // ═════════════════════════ TC-95 (= REP-001 TC-27) ═════════════════════════

    [Fact]
    public async Task TC95_lech_chi_thay_TRONG_lan_chot_ky__van_nem_0014__giao_dich_lui_het__tong_hop_lai_thi_chot_duoc()
    {
        var ngay = NgayMoi();
        await GieoHoaDonAsync(ngay);
        Assert.Equal(0, await DemLechAsync(ngay));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => RiengAsync(sp => ChotAsync(sp, ngay)));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal((0L, 0L), (await DemKyAsync(ngay), await DemLechAsync(ngay)));

        await TrongUowAsync(sp => RebuildAsync(sp, ngay));
        Assert.Equal(RepPeriodStatus.DaChot, (await RiengAsync(sp => ChotAsync(sp, ngay))).Status);
        Assert.Equal(0, await DemLechAsync(ngay));
    }

    // ═════════════════════════ TC-96 (= REP-001 TC-28) ═════════════════════════

    [Fact]
    public async Task TC96_i_lech_roi_tong_hop_lai_roi_chot_ky_ngay__DaChot__dong_tu_dong_va_khong_ghi_nguoi()
    {
        var ngay = await NgayDaLechAsync();
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        var ky = await RiengAsync(sp => ChotAsync(sp, ngay));

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        await KiemDongTuDongCaAsync(ngay, 3);
    }

    [Fact]
    public async Task TC96_ii_tong_hop_lai_KHONG_tu_dong_dong__doi_chieu_moi_dong_va_tra_dung_so_dong()
    {
        var ngay = await NgayDaLechAsync();

        await RebuildQuaWorkerAsync(ngay);
        await KiemMoCaAsync(ngay, 3);

        var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay));

        Assert.Equal((0, 0, 3), (kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));
        await KiemDongTuDongCaAsync(ngay, 3);
    }

    [Fact]
    public async Task TC96_iii_van_lech__giu_mo_dung_dong_cu__0_dong_moi()
    {
        var ngay = await NgayDaLechAsync();
        var truoc = await LechAsync(ngay);

        var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay));

        Assert.Equal((3, 0, 0), (kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));
        Assert.Equal(truoc, await LechAsync(ngay));
    }

    [Fact]
    public async Task TC96_iv_dong_TonKho_ngay_cu__khong_so_duoc_thi_VAN_MO__va_van_chan_chot_ky()
    {
        var ngay = NgayMoi();
        await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepConsistencyCheck, Guid>>().InsertAsync(
            RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), ngay, RepProjection.TonKho, RepMismatchKind.AnhTonKho, $"ton-kho:{ngay:yyyy-MM-dd}", 2m, 1m, DateTime.UtcNow),
            autoSave: true));

        var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay, RepProjection.TonKho));

        Assert.Equal((0, 0, 0), (kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));
        await KiemMoCaAsync(ngay, 1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => RiengAsync(sp => ChotAsync(sp, ngay)));
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        await KiemMoCaAsync(ngay, 1);
    }

    [Fact]
    public async Task TC96_v_doi_chieu_khop_hai_lan__gio_dong_khong_doi()
    {
        var ngay = await NgayDaLechAsync();
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));
        await RiengAsync(sp => DoiChieuAsync(sp, ngay));
        var lan1 = await LechAsync(ngay);

        var kq = await RiengAsync(sp => DoiChieuAsync(sp, ngay));

        Assert.Equal(0, kq.SoDongDaDong);
        await KiemDongTuDongCaAsync(ngay, 3);
        Assert.Equal(lan1, await LechAsync(ngay));
    }

    [Fact]
    public async Task TC96_vi_doi_chieu_chua_commit__chot_ky_cho_roi_thay_dong_vua_ghi__0014_va_khong_trung_dong_mo()
    {
        var ngay = NgayMoi();
        await GieoHoaDonAsync(ngay);

        await using var doiChieu = await MoAsync(sp => DoiChieuAsync(sp, ngay));
        var chot = RiengAsync(sp => ChotAsync(sp, ngay));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianDoiChieu, chot), "Chốt kỳ không chờ lượt đối chiếu còn mở.");
        await doiChieu.CommitAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => chot);   // 23505 thì mã khác
        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal(0, await DemKyAsync(ngay));
        await KiemMoCaAsync(ngay, 3);
    }

    [Fact]
    public async Task TC96_vi_chieu_nguoc__chot_ky_chua_commit__doi_chieu_cho_roi_khong_dong_lai()
    {
        var ngay = await NgayDaLechAsync();
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        await using var chot = await MoAsync(sp => ChotAsync(sp, ngay));
        var doiChieu = RiengAsync(sp => DoiChieuAsync(sp, ngay));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianDoiChieu, doiChieu), "Đối chiếu không chờ lượt chốt kỳ còn mở.");
        await chot.CommitAsync();

        var kq = await doiChieu;
        Assert.Equal((0, 0, 0), (kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong));
        Assert.Equal(RepPeriodStatus.DaChot, (await chot.DaLam).Status);
        await KiemDongTuDongCaAsync(ngay, 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC96_vi_doi_chieu_giu_qua_2s__ben_sau_nhan_Lock_0001_va_khong_de_lai_gi(bool benSauLaChotKy)
    {
        var ngay = NgayMoi();
        await GieoHoaDonAsync(ngay);

        await using var giu = await MoAsync(async sp =>
        {
            await sp.GetRequiredService<ICongKyChot>().GiuDeDoiChieuAsync();
            return true;
        });

        var loi = await Assert.ThrowsAsync<BusinessException>(() => benSauLaChotKy
            ? RiengAsync(sp => ChotAsync(sp, ngay))
            : RiengAsync(sp => DoiChieuAsync(sp, ngay)));

        Assert.Equal((LockErrorCodes.KhongGianhDuocKhoa, KhoaDoiChieu), (loi.Code, loi.Data["khoa"]));
        Assert.Equal((0L, 0L), (await DemKyAsync(ngay), await DemLechAsync(ngay)));
    }

    /// <summary>Có người ghi dòng lệch NGOÀI hai đường gọi (không giữ khoá): `23505` lúc lưu phải ra `Lock:0001`, không phải `Db:0001`/`500`.</summary>
    [Fact]
    public async Task TC96_vi_dong_trung_ghi_ngoai_khoa__23505_ra_Lock_0001__chi_con_dong_cua_ben_kia()
    {
        var ngay = NgayMoi();
        await GieoHoaDonAsync(ngay);

        await using var ketNoi = await ha.Nguon.OpenConnectionAsync();
        await using var giaoDich = await ketNoi.BeginTransactionAsync();
        await using var chen = ketNoi.CreateCommand();
        chen.Transaction = giaoDich;
        chen.CommandText =
            """
            insert into "RepConsistencyChecks"
                ("Id", "FactDate", "Projection", "MismatchKind", "FactKey", "ExpectedValue", "ActualValue", "Delta",
                 "AutoCorrected", "DetectedAtUtc", "CreationTime")
            values ($1, $2, 0, 0, $3, 1, 0, -1, false, now(), now())
            """;
        chen.Parameters.AddWithValue(Guid.NewGuid());
        chen.Parameters.AddWithValue(ngay);
        chen.Parameters.AddWithValue($"ban-hang:{ngay:yyyy-MM-dd}");
        Assert.Equal(1, await chen.ExecuteNonQueryAsync());

        var doiChieu = RiengAsync(sp => DoiChieuAsync(sp, ngay));
        Assert.True(await DangChoGiaoDichAsync(ketNoi.ProcessID, doiChieu), "Đối chiếu không chờ ở unique của dòng lệch mở.");
        await giaoDich.CommitAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => doiChieu);
        Assert.Equal((LockErrorCodes.KhongGianhDuocKhoa, KhoaDoiChieu), (loi.Code, loi.Data["khoa"]));
        await KiemMoCaAsync(ngay, 1);
    }

    /// <summary>Chờ tới khi có phiên bị chính phiên <paramref name="pidGiu"/> chặn.</summary>
    private async Task<bool> DangChoGiaoDichAsync(int pidGiu, Task viec)
    {
        for (var dh = Stopwatch.StartNew(); dh.Elapsed < TimeSpan.FromSeconds(20) && !viec.IsCompleted;)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                "select count(*) from pg_stat_activity where $1 = any(pg_blocking_pids(pid))");
            cmd.Parameters.AddWithValue(pidGiu);

            if ((long)(await cmd.ExecuteScalarAsync())! > 0)
            {
                return true;
            }

            await Task.Delay(15);
        }

        return false;
    }
}

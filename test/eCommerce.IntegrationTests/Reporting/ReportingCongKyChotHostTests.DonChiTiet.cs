using System.Diagnostics.Metrics;
using eCommerce.Kernel.Observability;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `10`, TC-34 theo `D-765` ⑥ (`D-182`): job chỉ ĐẾM dòng quá hạn, không xoá gì. Service và worker lấy từ Host,
/// câu đếm chạy trên PostgreSQL thật; mỗi giá trị Setting một tenant mới để không vướng cache Setting.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private async Task<Guid> TenantLuuAsync(string? soThang)
    {
        var tenant = Guid.NewGuid();

        if (soThang is not null)
        {
            await SuaAsync(
                """
                insert into "AbpSettings" ("Id","Name","Value","ProviderName","ProviderKey")
                values (gen_random_uuid(), 'Reporting.DetailRetentionMonths', $1, 'T', $2)
                """, soThang, tenant.ToString());
        }

        return tenant;
    }

    private Task<IReadOnlyList<KetQuaDonChiTiet>> DonChiTietAsync(Guid tenant)
        => TrongUowAsync(sp => sp.GetRequiredService<DonChiTietNgayService>().ChayAsync(), tenant);

    /// <summary>Ba bảng của `REP-003` mà job được phép đọc hoặc không được đụng.</summary>
    private async Task<(long Anh, long OKenh, long VongQuay)> DemChiTietAsync(Guid tenant)
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """
            select (select count(*) from "RptInventoryDailySnapshots" where "TenantId" = $1),
                   (select count(*) from "RptChannelDailyPerformance" where "TenantId" = $1),
                   (select count(*) from "RptInventoryTurnover" where "TenantId" = $1)
            """);
        cmd.Parameters.AddWithValue(tenant);
        await using var doc = await cmd.ExecuteReaderAsync();
        Assert.True(await doc.ReadAsync());
        return (doc.GetInt64(0), doc.GetInt64(1), doc.GetInt64(2));
    }

    /// <summary>
    /// Ảnh tồn: 3 dòng trước mốc (ở 2 ngày), 1 đúng mốc, 1 sau mốc. Ô kênh: 2 trước (2 ngày), 1 đúng, 1 sau. Một dòng vòng quay
    /// cũ hơn mốc nhiều.
    /// </summary>
    private async Task GieoQuanhMocAsync(Guid tenant, DateOnly moc)
    {
        var kho = Guid.NewGuid();
        await GieoAnhAsync(tenant, moc.AddDays(-40), "A", kho);
        await GieoAnhAsync(tenant, moc.AddDays(-1), "A", kho);
        await GieoAnhAsync(tenant, moc.AddDays(-1), "B", kho);
        await GieoAnhAsync(tenant, moc, "A", kho);
        await GieoAnhAsync(tenant, moc.AddDays(1), "A", kho);
        await GieoOAsync(tenant, OKenh(tenant, moc.AddDays(-40)), OKenh(tenant, moc.AddDays(-1)), OKenh(tenant, moc), OKenh(tenant, moc.AddDays(1)));
        var ky = new KyVongQuay(LoaiKyVongQuay.Thang, new(2020, 1, 1), new(2020, 1, 31));
        await GieoVongAsync(tenant, Dong(tenant, "CU", MovementClass.Fast, ngayTon: 5, ky: ky));
    }

    /// <summary>Mọi số đo của bộ đếm lỗi phép chiếu trong lúc <paramref name="viec"/> chạy.</summary>
    private async Task<List<(string? PhepChieu, string? LyDo, long GiaTri)>> DoMetricAsync(Func<Task> viec)
    {
        var metric = ha.Di.GetRequiredService<eCommerceMetrics>().ReportingProjectionFailed;
        var ket = new List<(string?, string?, long)>();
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
            lock (ket)
            {
                ket.Add((nhan.GetValueOrDefault("projection"), nhan.GetValueOrDefault("reason"), giaTri));
            }
        });
        nghe.Start();

        await viec();

        return ket;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public async Task TC34_i_Setting_0_hoac_chua_dat__khong_dem__khong_metric__khong_xoa(string? soThang)
    {
        var tenant = await TenantLuuAsync(soThang);
        await GieoQuanhMocAsync(tenant, (await HomNayAsync()).AddMonths(-1));
        IReadOnlyList<KetQuaDonChiTiet>? ketQua = null;

        var metric = await DoMetricAsync(async () => ketQua = await DonChiTietAsync(tenant));

        Assert.Empty(ketQua!);
        Assert.Empty(metric);
        Assert.Equal((5L, 4L, 1L), await DemChiTietAsync(tenant));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("hai-muoi-bon")]
    public async Task TC34_ii_Setting_am_hoac_chu__NEM__khong_metric__khong_xoa(string soThang)
    {
        var tenant = await TenantLuuAsync(soThang);
        await GieoQuanhMocAsync(tenant, (await HomNayAsync()).AddMonths(-1));

        var metric = await DoMetricAsync(
            async () => await Assert.ThrowsAsync<InvalidOperationException>(() => DonChiTietAsync(tenant)));

        Assert.Empty(metric);
        Assert.Equal((5L, 4L, 1L), await DemChiTietAsync(tenant));
    }

    [Fact]
    public async Task TC34_iii_iv_N_1_thang__chi_dem_dong_truoc_moc__dung_moc_khong_tinh__khong_xoa__metric_retention_dry_run()
    {
        var tenant = await TenantLuuAsync("1");
        var moc = (await HomNayAsync()).AddMonths(-1);
        await GieoQuanhMocAsync(tenant, moc);
        // Dòng quá hạn của tenant khác không được lọt vào số đếm.
        await GieoAnhAsync(Guid.NewGuid(), moc.AddDays(-2), "KHAC", Guid.NewGuid());
        IReadOnlyList<KetQuaDonChiTiet>? ketQua = null;

        var metric = await DoMetricAsync(async () => ketQua = await DonChiTietAsync(tenant));

        Assert.Equal(
            [
                new KetQuaDonChiTiet(RepProjection.TonKhoNgay, moc, 3, 2),
                new KetQuaDonChiTiet(RepProjection.HieuSuatKenh, moc, 2, 2)
            ],
            ketQua!);
        Assert.Equal(
            [
                (RepProjection.TonKhoNgay.MaChuoi(), "retention_dry_run", 3L),
                (RepProjection.HieuSuatKenh.MaChuoi(), "retention_dry_run", 2L)
            ],
            metric.Select(x => (x.PhepChieu!, x.LyDo!, x.GiaTri)));
        Assert.Equal((5L, 4L, 1L), await DemChiTietAsync(tenant));
    }

    /// <summary>
    /// Giờ lệch đưa giờ nghiệp vụ hiện tại về <paramref name="gio"/>, quay vòng 24 giờ cho nằm trong `[-9, 14]`: hiệu trần
    /// xuống dưới `-12` khi giờ UTC muộn và `NgayKinhDoanh` ném.
    /// </summary>
    private static int GioLechDeLa(int gio)
    {
        var lech = (gio - DateTime.UtcNow.Hour + 24) % 24;
        return lech > 14 ? lech - 24 : lech;
    }

    [Fact]
    public async Task TC34_worker_tu_Host__trong_khung_dem_dem_moi_tenant_mot_lan_moi_thang__ngoai_khung_khong_lam_gi()
    {
        var tenant = await TenantLuuAsync("1");
        var homNay = await HomNayAsync();
        // Worker liệt kê tenant từ đơn, hoá đơn, tồn, mốc làn; không từ read-model.
        await DonAsync(tenant, homNay.AddDays(-3));
        await GieoAnhAsync(tenant, homNay.AddMonths(-3), "A", Guid.NewGuid());
        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;
        var gioLechCu = tuyChon.GioLechUtc;

        try
        {
            // Giờ nghiệp vụ lúc này là 12:00: ngoài khung.
            tuyChon.GioLechUtc = GioLechDeLa(12);
            Assert.Empty(await DoMetricAsync(() => MotLuotWorkerAsync<ReportDetailRetentionWorker>()));

            // 02:00: trong khung `[01:00, 05:00)`.
            tuyChon.GioLechUtc = GioLechDeLa(2);
            var lanMot = await DoMetricAsync(() => MotLuotWorkerAsync<ReportDetailRetentionWorker>());
            var lanHai = await DoMetricAsync(() => MotLuotWorkerAsync<ReportDetailRetentionWorker>());

            Assert.Equal([(RepProjection.TonKhoNgay.MaChuoi(), "retention_dry_run", 1L)], lanMot.Select(x => (x.PhepChieu!, x.LyDo!, x.GiaTri)));
            Assert.Empty(lanHai);
        }
        finally
        {
            tuyChon.GioLechUtc = gioLechCu;
        }

        Assert.Equal((1L, 0L, 0L), await DemChiTietAsync(tenant));
    }
}

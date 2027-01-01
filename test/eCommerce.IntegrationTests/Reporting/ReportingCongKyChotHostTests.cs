using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using eCommerce.Inventory;
using eCommerce.Kernel.Locking;
using eCommerce.Orders;
using eCommerce.Pricing;
using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` (`WP-32` lát 2b) — cổng kỳ chốt <see cref="ICongKyChot"/> và DI của cổng giá vốn, trên Host thật trong tiến trình +
/// PostgreSQL 17 + Redis 7. Ca đua dùng hai giao dịch thật: chỉ kết luận "đang chờ" khi thấy khoá chưa cấp trong `pg_locks`,
/// không dựa vào thời gian ngủ. Mỗi ca dùng ngày riêng vì Host dùng chung DB.
/// </summary>
[Collection("loyalty-host")]
public partial class ReportingCongKyChotHostTests(LoyaltyHostFixture ha)
{
    private const string LyDoChot = "Chốt kỳ kiểm thử lát 2b";

    private static int _soNgay;

    public enum DuongGhi { Rebuild, TongHop, AnhTonKho }

    // ═════════════════════════ hạ tầng ═════════════════════════

    /// <summary>
    /// Ngày quá khứ chưa ca nào dùng, KHÔNG phải ngày cuối kỳ vòng quay: chốt đúng ngày cuối kỳ mà ca không tính vòng quay thì
    /// `0014` (`D-723` (3)), và ngày một ca nhận được đổi theo thứ tự chạy. Ca cần ngày cuối kỳ dùng ngày cố định.
    /// </summary>
    private static DateOnly NgayMoi()
    {
        DateOnly ngay;

        do
        {
            ngay = new DateOnly(2024, 1, 10).AddDays(3 * Interlocked.Increment(ref _soNgay));
        }
        while (KyVongQuay.KetThucTai(ngay).Count > 0);

        return ngay;
    }

    /// <summary>Chạy trong luồng riêng (UoW/tenant/principal là `AsyncLocal`), dưới danh nghĩa `admin` của host.</summary>
    private Task<T> RiengAsync<T>(Func<IServiceProvider, Task<T>> viec) => Task.Run(async () =>
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """select "Id" from "AbpUsers" where "NormalizedUserName" = 'ADMIN' and "TenantId" is null""");
        var adminId = (Guid)(await cmd.ExecuteScalarAsync())!;

        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var admin = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(AbpClaimTypes.UserId, adminId.ToString()),
                new Claim(AbpClaimTypes.UserName, "admin"),
                new Claim(AbpClaimTypes.Role, "admin")
            ],
            "rep002-2b"));

        using (sp.GetRequiredService<ICurrentPrincipalAccessor>().Change(admin))
        {
            return await viec(sp);
        }
    });

    private Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, Guid? tenant = null, bool transactional = true)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: transactional);
            var kq = await viec(sp);
            await uow.CompleteAsync();
            return kq;
        });

    /// <summary>Một giao dịch đã làm xong việc nhưng CHƯA commit; <see cref="CommitAsync"/> mới cho commit.</summary>
    private sealed class GiaoDichMo<T>(Task<T> daLam, TaskCompletionSource choCommit, Task xong) : IAsyncDisposable
    {
        public Task<T> DaLam => daLam;

        public async Task CommitAsync()
        {
            choCommit.TrySetResult();
            await xong;
        }

        public async ValueTask DisposeAsync()
        {
            choCommit.TrySetResult();
            await Task.WhenAny(xong);
        }
    }

    private async Task<GiaoDichMo<T>> MoAsync<T>(Func<IServiceProvider, Task<T>> viec, Guid? tenant = null)
    {
        var daLam = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var choCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var xong = TrongUowAsync(async sp =>
        {
            try
            {
                daLam.SetResult(await viec(sp));
            }
            catch (Exception ex)
            {
                daLam.SetException(ex);
                throw;
            }

            await choCommit.Task;
            return true;
        }, tenant);

        await daLam.Task;
        return new GiaoDichMo<T>(daLam.Task, choCommit, xong);
    }

    /// <summary>Chờ tới khi có đúng một phiên xếp hàng ở không gian khoá này; <paramref name="viec"/> xong trước thì trả `false`.</summary>
    private async Task<bool> DangChoKhoaAsync(int khongGian, Task viec)
    {
        for (var dh = Stopwatch.StartNew(); dh.Elapsed < TimeSpan.FromSeconds(20) && !viec.IsCompleted;)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                """
                select count(*) from pg_locks
                where locktype = 'advisory' and not granted and classid::bigint = $1
                  and database = (select oid from pg_database where datname = current_database())
                """);
            cmd.Parameters.AddWithValue((long)khongGian);

            if ((long)(await cmd.ExecuteScalarAsync())! == 1)
            {
                return true;
            }

            await Task.Delay(15);
        }

        return false;
    }

    private async Task<long> DemAsync(string sql, DateOnly ngay)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        cmd.Parameters.AddWithValue(ngay);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private Task<long> DemKyAsync(DateOnly ngay)
        => DemAsync("""select count(*) from "RepPeriodCloses" where "FromDate" = $1""", ngay);

    private Task<long> DemLechAsync(DateOnly ngay)
        => DemAsync("""select count(*) from "RepConsistencyChecks" where "FactDate" = $1""", ngay);

    /// <summary>Đơn <paramref name="soDong"/> dòng × 100.000, tạo lúc 10:00 giờ VN của ngày; cờ mốc giao bật thì giao và đối soát cùng lúc đó.</summary>
    private async Task<Guid> GieoDonAsync(DateOnly ngay, int soDong = 1)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var don = new Order(id, "R2B-" + id.ToString("N")[..16], "web");

            for (var i = 0; i < soDong; i++)
            {
                don.AddLine(Guid.NewGuid(), $"R2B-{i}", 1, 100_000m);
            }

            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don, autoSave: true);
            return true;
        });

        await using var cmd = ha.Nguon.CreateCommand("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        await GiaoNeuCoBatAsync(null, id, ngay);
        return id;
    }

    /// <summary>Rebuild doanh thu rồi dựng ô kênh: chốt kỳ đối chiếu cả hai (`REP-003-arch` §9.1 lát 7b).</summary>
    private static async Task<int> RebuildAsync(IServiceProvider sp, DateOnly ngay)
    {
        var soDong = await sp.GetRequiredService<TongHopBaoCaoService>().ChayKhoangAsync(ngay);
        // Bộ ghi ô đọc fact từ CSDL: đẩy fact vừa dựng xuống trước, như hai lượt riêng ở bản thật.
        await sp.GetRequiredService<IUnitOfWorkManager>().Current!.SaveChangesAsync();
        await GhiOKenhAsync(sp, ngay);
        return soDong;
    }

    private static async Task<long> GhiOKenhAsync(IServiceProvider sp, DateOnly ngay)
        => await sp.GetServices<IBoGhiO>().Single(x => x.Projection == RepProjection.HieuSuatKenh).GhiNgayAsync(
            ngay, await sp.GetRequiredService<ICongKyChot>().DocKyDaChotAsync(), Guid.NewGuid(), default);

    private static async Task<int> GhiAsync(IServiceProvider sp, DuongGhi duong, DateOnly ngay)
    {
        var tongHop = sp.GetRequiredService<TongHopBaoCaoService>();

        return duong switch
        {
            DuongGhi.Rebuild => await tongHop.ChayKhoangAsync(ngay),
            DuongGhi.TongHop => (await tongHop.ChayAsync(ngay, ngay, ghiAnhTonKho: false)).SoDongSuKien,
            _ => await tongHop.ChupTonKhoAsync(ngay)
        };
    }

    private static Task<KyChotDto> ChotAsync(IServiceProvider sp, DateOnly ngay)
        => sp.GetRequiredService<IReportAdminAppService>().ClosePeriodAsync(
            new ClosePeriodInput { FromDate = ngay, ToDate = ngay, Reason = LyDoChot });

    private static Task<KyChotDto> MoLaiAsync(IServiceProvider sp, Guid kyId, string lyDo)
        => sp.GetRequiredService<IReportAdminAppService>().ReopenPeriodAsync(
            new ReopenPeriodInput { PeriodId = kyId, Reason = lyDo });

    /// <summary>Ảnh read-model của ngày: hash như chốt kỳ, id các fact, Σ hai tầng.</summary>
    private Task<(string Hash, List<Guid> FactId, List<Guid> DongNguon, decimal TongFact, decimal TongAgg)> AnhAsync(DateOnly ngay)
        => TrongUowAsync(async sp =>
        {
            var fact = await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetListAsync(x => x.BusinessDate == ngay);
            var agg = await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().GetListAsync(x => x.BusinessDate == ngay);

            var hash = BamKyChot.Bam(
                agg.Select(x => new DongKy(x.BusinessDate, x.Nguon, x.DocumentCount, x.LineCount, x.Quantity, x.Revenue)), fact.Count);

            return (hash, fact.Select(x => x.Id).Order().ToList(), fact.Select(x => x.SourceLineId).ToList(),
                fact.Sum(x => x.LineAmount), agg.Sum(x => x.Revenue));
        });

    // ═════════════════════════ TC-85 / D-688 ═════════════════════════

    [Theory]
    [InlineData(typeof(ICostPriceLookup))]
    [InlineData(typeof(ICostFeedLookup))]
    [InlineData(typeof(ICongKyChot))]
    [InlineData(typeof(TongHopBaoCaoService))]
    [InlineData(typeof(IKhoaBaoCao))]
    [InlineData(typeof(KhungLuotChay))]
    [InlineData(typeof(ICongGhiAnhTon))]
    [InlineData(typeof(ICongDocAnhTon))]
    [InlineData(typeof(ICongDauVan))]
    public void TC85_Host_that_resolve_duoc_cong(Type cong)
    {
        using var scope = ha.Di.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService(cong));
    }

    // ═════════════════════════ TC-80 — chốt kỳ ↔ lượt ghi ═════════════════════════

    [Fact]
    public async Task TC80_chot_ky_CHO_luot_ghi_dang_mo_commit_roi_moi_bam()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);

        await using var ghi = await MoAsync(sp => RebuildAsync(sp, ngay));
        var chot = RiengAsync(sp => ChotAsync(sp, ngay));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, chot), "Chốt kỳ không chờ lượt ghi còn mở.");
        await ghi.CommitAsync();

        // `D-755` (2), `D-768` (1): số vừa commit chưa được so nên lượt này không chốt, không ghi gì.
        var doi = await Assert.ThrowsAsync<BusinessException>(() => chot);
        Assert.Contains("vừa đổi sau khi đối chiếu", LyDoBamLai(doi));
        Assert.Equal((0L, 0L), (await DemKyAsync(ngay), await DemLechAsync(ngay)));
        var ky = await RiengAsync(sp => ChotAsync(sp, ngay));

        var anh = await AnhAsync(ngay);
        Assert.Equal(100_000m, anh.TongAgg);
        Assert.Equal((RepPeriodStatus.DaChot, anh.Hash), (ky.Status, ky.SnapshotHash));
        Assert.Equal(0, await DemLechAsync(ngay));   // đối chiếu cũng thấy bản đã commit
    }

    [Fact]
    public async Task TC80_luot_ghi_giu_qua_2s_thi_chot_ky_nhan_Lock_0001_va_khong_de_lai_ky()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);

        await using (var ghi = await MoAsync(sp => RebuildAsync(sp, ngay)))
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => RiengAsync(sp => ChotAsync(sp, ngay)));

            Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, loi.Code);
            Assert.Equal("report:pg:ky-chot", loi.Data["khoa"]);
            Assert.Equal(0, await DemKyAsync(ngay));
            await ghi.CommitAsync();
        }

        Assert.Equal(RepPeriodStatus.DaChot, (await RiengAsync(sp => ChotAsync(sp, ngay))).Status);   // thử lại được
    }

    [Theory]
    [InlineData(DuongGhi.Rebuild)]
    [InlineData(DuongGhi.TongHop)]
    [InlineData(DuongGhi.AnhTonKho)]
    public async Task TC80_chieu_nguoc__chot_ky_commit_truoc_thi_luot_ghi_dang_cho_nem_0011_va_khong_ghi(DuongGhi duong)
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));
        var truoc = await AnhAsync(ngay);

        await using var chot = await MoAsync(sp => ChotAsync(sp, ngay));
        var ghi = TrongUowAsync(sp => GhiAsync(sp, duong, ngay));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, ghi), "Lượt ghi không chờ lượt chốt kỳ còn mở.");
        await chot.CommitAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ghi);
        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);

        var sau = await AnhAsync(ngay);
        Assert.Equal(truoc.FactId, sau.FactId);   // thay thế sẽ sinh id mới
        Assert.Equal((await chot.DaLam).SnapshotHash, sau.Hash);
    }

    [Fact]
    public async Task TC80_goi_cong_khi_khong_co_UoW_transactional_thi_NEM()
    {
        Func<ICongKyChot, Task>[] cacCong =
            [c => c.GiuDeGhiAsync(), c => c.GiuDeChotAsync(), c => c.GiuDeGhiDonHangAsync(), c => c.GiuDeDoiChieuAsync()];

        foreach (var goi in cacCong)
        {
            async Task<bool> Goi(IServiceProvider sp)
            {
                await goi(sp.GetRequiredService<ICongKyChot>());
                return true;
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => RiengAsync(Goi));
            await Assert.ThrowsAsync<InvalidOperationException>(() => TrongUowAsync(Goi, transactional: false));
            Assert.True(await TrongUowAsync(Goi));
        }

        // Đường ghi thật cũng không chạy được trong UoW không transactional.
        await Assert.ThrowsAsync<InvalidOperationException>(() => TrongUowAsync(sp => RebuildAsync(sp, NgayMoi()), transactional: false));
    }

    // ═════════════════════════ TC-81 — rebuild ↔ job ═════════════════════════

    [Theory]
    [InlineData(DuongGhi.TongHop)]
    [InlineData(DuongGhi.Rebuild)]
    public async Task TC81_rebuild_song_song_voi_luot_ghi_khac__ben_sau_cho__moi_dong_nguon_mot_fact(DuongGhi benSau)
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay, soDong: 3);

        await using var dau = await MoAsync(sp => RebuildAsync(sp, ngay));
        var sau = TrongUowAsync(sp => GhiAsync(sp, benSau, ngay));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianGhiDonHang, sau), "Bên sau không chờ bên trước commit.");
        await dau.CommitAsync();

        // 23505 thì ném ở đây. Bên sau thấy ô giống hệt bản bên trước vừa commit: rebuild trả số dòng ĐÃ GHI LẠI (0), `/aggregate` trả
        // số dòng đã TÍNH (3).
        Assert.Equal((3, benSau == DuongGhi.TongHop ? 3 : 0), (await dau.DaLam, await sau));

        var anh = await AnhAsync(ngay);
        Assert.Equal(3, anh.DongNguon.Count);
        Assert.Equal(3, anh.DongNguon.Distinct().Count());
        Assert.Equal((300_000m, 300_000m), (anh.TongFact, anh.TongAgg));
    }

    // ═════════════════════════ Mở kỳ đọc lại dưới khoá ═════════════════════════

    [Fact]
    public async Task Mo_ky__luot_den_sau_doc_lai_duoi_khoa__nem_0015_va_giu_dau_vet_cua_luot_truoc()
    {
        const string lyDoTruoc = "Lượt mở kỳ thứ nhất, lý do đủ dài";
        var ngay = NgayMoi();
        var ky = await RiengAsync(sp => ChotAsync(sp, ngay));

        await using var truoc = await MoAsync(sp => MoLaiAsync(sp, ky.Id, lyDoTruoc));
        var sau = RiengAsync(sp => MoLaiAsync(sp, ky.Id, "Lượt mở kỳ thứ hai, lý do đủ dài"));

        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianKyChot, sau), "Lượt mở kỳ sau không chờ lượt trước.");
        await truoc.CommitAsync();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => sau);
        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);

        var cuoi = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().GetAsync(ky.Id));
        Assert.Equal((RepPeriodStatus.DaMoLai, lyDoTruoc), (cuoi.Status, cuoi.ReopenReason));
    }

    // ═════════════════════════ Hạn chờ và phạm vi khoá ═════════════════════════

    /// <summary>Hạn lệnh của chuỗi kết nối (1 s) ngắn hơn hạn khoá (2 s): client không được huỷ trước, lỗi vẫn phải là `Lock:0001`.</summary>
    [Fact]
    public async Task Han_lenh_cua_chuoi_ket_noi_ngan_hon_han_khoa__van_ra_Lock_0001()
    {
        var ketNoi = ha.Di.GetRequiredService<IOptionsMonitor<AbpDbConnectionOptions>>().CurrentValue.ConnectionStrings;
        var goc = ketNoi.Default;

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync());
        var hanCuaKetNoi = 0;
        var dongHo = new Stopwatch();

        try
        {
            ketNoi.Default = new NpgsqlConnectionStringBuilder(goc) { CommandTimeout = 1 }.ConnectionString;

            var loi = await Record.ExceptionAsync(() => TrongUowAsync(async sp =>
            {
                var db = await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().GetDbContextAsync();
                hanCuaKetNoi = db.Database.GetDbConnection().CreateCommand().CommandTimeout;

                dongHo.Start();
                await sp.GetRequiredService<ICongKyChot>().GiuDeChotAsync();
                return true;
            }));

            Assert.Equal(1, hanCuaKetNoi);   // chuỗi kết nối thử thật sự có hiệu lực
            Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, Assert.IsType<BusinessException>(loi).Code);
            Assert.InRange(dongHo.Elapsed.TotalSeconds, 1.9, 8);
        }
        finally
        {
            ketNoi.Default = goc;
        }
    }

    /// <summary>§4.2: `55P03` ra `Lock:0001` ở cả hai khoá của đường ghi, không chỉ ở khoá chốt kỳ.</summary>
    [Theory]
    [InlineData(true, "report:pg:ky-chot")]
    [InlineData(false, "report:pg:ghi-don-hang")]
    public async Task Luot_ghi_qua_han_cho_khoa__nem_Lock_0001_va_khong_ghi(bool benGiuLaChotKy, string tenKhoa)
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;
        var goc = tuyChon.ChoKhoaGhiGiay;

        await using var giu = await MoAsync(async sp =>
        {
            var cong = sp.GetRequiredService<ICongKyChot>();
            await (benGiuLaChotKy ? cong.GiuDeChotAsync() : cong.GiuDeGhiDonHangAsync());
            return true;
        });

        try
        {
            tuyChon.ChoKhoaGhiGiay = 1;

            var loi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(sp => RebuildAsync(sp, ngay)));

            Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, loi.Code);
            Assert.Equal(tenKhoa, loi.Data["khoa"]);
        }
        finally
        {
            tuyChon.ChoKhoaGhiGiay = goc;
        }

        Assert.Empty((await AnhAsync(ngay)).FactId);
    }

    /// <summary>`lock_timeout = 0` là chờ vô hạn ⇒ cấu hình `&lt;= 0` phải rơi về mặc định 2 s.</summary>
    [Fact]
    public async Task Han_cho_chot_ky_cau_hinh_0__dung_mac_dinh_2_giay_chu_khong_cho_vo_han()
    {
        var tuyChon = ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;
        var goc = tuyChon.ChoKhoaChotGiay;

        await using var ghi = await MoAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync());

        try
        {
            tuyChon.ChoKhoaChotGiay = 0;
            var dongHo = Stopwatch.StartNew();

            var loi = await Record.ExceptionAsync(() => TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<ICongKyChot>().GiuDeChotAsync();
                return true;
            }));

            Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, Assert.IsType<BusinessException>(loi).Code);
            Assert.InRange(dongHo.Elapsed.TotalSeconds, 1.9, 8);
        }
        finally
        {
            tuyChon.ChoKhoaChotGiay = goc;
        }
    }

    [Fact]
    public async Task Khoa_theo_tenant__luot_ghi_khong_chan_nhau__lock_timeout_tra_ve_mac_dinh()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        static async Task<string> HanKhoaAsync(IServiceProvider sp)
        {
            var db = await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().GetDbContextAsync();
            return await db.Database.SqlQueryRaw<string>("""select current_setting('lock_timeout') as "Value" """).SingleAsync();
        }

        await using var ghiA = await MoAsync(async sp =>
        {
            await sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync();
            return await HanKhoaAsync(sp);
        }, a);

        Assert.Equal("0", await ghiA.DaLam);

        // Lượt ghi khác của chính tenant A: shared không chặn shared. Tenant B và host chốt kỳ được ngay.
        await TrongUowAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), a);

        foreach (var tenant in new Guid?[] { b, null })
        {
            await TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<ICongKyChot>().GiuDeChotAsync();
                return true;
            }, tenant);
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ICongKyChot>().GiuDeChotAsync();
            return true;
        }, a));

        Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, loi.Code);
    }

    [Fact]
    public async Task GiuDeGhi_chi_tra_ky_DaChot_cua_tenant_hien_tai()
    {
        var ngay = NgayMoi();
        var ky = await RiengAsync(sp => ChotAsync(sp, ngay));
        var ngayMo = NgayMoi();
        var kyMo = await RiengAsync(sp => ChotAsync(sp, ngayMo));
        await RiengAsync(sp => MoLaiAsync(sp, kyMo.Id, "Mở lại để kỳ không còn DaChot"));

        var cuaHost = await TrongUowAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync());
        var cuaTenant = await TrongUowAsync(sp => sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync(), Guid.NewGuid());

        var thay = Assert.Single(cuaHost, x => x.Id == ky.Id);
        Assert.Equal((ngay, ngay), (thay.Tu, thay.Den));
        Assert.DoesNotContain(cuaHost, x => x.Id == kyMo.Id);
        Assert.Empty(cuaTenant);
    }

    // ═════════════════════════ Hai worker thật đi qua cổng ═════════════════════════

    /// <summary>Đúng một lượt `DoWorkAsync` của worker thật (Host này không khởi chạy timer).</summary>
    private Task<bool> MotLuotWorkerAsync<TWorker>(Guid? tenant = null) where TWorker : class
        => Task.Run(async () =>
        {
            using var scope = ha.Di.CreateScope();
            var sp = scope.ServiceProvider;
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            var doWork = typeof(TWorker).GetMethod("DoWorkAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            await (Task)doWork.Invoke(sp.GetRequiredService<TWorker>(), [new PeriodicBackgroundWorkerContext(sp)])!;
            return true;
        });

    /// <summary>
    /// Phần thân một tenant của vòng lặp trong worker tổng hợp (`REP-002-arch` §5.7). Một nhịp đủ chạy MỌI tenant có dữ liệu trong
    /// DB test chung và bỏ qua tenant chưa có dữ liệu, nên ca cần "một lượt của đúng tenant này" gọi thẳng vào đây.
    /// </summary>
    private Task<bool> LuotCuaTenantAsync(Guid tenant)
        => Task.Run(async () =>
        {
            using var scope = ha.Di.CreateScope();
            var sp = scope.ServiceProvider;
            var lam = typeof(ReportingAggregationWorker).GetMethod("ChayMotTenantAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            await (Task)lam.Invoke(sp.GetRequiredService<ReportingAggregationWorker>(), [sp, (Guid?)tenant])!;
            return true;
        });

    /// <summary>Worker nuốt lỗi vào `RepRunLog`/log, nên UoW không transactional chỉ lộ ở kết quả ghi.</summary>
    [Fact]
    public async Task Worker_rebuild_mo_UoW_transactional__luot_Succeeded()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);

        var run = await RiengAsync(sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(
            new StartRebuildInput
            {
                FromDate = ngay, ToDate = ngay, Projection = RepProjection.BanHang, Reason = "Rebuild qua worker lát 2b"
            }));

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var cuoi = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(run.Id));
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (cuoi.Status, cuoi.LastErrorCode));
        Assert.Single((await AnhAsync(ngay)).FactId);
    }

    /// <summary>Tenant mới, không dữ liệu: lượt đi qua cổng thì hai mốc doanh thu được commit.</summary>
    [Fact]
    public async Task Worker_tong_hop_mo_UoW_transactional__moc_duoc_commit()
    {
        var tenant = Guid.NewGuid();

        await LuotCuaTenantAsync(tenant);

        var moc = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RptWatermark, Guid>>().GetListAsync(), tenant);
        Assert.Equal(2, moc.Count(x => x.LastAggregatedDate is not null));
    }
}

/// <summary>
/// `REP-002` lát 2b qua HTTP thật (Kestrel + OpenIddict): cổng đòi UoW transactional, nên phải chứng minh request thật có mở UoW đó
/// (không thì `POST /aggregate` thành `500`). Host này chạy cả worker.
/// </summary>
[Collection("loyalty-host")]
public partial class ReportingCongKyChotHttpTests(TraHangHttpFixture fx) : IClassFixture<TraHangHttpFixture>
{
    [Fact]
    public async Task Aggregate_chot_ky_mo_ky_qua_HTTP__200__ky_da_chot_409_0011__401_va_403_khi_thieu_quyen()
    {
        const string aggregate = "/api/v1/reports/aggregate";
        var tongHop = new { tuNgay = "2024-01-05", denNgay = "2024-01-05", ghiAnhTonKho = false };
        var admin = await fx.AdminAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await fx.AnDanh().PostAsJsonAsync(aggregate, tongHop)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await fx.NguoiDungAsync("eCommerce.Reports")).PostAsJsonAsync(aggregate, tongHop)).StatusCode);
        await GuiAsync(admin, aggregate, tongHop, HttpStatusCode.OK);

        var ky = await GuiAsync(admin, "/api/v1/reports/period-close",
            new { fromDate = "2024-01-05", toDate = "2024-01-05", reason = "Chốt kỳ qua HTTP" }, HttpStatusCode.OK);
        Assert.Contains(ReportingErrorCodes.KyDaChot, (await GuiAsync(admin, aggregate, tongHop, HttpStatusCode.Conflict)).GetRawText(), StringComparison.Ordinal);

        await GuiAsync(admin, $"/api/v1/reports/period-close/{ky.GetProperty("id").GetGuid()}/reopen",
            new { reason = "Mở lại kỳ qua HTTP để thử" }, HttpStatusCode.OK);
        await GuiAsync(admin, aggregate, tongHop, HttpStatusCode.OK);
    }

    /// <summary>TC-99 ⑥ ⑩ qua HTTP thật: cờ tắt ⇒ `409` + `0021` (thiếu map thì ABP trả `403`); bật lại ⇒ cùng request được `200`.</summary>
    [Fact]
    public async Task TC99_6_co_tat__chot_ky_qua_HTTP__409_0021__bat_lai_thi_200()
    {
        const string chotKy = "/api/v1/reports/period-close";
        var than = new { fromDate = "2024-01-09", toDate = "2024-01-09", reason = "Chốt kỳ khi cờ mốc giao tắt" };
        var admin = await fx.AdminAsync();
        var tuyChon = fx.Ha.Di.GetRequiredService<IOptions<ReportingOptions>>().Value;

        var cu = tuyChon.DonHangTheoMocGiao;

        try
        {
            tuyChon.DonHangTheoMocGiao = false;
            Assert.Contains("eCommerce:Reports:0021", (await GuiAsync(admin, chotKy, than, HttpStatusCode.Conflict)).GetRawText(), StringComparison.Ordinal);
        }
        finally
        {
            tuyChon.DonHangTheoMocGiao = cu;
        }

        await GuiAsync(admin, chotKy, than, HttpStatusCode.OK);
    }

    /// <summary>Lát 2b2: khoá đối chiếu đòi UoW transactional; JSON có thêm `soDongDaDong` (`D-696` (5)).</summary>
    [Fact]
    public async Task Doi_chieu_qua_HTTP__200_co_soDongDaDong__401_va_403_khi_thieu_quyen()
    {
        const string doiChieu = "/api/v1/reports/reconciliation";
        var than = new { fromDate = "2024-01-07", toDate = "2024-01-07", projection = 0 };

        Assert.Equal(HttpStatusCode.Unauthorized, (await fx.AnDanh().PostAsJsonAsync(doiChieu, than)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await fx.NguoiDungAsync("eCommerce.Reports")).PostAsJsonAsync(doiChieu, than)).StatusCode);

        var kq = await GuiAsync(await fx.AdminAsync(), doiChieu, than, HttpStatusCode.OK);
        Assert.Equal((1, 0, 0), (kq.GetProperty("soNgayDaSo").GetInt32(), kq.GetProperty("soDongLech").GetInt32(), kq.GetProperty("soDongDaDong").GetInt32()));
    }

    /// <summary>
    /// `REP-002` TC-53, TC-33, TC-87 và TC-86 qua HTTP thật: quyền của hai route lát 2e, `400` khi phân trang ngoài khoảng,
    /// `409` `0018`, và JSON của `data-quality` không mang trường giá vốn (TC-54).
    /// </summary>
    [Fact]
    public async Task TC53_lai_gop_va_chat_luong_du_lieu_qua_HTTP__401_403_200__400_phan_trang__409_0018()
    {
        const string khoang = "tuNgay=2024-01-11&denNgay=2024-01-11";
        const string laiGop = "/api/v1/reports/gross-margin?" + khoang;
        const string chatLuong = "/api/v1/reports/data-quality?" + khoang;
        var admin = await fx.AdminAsync();
        var chiXem = await fx.NguoiDungAsync("eCommerce.Reports");
        var chiLaiGop = await fx.NguoiDungAsync("eCommerce.Reports.GrossMargin");
        var caHai = await fx.NguoiDungAsync("eCommerce.Reports", "eCommerce.Reports.GrossMargin");

        Assert.Equal(HttpStatusCode.Unauthorized, (await fx.AnDanh().GetAsync(laiGop)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fx.AnDanh().GetAsync(chatLuong)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await chiXem.GetAsync(laiGop)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await chiXem.GetAsync(laiGop + "&sku=R2E-HTTP")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await chiLaiGop.GetAsync(laiGop)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await chiLaiGop.GetAsync(chatLuong)).StatusCode);
        await LayAsync(chiXem, chatLuong, HttpStatusCode.OK);
        await LayAsync(admin, laiGop, HttpStatusCode.OK);

        var trong = await LayAsync(caHai, laiGop, HttpStatusCode.OK);
        Assert.False(trong.GetProperty("daTongHop").GetBoolean());

        foreach (var xau in new[] { "maxResultCount=501", "maxResultCount=0", "skipCount=-1" })
        {
            await LayAsync(caHai, $"{laiGop}&{xau}", HttpStatusCode.BadRequest);
        }

        await LayAsync(caHai, laiGop + "&maxResultCount=500&skipCount=0", HttpStatusCode.OK);

        // Một hoá đơn không có giá vốn của ngày.
        var id = Guid.NewGuid();

        using (var scope = fx.Ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            var hoaDon = new eCommerce.Pos.RetailBill(id, "R2E-" + id.ToString("N")[..16], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            hoaDon.HoanTat(
                [new eCommerce.Pos.RetailBillLine(Guid.NewGuid(), id, "R2E-HTTP", 1m, 100_000m)],
                [new eCommerce.Pos.RetailBillPayment(Guid.NewGuid(), id, eCommerce.Pos.RetailPaymentMethod.Cash, 100_000m)]);
            await sp.GetRequiredService<IRepository<eCommerce.Pos.RetailBill, Guid>>().InsertAsync(hoaDon);
            await sp.GetRequiredService<IRepository<eCommerce.Pos.RetailBillLine, Guid>>().InsertManyAsync(hoaDon.Lines);
            await uow.CompleteAsync();
        }

        await using (var cmd = fx.Ha.Nguon.CreateCommand("""update "PosRetailBills" set "CreationTime" = '2024-01-11T03:00:00Z' where "Id" = $1"""))
        {
            cmd.Parameters.AddWithValue(id);
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        }

        await GuiAsync(admin, "/api/v1/reports/aggregate",
            new { tuNgay = "2024-01-11", denNgay = "2024-01-11", ghiAnhTonKho = false }, HttpStatusCode.OK);

        var kq = await LayAsync(caHai, laiGop, HttpStatusCode.OK);
        Assert.Equal(
            (true, true, 100_000m, JsonValueKind.Null, JsonValueKind.Null),
            (kq.GetProperty("daTongHop").GetBoolean(), kq.GetProperty("costMissing").GetBoolean(), kq.GetProperty("revenueNet").GetDecimal(),
                kq.GetProperty("grossProfitAmount").ValueKind, kq.GetProperty("cauNoi").ValueKind));
        Assert.Equal("R2E-HTTP", Assert.Single(kq.GetProperty("hangSku").EnumerateArray()).GetProperty("sku").GetString());
        Assert.Contains("eCommerce:Reports:0018",
            (await LayAsync(caHai, laiGop + "&batBuocCoGiaVon=true", HttpStatusCode.Conflict)).GetRawText(), StringComparison.Ordinal);

        var dem = await LayAsync(chiXem, chatLuong, HttpStatusCode.OK);
        Assert.Equal(1, dem.GetProperty("costMissingCount").GetInt32());
        Assert.Equal(
            ["channelFeeMissingCount", "costMissingCount", "settlementPendingCount", "shippingFeeMissingCount", "taxSnapshotMissingCount"],
            dem.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
    }

    /// <summary>TC-55: chạy lại `DbMigrator` sau khi một vai trò khác đã có `Reports` ⇒ chỉ `admin` có `Reports.GrossMargin`.</summary>
    [Fact]
    public async Task TC55_seed_cap_GrossMargin_cho_admin__vai_tro_co_Reports_khong_tu_co()
    {
        const string vaiTro = "qa-xem-bao-cao";

        async Task<List<string>> AiCoAsync(string quyen)
        {
            await using var cmd = fx.Ha.Nguon.CreateCommand(
                """select "ProviderName" || ':' || "ProviderKey" from "AbpPermissionGrants" where "Name" = $1 and "TenantId" is null and "ProviderName" = 'R' order by 1""");
            cmd.Parameters.AddWithValue(quyen);
            await using var doc = await cmd.ExecuteReaderAsync();
            var kq = new List<string>();

            while (await doc.ReadAsync())
            {
                kq.Add(doc.GetString(0));
            }

            return kq;
        }

        await using (var cmd = fx.Ha.Nguon.CreateCommand(
            """insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, 'eCommerce.Reports', 'R', $1)"""))
        {
            cmd.Parameters.AddWithValue(vaiTro);
            await cmd.ExecuteNonQueryAsync();
        }

        var seed = await fx.Ha.MoiTruong.ChayDbMigratorAsync(fx.Ha.Db, "Development");
        Assert.True(seed.MaThoat == 0, $"DbMigrator exit {seed.MaThoat}:\n{seed.Stderr}");

        Assert.Contains("R:" + vaiTro, await AiCoAsync("eCommerce.Reports"));
        Assert.Equal(["R:admin"], await AiCoAsync("eCommerce.Reports.GrossMargin"));
    }

    private static async Task<JsonElement> LayAsync(HttpClient client, string duong, HttpStatusCode mongDoi)
    {
        using var phanHoi = await client.GetAsync(duong);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();
        Assert.True(phanHoi.StatusCode == mongDoi, $"{duong}: HTTP {(int)phanHoi.StatusCode} {chuoi}");

        using var doc = JsonDocument.Parse(chuoi);
        return doc.RootElement.Clone();
    }

    private static async Task<JsonElement> GuiAsync(HttpClient client, string duong, object than, HttpStatusCode mongDoi)
    {
        using var phanHoi = await client.PostAsJsonAsync(duong, than);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();
        Assert.True(phanHoi.StatusCode == mongDoi, $"{duong}: HTTP {(int)phanHoi.StatusCode} {chuoi}");

        using var doc = JsonDocument.Parse(chuoi);
        return doc.RootElement.Clone();
    }
}

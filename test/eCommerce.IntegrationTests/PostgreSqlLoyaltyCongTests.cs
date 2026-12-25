using System.Reflection;
using System.Runtime.ExceptionServices;
using eCommerce.Customers;
using eCommerce.Loyalty;
using eCommerce.DbMigrator;
using eCommerce.PaymentHub.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Host thật **trong tiến trình test** + PostgreSQL 17 + Redis 7 (container riêng của `Wp53MoiTruongFixture`; KHÔNG đụng DB/Redis dev
/// cổng 5433/6380) cho cổng điểm thưởng `LOY-001` lát `2b-2`. DB sinh bằng `eCommerce.DbMigrator` thật (migration thật).
/// </summary>
public sealed class LoyaltyHostFixture : IAsyncLifetime
{
    private WebApplication? _di;
    private string? _thuMucDi;
    private NpgsqlDataSource? _nguon;

    private readonly bool _moHttp;

    public LoyaltyHostFixture()
    {
    }

    private LoyaltyHostFixture(bool moHttp) => _moHttp = moHttp;

    /// <summary>
    /// Thể hiện **riêng** (container, DB riêng) mở Kestrel thật trong tiến trình test: HTTP thật, quyền thật, mà vẫn thay được cổng
    /// hoàn tiền và gieo dữ liệu qua DI (`SAL-006` W30-2g). Host này chạy worker nên không dùng chung DB với ca đếm outbox.
    /// </summary>
    internal static LoyaltyHostFixture CoHttp() => new(moHttp: true);

    /// <summary>Địa chỉ Host đang nghe; chỉ có ở thể hiện <see cref="CoHttp"/>.</summary>
    public Uri DiaChiHttp { get; private set; } = null!;

    /// <summary>Log của Host HTTP (kèm UoW đang mở lúc ghi); chỉ gom ở thể hiện <see cref="CoHttp"/>.</summary>
    public NhatKyHost NhatKy { get; } = new();

    public Wp53MoiTruongFixture MoiTruong { get; } = new();

    /// <summary>Lệnh hoàn tiền tới cổng (`SAL-006` W30-2f). Chưa đặt kịch bản ⇒ cổng thật của Host.</summary>
    public KichBanCongHoan CongHoan { get; } = new();

    public string Db { get; private set; } = null!;

    public IServiceProvider Di => _di!.Services;

    public NpgsqlDataSource Nguon => _nguon!;

    public async Task InitializeAsync()
    {
        await MoiTruong.InitializeAsync();
        Db = await MoiTruong.TaoDbMoiAsync();

        var seed = await MoiTruong.ChayDbMigratorAsync(Db, "Development");
        Assert.True(seed.MaThoat == 0, $"DbMigrator exit {seed.MaThoat}:\n{seed.Stderr}");

        var ketNoi = MoiTruong.ChuoiKetNoi(Db);
        _nguon = NpgsqlDataSource.Create(ketNoi);

        _thuMucDi = Directory.CreateTempSubdirectory("qa-loy001-").FullName;
        Wp53MoiTruongFixture.ChepCauHinhHost(_thuMucDi, ketNoi, MoiTruong.ChuoiRedis);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = _thuMucDi,
            EnvironmentName = Environments.Development,
            // Chạy trong testhost thì MVC không tự dò ra controller (HttpApi, OpenIddict) ⇒ mượn tên ứng dụng của Host.
            ApplicationName = _moHttp ? typeof(eCommerceHttpApiHostModule).Assembly.GetName().Name : null,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ketNoi,
            ["Redis:Configuration"] = MoiTruong.ChuoiRedis,
        });
        // An toàn: mọi chuỗi kết nối phải trỏ container, không phải DB dev.
        Assert.All(builder.Configuration.GetSection("ConnectionStrings").GetChildren(), x => Assert.Equal(ketNoi, x.Value));

        if (_moHttp)
        {
            var diaChi = $"http://127.0.0.1:{CongTrong()}";
            DiaChiHttp = new Uri(diaChi);
            builder.WebHost.UseUrls(diaChi);
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = Environments.Development,      // Host đọc khoá này để bỏ kiểm `aud` ở dev
                ["AuthServer:Authority"] = diaChi,
            });
            builder.Logging.AddProvider(NhatKy);
        }

        builder.Host.UseAutofac();
        await builder.AddApplicationAsync<eCommerceHttpApiHostModule>();
        builder.Services.AddTransient<IPaymentProvider>(
            sp => new CongHoanCoKichBan(CongHoan, sp.GetRequiredService<VnPayPaymentProvider>()));
        _di = builder.Build();

        if (_moHttp)
        {
            await _di.InitializeApplicationAsync();
            await _di.StartAsync();
            NhatKy.DocUow = () => _di.Services.GetRequiredService<IUnitOfWorkManager>().Current?.Options.IsTransactional;
        }
    }

    private static int CongTrong()
    {
        using var nghe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        nghe.Start();
        return ((System.Net.IPEndPoint)nghe.LocalEndpoint).Port;
    }

    public async Task DisposeAsync()
    {
        if (_di is not null)
        {
            if (_moHttp)
            {
                await _di.StopAsync();
            }

            await _di.DisposeAsync();
        }

        if (_nguon is not null)
        {
            await _nguon.DisposeAsync();
        }

        await MoiTruong.DisposeAsync();

        if (_thuMucDi is not null)
        {
            try
            {
                Directory.Delete(_thuMucDi, recursive: true);
            }
            catch (IOException)
            {
                // dọn thư mục tạm là việc phụ
            }
        }
    }
}

[CollectionDefinition("loyalty-host", DisableParallelization = true)]
public sealed class LoyaltyHostCollection : ICollectionFixture<LoyaltyHostFixture>
{
}

/// <summary>
/// `LOY-001` lát `2b-2` — **cổng A1 trên hạ tầng THẬT** (ABP UoW + EF Core + PostgreSQL 17 + khoá phân tán Redis). Chứng minh phần
/// unit (fake) không chứng minh được: khoá **giữ tới hết UoW** (nhả sau commit/rollback), `23505` thật của unique `LoyAccounts`
/// khi tạo account lười đua nhau (UoW `requiresNew` thật), hai lượt tiêu cùng khách **tuần tự** nhờ khoá, khoá bận ⇒ `0005`.
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyCongTests(LoyaltyHostFixture ha)
{
    private const string LoiConcurrency = "eCommerce:Loyalty:0005";

    // ── tiện ích ────────────────────────────────────────────────────────────────────────────────

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, bool commit = true)
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq = await viec(sp);
        if (commit)
        {
            await uow.CompleteAsync();
        }

        return kq;
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<decimal> SoAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToDecimal(await cmd.ExecuteScalarAsync());
    }

    /// <summary>Đặt MỘT rule hiệu lực duy nhất (xoá mọi rule cũ — không có FK, và chỉ ca đang chạy cần rule).</summary>
    private async Task DatRuleAsync(decimal rate = 0.0001m, int? expiryDays = 90)
    {
        await using (var cmd = ha.Nguon.CreateCommand("""delete from "LoyProgramRules" """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-loy001", rate, 10m, 50, expiryDays, new DateOnly(2026, 1, 1)),
                autoSave: true);
            return true;
        });
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA Loy001", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    private async Task<decimal> PointsAsync(Guid khachId)
        => await TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<Customer, Guid>>().GetAsync(khachId)).Points);

    private static GhiNhanDiemBanLeInput Input(Guid khach, decimal tienHang, decimal diemSuDung = 0m)
        => new(khach, Guid.NewGuid(), tienHang, diemSuDung, 0m, "POS:QA-LOY001", DateTime.UtcNow);

    /// <summary>Các khoá `loyalty:*` đang có trong Redis của host (tiền tố `KeyPrefix` do ABP thêm nên khớp bằng `*loyalty:*`).</summary>
    private async Task<string[]> KhoaLoyaltyAsync()
    {
        var ra = await ha.MoiTruong.RedisCliAsync("--scan", "--pattern", "*loyalty:*");
        return ra.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    // ═══ 1. LUỒNG ĐẦY ĐỦ TRÊN PG + REDIS ═════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task A1_that__tao_account_luoi__tich_roi_vua_tieu_vua_tich__moi_BalanceAfter_82_5__khoa_nha_sau_commit()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();

        // Lượt 1 — khách CHƯA có account: 1.000.000 ₫ × 0,0001 = 100 điểm; khoá Account giữ tới hết UoW.
        var (kq1, khoaDangGiu1) = await TrongUowAsync(async sp =>
        {
            var kq = await sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 1_000_000m));
            return (kq, await KhoaLoyaltyAsync());
        });

        Assert.Equal(100m, kq1.DiemTich);
        Assert.Single(khoaDangGiu1, k => k.Contains($"loyalty:account:host:{khach}"));   // còn giữ TRƯỚC commit
        Assert.Empty(await KhoaLoyaltyAsync());                                         // nhả SAU commit
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach));
        Assert.Equal(100m, await PointsAsync(khach));

        // Lượt 2 — tiêu 30 + tích 12,5 (125.000 ₫): Redeem/Earn/LoyRedemption cùng BalanceAfter = 82,5 = Points đọc lại.
        var (kq2, khoaDangGiu2) = await TrongUowAsync(async sp =>
        {
            var kq = await sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 125_000m, 30m));
            return (kq, await KhoaLoyaltyAsync());
        });

        Assert.Equal(12.5m, kq2.DiemTich);
        Assert.Equal(30m, kq2.DiemSuDung);
        Assert.Single(khoaDangGiu2, k => k.Contains($"loyalty:redeem:host:{khach}"));
        Assert.DoesNotContain(khoaDangGiu2, k => k.Contains("loyalty:account:")); // account đã có ⇒ 0 khoá Account
        Assert.Empty(await KhoaLoyaltyAsync());

        Assert.Equal(82.5m, await PointsAsync(khach));
        // Bút toán: Earn(100) lượt 1 + Redeem(−30) + Earn(+12,5) lượt 2. Hai bút toán lượt 2 cùng BalanceAfter = 82,5 (số dư SAU chứng từ).
        Assert.Equal(3, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(-30m, await SoAsync("""select "AmountDelta" from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach));
        Assert.Equal(82.5m, await SoAsync("""select "BalanceAfter" from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach));
        Assert.Equal(82.5m, await SoAsync("""select "BalanceAfter" from "LoyLedgerEntries" where "Id" = $1""", kq2.EarnEntryId!.Value));
        Assert.Equal(82.5m, await SoAsync("""select "BalanceAfter" from "LoyRedemptions" where "CustomerId" = $1""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyConsumptions" where "RedemptionId" = $1""", kq2.RedemptionId!.Value));
        Assert.Equal(2, await DemAsync("""select count(*) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach));
        // Lô cũ 100 − 30 = 70; lô mới 12,5 ⇒ tổng còn 82,5 = Points (khớp đối soát).
        Assert.Equal(82.5m, await SoAsync(
            """select coalesce(sum("RemainingAmount"),0) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach));
    }

    [Fact]
    public async Task A1_that__rule_EarningRate_0_co_khach__thanh_cong_PG_khong_co_Earn_khong_co_lo_nhung_tien_tich_luy_van_vao_so_khach()
    {
        await DatRuleAsync(rate: 0m);
        var khach = await TaoKhachAsync();

        var kq = await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 500_000m)));

        Assert.Equal(new KetQuaDiemBanLe(0m, 0m, null, null), kq);
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach));
        var tichLuy = await TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<Customer, Guid>>().GetAsync(khach)).AccumulatedAmount);
        Assert.Equal(500_000m, tichLuy); // sổ khách VẪN được gọi
    }

    [Fact]
    public async Task A1_that__UoW_bo_khong_commit__khong_con_but_toan_lo_hay_diem__account_giu_lai_by_design__khoa_nha_sau_rollback()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();

        var khoaDangGiu = await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 1_000_000m));
            return await KhoaLoyaltyAsync();
        }, commit: false);

        Assert.NotEmpty(khoaDangGiu);                       // còn giữ trong UoW
        Assert.Empty(await KhoaLoyaltyAsync());             // UoW bỏ ⇒ khoá nhả (đường Disposed/Failed)
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach));
        Assert.Equal(0m, await PointsAsync(khach));
        // Account tạo trong UoW `requiresNew` ĐÃ commit độc lập (hệ quả cố ý — đăng ký không mang tiền/điểm).
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach));
    }

    // ═══ 2. 23505 THẬT — tạo account lười đua nhau (UoW requiresNew thật) ═════════════════════════════════════

    [Fact]
    public async Task Resolver_that__N_luong_cung_tao_account_cho_1_khach__23505_that__tat_ca_nhan_ve_CUNG_account__DB_dung_1_dong()
    {
        const int n = 6;
        var khach = Guid.NewGuid();
        var denRao = new ChoDuN(n);
        var proxies = new List<RepoChanProxy>();

        async Task<Guid> Chay()
        {
            using var pham = ha.Di.CreateScope();
            var sp = pham.ServiceProvider;
            var uowMgr = sp.GetRequiredService<IUnitOfWorkManager>();

            var proxy = DispatchProxy.Create<IRepository<LoyaltyAccount, Guid>, RepoChanProxy>();
            var p = (RepoChanProxy)(object)proxy;
            p.Inner = sp.GetRequiredService<IRepository<LoyaltyAccount, Guid>>();
            p.TruocKhiChen = denRao.DoiAsync;
            lock (proxies)
            {
                proxies.Add(p);
            }

            // Khoá "luôn cấp" ⇒ mô phỏng khoá Redis hết hạn/khác tiến trình: KHÔNG loại trừ được ai ⇒ chỉ unique của DB cứu.
            var giu = new LoyaltyUowLockHolder(new KhoaMoTat(), uowMgr, NullLogger<LoyaltyUowLockHolder>.Instance);
            var resolver = new LoyaltyAccountResolver(
                proxy, giu, uowMgr, sp.GetRequiredService<IGuidGenerator>(), sp.GetRequiredService<ICurrentTenant>());

            using var uow = uowMgr.Begin(requiresNew: true, isTransactional: true);
            var tk = await resolver.LayHoacTaoAsync(khach);
            await uow.CompleteAsync();
            return tk.Id;
        }

        var ids = await Task.WhenAll(Enumerable.Range(0, n).Select(_ => Task.Run(Chay)));

        Assert.Single(ids.Distinct());                                                      // cùng một account
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAccounts" where "CustomerId" = $1""", khach));
        Assert.Equal(n - 1, proxies.Sum(p => p.SoLoi23505));                                // 23505 THẬT đã xảy ra ở n−1 luồng
        Assert.Equal(ids[0], await GetAccountIdAsync(khach));
    }

    private async Task<Guid> GetAccountIdAsync(Guid khach)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Id" from "LoyAccounts" where "CustomerId" = $1""");
        cmd.Parameters.AddWithValue(khach);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    // ═══ 3. KHOÁ REDIS — tuần tự hoá hai lượt tiêu cùng khách; khoá bận ⇒ 0005 ═════════════════════════════════

    /// <summary>
    /// Lượt 1 tiêu 30 (giữ khoá, CHƯA commit) ⇒ lượt 2 tiêu 30 cùng khách bắt đầu rồi chờ ⇒ 2 s sau kiểm lượt 2 chưa qua ⇒ commit lượt 1 ⇒
    /// lấy kết quả lượt 2 (thành công hoặc ngoại lệ). Trả `(khachId, kq1, lượt2 đã chờ ≥ 2 s?, kết quả lượt 2)`.
    /// </summary>
    private async Task<(Guid Khach, KetQuaDiemBanLe Kq1, bool Luot2DaChoDuoc, KetQuaDiemBanLe? Kq2, Exception? Loi2)> ChayHaiLuotTieuAsync()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 1_000_000m))); // 100 điểm

        using var pham1 = ha.Di.CreateScope();
        using var uow1 = pham1.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq1 = await pham1.ServiceProvider.GetRequiredService<ILoyaltyEarnGateway>()
            .GhiNhanDiemHoaDonBanLeAsync(Input(khach, 0m, 30m)); // giữ khoá Redeem, CHƯA commit
        Assert.Contains(await KhoaLoyaltyAsync(), k => k.Contains($"loyalty:redeem:host:{khach}"));

        var luot2 = Task.Run(async () =>
        {
            using var pham2 = ha.Di.CreateScope();
            using var uow2 = pham2.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            var kq = await pham2.ServiceProvider.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 0m, 30m));
            await uow2.CompleteAsync();
            return kq;
        });

        await Task.Delay(TimeSpan.FromSeconds(2));
        var daCho = !luot2.IsCompleted;

        await uow1.CompleteAsync();
        try
        {
            return (khach, kq1, daCho, await luot2.WaitAsync(TimeSpan.FromSeconds(30)), null);
        }
        catch (Exception ex)
        {
            return (khach, kq1, daCho, null, ex);
        }
    }

    [Fact]
    public async Task A1_that__hai_luot_tieu_cung_khach__luot_2_CHO_toi_khi_UoW_luot_1_commit__va_KHONG_mat_diem_khong_tieu_kep()
    {
        var (khach, kq1, daCho, kq2, loi2) = await ChayHaiLuotTieuAsync();

        Assert.True(daCho, "Lượt 2 KHÔNG được qua khi lượt 1 chưa commit — khoá Redeem phải giữ tới hết UoW, không nhả khi cổng trả về.");
        Assert.Equal(30m, kq1.DiemSuDung);

        // BẤT BIẾN AN TOÀN (đúng cả khi lượt 2 thành công lẫn khi bị từ chối 0005): không âm, không tiêu kép, lô khớp sổ khách.
        var points = await PointsAsync(khach);
        var daTieu = await SoAsync(
            """select coalesce(sum("Amount"),0) from "LoyConsumptions" where "RedemptionId" in (select "Id" from "LoyRedemptions" where "CustomerId" = $1)""", khach);
        var loConLai = await SoAsync(
            """select coalesce(sum("RemainingAmount"),0) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach);
        Assert.True(points >= 0m);
        Assert.Equal(100m - daTieu, points);
        Assert.Equal(points, loConLai);
        if (loi2 is not null)
        {
            Assert.Equal(LoiConcurrency, Assert.IsType<BusinessException>(loi2).Code); // từ chối phải là 0005 (thử lại được), không phải lỗi lạ
            Assert.Equal(30m, daTieu);
        }
        else
        {
            Assert.Equal(30m, kq2!.DiemSuDung);
            Assert.Equal(60m, daTieu);
        }

        Assert.Empty(await KhoaLoyaltyAsync());
    }

    /// <summary>
    /// 🔁 **HỒI QUY DEFECT-1 (QA `N224`; `be` đã sửa: khoá Redeem lấy trước khi đọc khách)**: hai lượt tiêu HỢP LỆ (30 + 30 ≤ 100 điểm) cùng khách, lượt 2 chờ khoá rồi PHẢI thành công
    /// (khoá Redeem sinh ra để tuần tự hoá). Thực tế lượt 2 bị `0005` ở `CustomerLedger.UpdateAsync` vì `Customer` đã được nạp + THEO DÕI
    /// (`ICustomerDirectory.TimTheoIdAsync`, bước 1 của cổng) TRƯỚC khi lấy khoá Redeem (bước 4) ⇒ `ConcurrencyStamp`/`Points` cũ.
    /// Hợp đồng arch §3.1 hàng A1 xếp "đọc `PointsTruoc`" SAU khoá Redeem.
    /// </summary>
    [Fact]
    public async Task A1_that__hai_luot_tieu_hop_le_cung_khach__luot_2_phai_THANH_CONG_sau_khi_cho_khoa__hoi_quy_khoa_Redeem_truoc_khi_doc_khach()
    {
        var (khach, _, _, kq2, loi2) = await ChayHaiLuotTieuAsync();

        Assert.True(loi2 is null, $"Lượt 2 hợp lệ nhưng bị từ chối: {loi2}");
        Assert.Equal(30m, kq2!.DiemSuDung);
        Assert.Equal(40m, await PointsAsync(khach));
        Assert.Equal(2, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1""", khach));
    }

    [Fact]
    public async Task A1_that__khoa_Redeem_dang_bi_giu_o_noi_khac__NEM_0005_sau_thoi_han_cho__0_but_toan()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 1_000_000m))); // 100 điểm
        var truoc = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);

        using var pham = ha.Di.CreateScope();
        await using var daGiu = await pham.ServiceProvider.GetRequiredService<IAbpDistributedLock>()
            .TryAcquireAsync(LoyaltyConsts.LockKeys.Redeem(null, khach), TimeSpan.FromSeconds(5));
        Assert.NotNull(daGiu); // người khác (tiến trình khác) đang giữ khoá

        var ex = await Assert.ThrowsAsync<BusinessException>(() => TrongUowAsync(
            sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 0m, 10m))));

        Assert.Equal(LoiConcurrency, ex.Code);
        Assert.Equal(truoc, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(100m, await PointsAsync(khach));
    }

    // ═══ 4. A2 HUỶ + A3 TRẢ trên PG + Redis THẬT (lát 2b-3) ══════════════════════════════════════════════════

    private Task<KetQuaDiemBanLe> BanAsync(Guid khach, Guid bill, decimal tienHang, decimal tieu = 0m)
        => TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(
            new GhiNhanDiemBanLeInput(khach, bill, tienHang, tieu, 0m, "POS:QA-LOY001", DateTime.UtcNow)));

    private Task<KetQuaHuyDiemBanLe> HuyAsync(Guid khach, Guid bill, decimal tienHang, params Guid[] phieuTra)
        => TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().HuyDiemHoaDonBanLeAsync(
            new HuyDiemBanLeInput(khach, bill, tienHang, 0m, "POS-HUY:QA-LOY001", phieuTra)));

    private Task<KetQuaDaoDiem> TraAsync(Guid khach, Guid bill, Guid phieu, decimal t, decimal v, decimal vTruoc)
        => TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDaoDiemTraHangBanLeAsync(
            khach, bill, phieu, t, v, vTruoc, v - vTruoc, 0m, "POS-TRA:QA-LOY001"));

    private Task<decimal> TongLoAsync(Guid khach)
        => SoAsync("""select coalesce(sum("RemainingAmount"),0) from "LoyCreditLots" where "AccountId" in (select "Id" from "LoyAccounts" where "CustomerId" = $1)""", khach);

    [Fact]
    public async Task A2_that__huy_hoa_don_vua_tieu_vua_tich__VoidRedeem_roi_Reversal__lo_ve_trang_thai_truoc__Points_100__khoa_Redeem_nha_sau_commit()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        await BanAsync(khach, Guid.NewGuid(), 1_000_000m); // 100 điểm, 1 lô 100
        var bill = Guid.NewGuid();
        var ban = await BanAsync(khach, bill, 125_000m, tieu: 30m); // tích 12,5, tiêu 30 ⇒ 82,5
        Assert.Equal(82.5m, await PointsAsync(khach));

        var (kq, khoaDangGiu) = await TrongUowAsync(async sp =>
        {
            var r = await sp.GetRequiredService<ILoyaltyEarnGateway>().HuyDiemHoaDonBanLeAsync(
                new HuyDiemBanLeInput(khach, bill, 125_000m, 0m, "POS-HUY:QA-LOY001", []));
            return (r, await KhoaLoyaltyAsync());
        });

        Assert.Equal(new KetQuaHuyDiemBanLe(12.5m, 30m), kq);
        Assert.Single(khoaDangGiu, k => k.Contains($"loyalty:redeem:host:{khach}"));
        Assert.Empty(await KhoaLoyaltyAsync());
        Assert.Equal(100m, await PointsAsync(khach));
        Assert.Equal(100m, await TongLoAsync(khach));                 // Σ lô = trạng thái trước hoá đơn
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1 and "Status" = 3""", khach)); // Voided
        // Hai bút toán của lời gọi cùng BalanceAfter = 100 (D-499); VoidRedeem dương, Reversal âm.
        Assert.Equal(30m, await SoAsync("""select "AmountDelta" from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khach));
        Assert.Equal(-12.5m, await SoAsync("""select "AmountDelta" from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3""", khach));
        Assert.Equal(2, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" in (2,3) and "BalanceAfter" = 100""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailBillVoid' and "ReferenceId" = $2""", khach, bill.ToString("D")));
        Assert.NotNull(ban.EarnEntryId);
    }

    [Fact]
    public async Task A2_that__hai_phieu_tra_roi_huy__Sigma_thu_hoi_bang_E__PG_that_ghi_dung_ReferenceType_RetailReturn_va_RetailBillVoid()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 600_000m); // E = 60
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();

        Assert.Equal(new KetQuaDaoDiem(10m, 10m), await TraAsync(khach, bill, r1, 600_000m, 100_000m, 0m));
        Assert.Equal(new KetQuaDaoDiem(20m, 20m), await TraAsync(khach, bill, r2, 600_000m, 300_000m, 100_000m));
        var huy = await HuyAsync(khach, bill, 300_000m, r1, r2);

        Assert.Equal(30m, huy.DiemDaDao);
        Assert.Equal(60m, await SoAsync(
            """select coalesce(sum(-"AmountDelta"),0) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3""", khach));
        Assert.Equal(2, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailReturn'""", khach));
        Assert.Equal(0m, await PointsAsync(khach));
        Assert.Equal(0m, await TongLoAsync(khach));
        Assert.Empty(await KhoaLoyaltyAsync());
    }

    [Fact]
    public async Task A2_that__huy_lan_2_cung_hoa_don_khong_tieu__unique_RetailBillVoid_Reversal_chan_o_DB__rollback__khong_double_reverse()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 600_000m);
        await HuyAsync(khach, bill, 600_000m);
        var diemSauHuy = await PointsAsync(khach);
        var butToan = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => HuyAsync(khach, bill, 600_000m));

        // Lưới 2 của DB (`UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType`): vi phạm unique 23505 ở đâu đó trong chuỗi lỗi (có thể bị cổng bọc 0005).
        Assert.True(CoSqlState(ex, "23505"), $"Chờ 23505 trong chuỗi lỗi, thực tế: {ex}");
        Assert.Equal(butToan, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(diemSauHuy, await PointsAsync(khach)); // sổ khách KHÔNG bị đảo lần 2 (UoW rollback)
        Assert.Empty(await KhoaLoyaltyAsync());
    }

    [Fact]
    public async Task A2_that__unique_Redemption_VoidRedeem_chan_ghi_trung_o_DB_va_huy_lan_2_co_tieu_NEM_0010()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        await BanAsync(khach, Guid.NewGuid(), 1_000_000m);
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 0m, tieu: 30m);
        await HuyAsync(khach, bill, 0m);

        // Lần 2 (cổng): máy trạng thái `Voided` → NÉM 0010 trước mọi ghi.
        var ex = await Assert.ThrowsAsync<BusinessException>(() => HuyAsync(khach, bill, 0m));
        Assert.Equal("eCommerce:Loyalty:0010", ex.Code);

        // Lưới 2 (DB): chèn trực tiếp VoidRedeem thứ hai cho cùng Redemption ⇒ 23505.
        await using var cmd = ha.Nguon.CreateCommand("""
            insert into "LoyLedgerEntries"
              ("Id","TenantId","AccountId","CustomerId","EntryType","AmountDelta","BalanceAfter","ReferenceType","ReferenceId","OccurredAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime")
            select gen_random_uuid(),"TenantId","AccountId","CustomerId","EntryType","AmountDelta","BalanceAfter","ReferenceType","ReferenceId","OccurredAtUtc",'{}','x',now()
            from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2
            """);
        cmd.Parameters.AddWithValue(khach);
        var pg = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
        Assert.Equal("23505", pg.SqlState);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khach));
    }

    [Fact]
    public async Task A3_that__hai_phieu_tra_dong_thoi_cung_hoa_don__khoa_Redeem_tuan_tu_hoa__ca_hai_thanh_cong__Sigma_thu_hoi_bang_E()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 600_000m); // E = 60
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();

        using var pham1 = ha.Di.CreateScope();
        using var uow1 = pham1.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var kq1 = await pham1.ServiceProvider.GetRequiredService<ILoyaltyEarnGateway>()
            .GhiNhanDaoDiemTraHangBanLeAsync(khach, bill, r1, 600_000m, 300_000m, 0m, 300_000m, 0m, "POS-TRA:QA-1"); // giữ Redeem + Reverse, CHƯA commit
        var dangGiu = await KhoaLoyaltyAsync();
        Assert.Contains(dangGiu, k => k.Contains($"loyalty:redeem:host:{khach}"));
        Assert.Contains(dangGiu, k => k.Contains($"loyalty:reverse:host:{khach}:{bill}:{r1}"));

        var luot2 = Task.Run(() => TraAsync(khach, bill, r2, 600_000m, 600_000m, 300_000m));
        await Task.Delay(TimeSpan.FromSeconds(2));
        Assert.False(luot2.IsCompleted, "Phiếu trả 2 phải chờ khoá Redeem tới khi phiếu 1 commit.");

        await uow1.CompleteAsync();
        var kq2 = await luot2.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(30m, kq1.DiemThuHoi);
        Assert.Equal(30m, kq2.DiemThuHoi);
        Assert.Equal(60m, await SoAsync(
            """select coalesce(sum(-"AmountDelta"),0) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 3""", khach));
        Assert.Equal(0m, await PointsAsync(khach));
        Assert.Equal(0m, await TongLoAsync(khach));
        Assert.Empty(await KhoaLoyaltyAsync());
    }

    [Fact]
    public async Task A3_that__tra_lan_2_cung_phieu__unique_RetailReturn_Reversal_chan_o_DB__rollback()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 600_000m);
        var r1 = Guid.NewGuid();
        await TraAsync(khach, bill, r1, 600_000m, 100_000m, 0m);
        var diem = await PointsAsync(khach);

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => TraAsync(khach, bill, r1, 600_000m, 100_000m, 0m));

        Assert.True(CoSqlState(ex, "23505"), $"Chờ 23505 trong chuỗi lỗi, thực tế: {ex}");
        Assert.Equal(diem, await PointsAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "ReferenceType" = 'RetailReturn'""", khach));
    }

    [Theory]
    [InlineData("huy_redeem_ban")]
    [InlineData("tra_reverse_ban")]
    public async Task A2_A3_that__khoa_dang_bi_giu_o_noi_khac__NEM_0005_sau_thoi_han_cho__0_but_toan_moi(string tinhHuong)
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill = Guid.NewGuid();
        await BanAsync(khach, bill, 600_000m);
        var truoc = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);
        var phieu = Guid.NewGuid();
        var tenKhoa = tinhHuong == "huy_redeem_ban"
            ? LoyaltyConsts.LockKeys.Redeem(null, khach)
            : LoyaltyConsts.LockKeys.Reverse(null, khach, bill, phieu); // Redeem rảnh; chỉ khoá nghiệp vụ Reverse bận

        using var pham = ha.Di.CreateScope();
        await using var daGiu = await pham.ServiceProvider.GetRequiredService<IAbpDistributedLock>()
            .TryAcquireAsync(tenKhoa, TimeSpan.FromSeconds(5));
        Assert.NotNull(daGiu);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => tinhHuong == "huy_redeem_ban"
            ? HuyAsync(khach, bill, 600_000m)
            : TraAsync(khach, bill, phieu, 600_000m, 100_000m, 0m));

        Assert.Equal(LoiConcurrency, ex.Code);
        Assert.Equal(truoc, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(60m, await PointsAsync(khach));
    }

    private static bool CoSqlState(Exception? ex, string sqlState)
    {
        for (var i = 0; ex is not null && i < 10; i++, ex = ex.InnerException)
        {
            if (ex is PostgresException { SqlState: var s } && s == sqlState)
            {
                return true;
            }
        }

        return false;
    }

    // ═══ hạ tầng ═══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Khoá luôn cấp (không loại trừ ai).</summary>
    private sealed class KhoaMoTat : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
            => Task.FromResult<IAbpDistributedLockHandle?>(new TayGiu());

        private sealed class TayGiu : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    /// <summary>Rào chờ đủ <c>n</c> luồng rồi thả cùng lúc ⇒ cả n cùng tới `INSERT` (đua THẬT, không dựa may rủi thời điểm).</summary>
    private sealed class ChoDuN(int n)
    {
        private readonly TaskCompletionSource _xong = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _den;

        public async Task DoiAsync()
        {
            if (Interlocked.Increment(ref _den) == n)
            {
                _xong.SetResult();
            }

            await _xong.Task.WaitAsync(TimeSpan.FromSeconds(60));
        }
    }

    /// <summary>
    /// Bọc `IRepository&lt;LoyaltyAccount&gt;`: `InsertAsync` chờ rào rồi mới chèn thật; đếm số lần `23505` THẬT (Npgsql) ném ra.
    /// </summary>
    public class RepoChanProxy : DispatchProxy
    {
        private int _soLoi23505;

        public object Inner { get; set; } = null!;

        public Func<Task> TruocKhiChen { get; set; } = null!;

        public int SoLoi23505 => _soLoi23505;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == "InsertAsync" && targetMethod.ReturnType == typeof(Task<LoyaltyAccount>))
            {
                return ChenAsync(targetMethod, args!);
            }

            try
            {
                return targetMethod.Invoke(Inner, args);
            }
            catch (TargetInvocationException e)
            {
                ExceptionDispatchInfo.Capture(e.InnerException!).Throw();
                throw;
            }
        }

        private async Task<LoyaltyAccount> ChenAsync(MethodInfo method, object?[] args)
        {
            await TruocKhiChen();
            try
            {
                return await (Task<LoyaltyAccount>)method.Invoke(Inner, args)!;
            }
            catch (Exception ex) when (CoSqlState(ex, "23505"))
            {
                Interlocked.Increment(ref _soLoi23505);
                throw;
            }
        }

        private static bool CoSqlState(Exception? ex, string sqlState)
        {
            for (var i = 0; ex is not null && i < 10; i++, ex = ex.InnerException)
            {
                if (ex is PostgresException { SqlState: var s } && s == sqlState)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

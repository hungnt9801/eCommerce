using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Application.Sales;
using eCommerce.Messaging;
using eCommerce.Messaging.EventCoverage;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Tests;
using eCommerce.Tests.AddressSync.HaTang;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using TienTe = eCommerce.Kernel.Money;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SHP-003` lát `W28-2f` — `Order.CapNhatCodTheoVanDon` (CR-1 `sal-003` §7.5) và handler Sales `CodAdjustmentConfirmedEto`:
/// TC-35, TC-36, TC-38, TC-39. Commit/rollback thật (guard cùng transaction với đơn) thuộc tầng Integration PostgreSQL.
/// </summary>
public class OrderCodAdjustmentTests
{
    private const string Ma0011 = "eCommerce:Order:0011";
    private const string Ma0012 = "eCommerce:Order:0012";
    private const string Ma0013 = "eCommerce:Order:0013";

    private static readonly Guid TenantA = Guid.Parse("aaaaaaa0-0000-0000-0000-00000000000a");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbb0-0000-0000-0000-00000000000b");

    private static Order Don(decimal? cod, Guid? tenant = null, string currency = "VND")
    {
        var don = new Order(Guid.NewGuid(), "SO-" + Guid.NewGuid().ToString("N")[..8], "web", tenant) { Currency = currency };
        don.DatVanChuyen(codAmount: cod);
        return don;
    }

    private static TienTe.Money Vnd(decimal v) => TienTe.Money.Vnd(v);

    // ───────────────────────────── TC-35: hàm miền ─────────────────────────────

    [Fact]
    public void Ma_loi_0013_dung_so()
        => Assert.Equal(Ma0013, OrderErrorCodes.CodKhongKhopVanDon);

    [Fact]
    public void TC35_e_so_cu_khop_thi_dat_so_moi__0_dong_lich_su__trang_thai_khong_doi()
    {
        var don = Don(100_000.0000m);
        var truoc = (don.Status, don.FulfillmentStatus, don.PaymentStatus, don.ReconciliationStatus, don.ReturnStatus, don.IsCancelled, don.GrandTotal);

        don.CapNhatCodTheoVanDon(Vnd(100_000m), Vnd(80_000m), Guid.NewGuid());   // khác scale, cùng giá trị

        Assert.Equal(80_000m, don.CodAmount);
        Assert.Empty(don.StatusHistory);
        Assert.Equal(truoc, (don.Status, don.FulfillmentStatus, don.PaymentStatus, don.ReconciliationStatus, don.ReturnStatus, don.IsCancelled, don.GrandTotal));
    }

    [Fact]
    public void TC35_ve_0_la_hop_le()
    {
        var don = Don(100_000m);
        don.CapNhatCodTheoVanDon(Vnd(100_000m), Vnd(0m), Guid.NewGuid());
        Assert.Equal(0m, don.CodAmount);
    }

    [Theory]
    [InlineData(90_000)]    // TC-35 (a)
    [InlineData(100_001)]
    [InlineData(0)]
    public void TC35_a_so_cu_lech_thi_0013__giu_nguyen(int codCu)
    {
        var don = Don(100_000m);
        var loi = Assert.Throws<BusinessException>(() => don.CapNhatCodTheoVanDon(Vnd(codCu), Vnd(80_000m), Guid.NewGuid()));
        Assert.Equal(Ma0013, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);
    }

    [Fact]
    public void TC35_b_so_moi_am_thi_0011__giu_nguyen()
    {
        var don = Don(100_000m);
        var loi = Assert.Throws<BusinessException>(() => don.CapNhatCodTheoVanDon(Vnd(100_000m), Vnd(-1m), Guid.NewGuid()));
        Assert.Equal(Ma0011, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);
    }

    [Theory]
    [InlineData("VND", "USD", "VND")]   // số cũ khác tiền tệ đơn
    [InlineData("VND", "VND", "USD")]   // số mới khác tiền tệ đơn
    [InlineData("USD", "VND", "VND")]   // đơn khác tiền tệ vận đơn
    [InlineData("XXX", "VND", "VND")]   // mã tiền của đơn lạ ⇒ 0013, KHÔNG eCommerce:Money:*
    [InlineData("", "VND", "VND")]
    public void TC35_c_tien_te_lech_thi_0013__giu_nguyen(string tienDon, string tienCu, string tienMoi)
    {
        var don = Don(100_000m, currency: tienDon);
        var loi = Assert.Throws<BusinessException>(() => don.CapNhatCodTheoVanDon(
            TienTe.Money.Cua(100_000m, TienTe.Currency.FromCode(tienCu)), TienTe.Money.Cua(80_000m, TienTe.Currency.FromCode(tienMoi)), Guid.NewGuid()));
        Assert.Equal(Ma0013, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);
    }

    [Theory]
    [InlineData(100_000)]
    [InlineData(0)]          // null KHÔNG được quy về 0
    public void TC35_d_don_chua_co_COD_thi_0013__giu_null(int codCu)
    {
        var don = Don(null);
        var loi = Assert.Throws<BusinessException>(() => don.CapNhatCodTheoVanDon(Vnd(codCu), Vnd(80_000m), Guid.NewGuid()));
        Assert.Equal(Ma0013, loi.Code);
        Assert.Null(don.CodAmount);
    }

    // ───────────────────────────── TC-36: handler ─────────────────────────────

    /// <summary>Kho đơn giả có bộ lọc tenant như ABP; chỉ hai đường handler được dùng.</summary>
    public class RepoDonProxy : DispatchProxy
    {
        public Dictionary<Guid, Order> Don { get; } = [];
        public ICurrentTenant Tenant { get; set; } = null!;
        public int SoLanSua { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod!.Name)
            {
                case "FindAsync" when args![0] is Guid id:
                    return Task.FromResult(Don.TryGetValue(id, out var don) && don.TenantId == Tenant.Id ? don : null);
                case "UpdateAsync":
                    SoLanSua++;
                    Assert.Equal(((Order)args![0]!).TenantId, Tenant.Id);
                    return Task.FromResult((Order)args[0]!);
                default:
                    throw new InvalidOperationException($"IRepository<Order>.'{targetMethod.Name}' không nằm trên đường đi của handler.");
            }
        }
    }

    /// <summary>Store giả ghi lại tenant đang đứng mỗi lần guard đọc/chèn bản ghi.</summary>
    private sealed class StoreGhiTenant(ICurrentTenant tenant) : IIdempotencyStore
    {
        private readonly InMemoryIdempotencyStore _trong = new();
        public List<Guid?> TenantLucDoc { get; } = [];
        public List<string> Khoa { get; } = [];

        public Task<IdempotencyRecord?> TimAsync(IdempotencyKey key, CancellationToken cancellationToken = default)
        {
            TenantLucDoc.Add(tenant.Id);
            Khoa.Add(key.ToString());
            return _trong.TimAsync(key, cancellationToken);
        }

        public Task ThemAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
        {
            TenantLucDoc.Add(tenant.Id);
            return _trong.ThemAsync(record, cancellationToken);
        }

        public Task CapNhatAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => _trong.CapNhatAsync(record, cancellationToken);

        public Task<int> XoaHetHanAsync(DateTime nowUtc, int toiDa, CancellationToken cancellationToken = default) => _trong.XoaHetHanAsync(nowUtc, toiDa, cancellationToken);
    }

    private sealed class Rig
    {
        public TenantDiaChiCoChange Tenant { get; } = new();
        public RepoDonProxy Kho { get; }
        public CodUowManagerProxy Uow { get; }
        public StoreGhiTenant Store { get; }
        public OrderCodAdjustmentHandler Sut { get; }

        public Rig()
        {
            var repo = DispatchProxy.Create<IRepository<Order, Guid>, RepoDonProxy>();
            Kho = (RepoDonProxy)(object)repo;
            Kho.Tenant = Tenant;
            var uow = DispatchProxy.Create<IUnitOfWorkManager, CodUowManagerProxy>();
            Uow = (CodUowManagerProxy)(object)uow;
            Store = new StoreGhiTenant(Tenant);
            var guard = new IdempotencyGuard(Store, new KhoaPhanTanGia(), new ShpFixedClockQa(new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc)));
            Sut = new OrderCodAdjustmentHandler(repo, guard, uow, Tenant, NullLogger<OrderCodAdjustmentHandler>.Instance);
        }

        public Order Them(decimal? cod, Guid? tenant)
        {
            var don = Don(cod, tenant);
            Kho.Don[don.Id] = don;
            return don;
        }
    }

    private static CodAdjustmentConfirmedEto SuKien(Order don, decimal cu, decimal moi, Guid? adjustmentId = null, string currency = "VND") => new()
    {
        EventId = Guid.NewGuid(),
        AggregateId = adjustmentId ?? Guid.NewGuid(),
        TenantId = don.TenantId,
        OrderId = don.Id,
        ShipmentId = Guid.NewGuid(),
        ProviderCode = "ghn",
        OldCodAmount = cu,
        NewCodAmount = moi,
        Currency = currency,
    };

    public static TheoryData<Guid?> HaiLoaiTenant => new() { (Guid?)null, TenantA };

    [Theory]
    [MemberData(nameof(HaiLoaiTenant))]
    public async Task TC36_a_cung_su_kien_hai_lan__doi_dung_1_lan(Guid? tenant)
    {
        var r = new Rig();
        var don = r.Them(100_000m, tenant);
        var e = SuKien(don, 100_000m, 80_000m);
        r.Tenant.Id = TenantB;   // ngữ cảnh của nơi giao sự kiện không được ảnh hưởng

        await r.Sut.HandleEventAsync(e);
        await r.Sut.HandleEventAsync(e);

        Assert.Equal(80_000m, don.CodAmount);
        Assert.Equal(1, r.Kho.SoLanSua);
        Assert.Empty(don.StatusHistory);
        Assert.Equal(TenantB, r.Tenant.Id);                               // khôi phục ngữ cảnh
        Assert.All(r.Store.TenantLucDoc, t => Assert.Null(t));             // guard luôn ở host
        Assert.Contains($"CodAdjustConfirmed:{tenant?.ToString() ?? "host"}:{e.AggregateId}", r.Store.Khoa);
        Assert.All(r.Uow.RequiresNew, Assert.True);
        Assert.Equal(0, r.Uow.TransactionDangMo);
    }

    [Theory]
    [MemberData(nameof(HaiLoaiTenant))]
    public async Task TC36_b_sai_thu_tu__B_nem_0013__sau_khi_A_ap_thi_B_ap_duoc(Guid? tenant)
    {
        var r = new Rig();
        var don = r.Them(100_000m, tenant);
        var a = SuKien(don, 100_000m, 80_000m);
        var b = SuKien(don, 80_000m, 70_000m);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(b));
        Assert.Equal(Ma0013, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);

        await r.Sut.HandleEventAsync(a);
        await r.Sut.HandleEventAsync(b);
        await r.Sut.HandleEventAsync(a);   // A giao lại sau B: không kéo số về

        Assert.Equal(70_000m, don.CodAmount);
        Assert.Equal(2, r.Kho.SoLanSua);
    }

    [Fact]
    public async Task TC36_c_khong_thay_don_thi_NEM_0012__va_van_NEM_khi_giao_lai()
    {
        var r = new Rig();
        var vang = Don(100_000m, TenantA);   // không có trong kho
        var e = SuKien(vang, 100_000m, 80_000m);

        for (var i = 0; i < 2; i++)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(e));
            Assert.Equal(Ma0012, loi.Code);
        }
    }

    [Fact]
    public async Task Don_cua_tenant_khac_thi_0012__khong_doi()
    {
        var r = new Rig();
        var don = r.Them(100_000m, TenantA);
        var e = SuKien(don, 100_000m, 80_000m);
        e.TenantId = TenantB;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(e));

        Assert.Equal(Ma0012, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);
    }

    [Fact]
    public async Task Ma_tien_te_la_cua_su_kien_thi_0013__khong_doi()
    {
        var r = new Rig();
        var don = r.Them(100_000m, null);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(SuKien(don, 100_000m, 80_000m, currency: "XXX")));

        Assert.Equal(Ma0013, loi.Code);
        Assert.Equal(100_000m, don.CodAmount);
    }

    [Fact]
    public async Task Cung_adjustmentId_khac_noi_dung_thi_NEM_Messaging_0001__khong_doi()
    {
        var r = new Rig();
        var don = r.Them(100_000m, TenantA);
        var id = Guid.NewGuid();
        await r.Sut.HandleEventAsync(SuKien(don, 100_000m, 80_000m, id));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(SuKien(don, 80_000m, 10_000m, id)));

        Assert.Equal(MessagingErrorCodes.PayloadConflict, loi.Code);
        Assert.Equal(80_000m, don.CodAmount);
    }

    // ───────────────────────────── TC-38 / TC-39 ─────────────────────────────

    [Fact]
    public void TC38_CodAdjustmentConfirmedEto_co_handler_Sales()
    {
        var kq = EventCoverageScan.Quet([typeof(OrderCodAdjustmentHandler).Assembly, typeof(CodAdjustmentConfirmedEto).Assembly]);

        Assert.Contains(nameof(CodAdjustmentConfirmedEto), kq.PhuSong.SuKienCoNguoiNhan);
        Assert.Contains(typeof(IDistributedEventHandler<CodAdjustmentConfirmedEto>), typeof(OrderCodAdjustmentHandler).GetInterfaces());
    }

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null && !File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
            thuMuc = thuMuc.Parent;
        return thuMuc?.FullName ?? throw new DirectoryNotFoundException("Không tìm thấy eCommerce.slnx.");
    }

    private static string BoChuThich(string ma) => Regex.Replace(ma, "//.*", string.Empty);

    [Fact]
    public void TC39_Sales_khong_phat_ETO_COD__handler_khong_doi_trang_thai_don()
    {
        var goc = Path.Combine(GocRepo(), "modules", "Sales");
        var sep = Path.DirectorySeparatorChar;
        var tep = Directory.GetFiles(goc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}"))
            .ToList();
        Assert.NotEmpty(tep);

        // Không dựng ETO COD nào ⇒ không có gì để phát.
        Assert.DoesNotContain(tep, f => Regex.IsMatch(BoChuThich(File.ReadAllText(f)), @"new\s+Cod\w*Eto\b|PublishAsync[^;]*Cod\w*Eto"));

        var handler = BoChuThich(File.ReadAllText(tep.Single(f => Path.GetFileName(f) == "OrderCodAdjustmentHandler.cs")));
        Assert.DoesNotContain("PublishAsync", handler);
        Assert.DoesNotContain("IDistributedEventBus", handler);
        Assert.DoesNotMatch(@"\.(Chuyen\w*|HuyDon\w*|DatTrangThai\w*|DatVanChuyen)\s*\(|OrderStatusHistory", handler);
    }
}

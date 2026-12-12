using eCommerce.Application.Sales;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Sales;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ③a** — `OrderExistenceProbe` (`Sales.Application`, hiện thực `IOrderExistenceProbe` ở `Sales.Application.Contracts`).
/// Bằng chứng cho `BR-023`: "đơn **không** tồn tại" phải CHẶT ⇒ đơn xoá mềm vẫn tính là có; Id lạ không có trong tập; rỗng ⇒ rỗng.
/// 📌 Repo in-memory không áp bộ lọc xoá mềm/tenant của ABP ⇒ phần "bộ lọc thật" khoá ở integration (`PostgreSqlLoyaltyWorkersTests`);
/// ở đây khoá HÀNH VI gọi bộ lọc: probe tắt ĐÚNG `ISoftDelete` (không `IMultiTenant`) quanh truy vấn, và khôi phục sau đó.
/// </summary>
public class OrderExistenceProbeTests
{
    /// <summary>Bộ lọc dữ liệu THẬT bọc lại để ghi nhận kiểu bộ lọc bị tắt và (khi tắt) trạng thái các bộ lọc khác.</summary>
    private sealed class LocGhi : IDataFilter
    {
        private readonly IDataFilter _that;
        public List<Type> DaTat { get; } = [];
        public List<(bool SoftDeleteBat, bool TenantBat)> LucTat { get; } = [];

        public LocGhi(IDataFilter that) => _that = that;

        public IDisposable Enable<TFilter>() where TFilter : class => _that.Enable<TFilter>();

        public IDisposable Disable<TFilter>() where TFilter : class
        {
            DaTat.Add(typeof(TFilter));
            var h = _that.Disable<TFilter>();
            LucTat.Add((_that.IsEnabled<ISoftDelete>(), _that.IsEnabled<IMultiTenant>()));
            return h;
        }

        public bool IsEnabled<TFilter>() where TFilter : class => _that.IsEnabled<TFilter>();
    }

    private sealed class RepoDon
    {
        public RepoLoy<Order> Repo { get; } = new();
        public LocGhi Loc { get; }
        public IAsyncQueryableExecuter Thuc { get; } = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

        public RepoDon()
        {
            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            Loc = new LocGhi(new DataFilter(sc.BuildServiceProvider()));
        }

        public OrderExistenceProbe Probe => new(Repo, Thuc, Loc);
    }

    /// <summary>Executor giả mà MỌI lời gọi đều ném — mô phỏng DB chết (qua `DispatchProxy`, khỏi cài ~40 method).</summary>
    public class ProxyNem : System.Reflection.DispatchProxy
    {
        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
            => throw new InvalidOperationException("DB chết (giả)");
    }

    private static Order Don() => new(Guid.NewGuid(), "DON-" + Guid.NewGuid().ToString("N")[..8], "web");

    [Fact]
    public async Task BR023_Probe_tra_tap_cac_Id_CO_trong_so_Id_hoi__Id_la_khong_co_trong_tap()
    {
        var m = new RepoDon();
        var co1 = Don();
        var co2 = Don();
        m.Repo.Them(co1);
        m.Repo.Them(co2);
        var la = Guid.NewGuid();

        var ra = await m.Probe.LocateExistingAsync([co1.Id, la, co2.Id]);

        Assert.Equal(2, ra.Count);
        Assert.Contains(co1.Id, ra);
        Assert.Contains(co2.Id, ra);
        Assert.DoesNotContain(la, ra); // không có trong tập = đã chứng minh không tồn tại
    }

    [Fact]
    public async Task BR023_Probe_danh_sach_rong_hoac_chi_Guid_Empty__tap_rong__0_truy_van_DB()
    {
        var m = new RepoDon();
        m.Repo.Them(Don());

        Assert.Empty(await m.Probe.LocateExistingAsync([]));
        Assert.Empty(await m.Probe.LocateExistingAsync([Guid.Empty, Guid.Empty]));
        Assert.Empty(m.Loc.DaTat); // không mở bộ lọc/truy vấn
    }

    [Fact]
    public async Task BR023_Probe_Id_trung_lap_khong_lam_hong_ket_qua()
    {
        var m = new RepoDon();
        var co = Don();
        m.Repo.Them(co);

        var ra = await m.Probe.LocateExistingAsync([co.Id, co.Id, co.Id]);

        Assert.Equal([co.Id], ra.ToArray());
    }

    [Fact]
    public async Task BR023_Probe_TAT_dung_bo_loc_xoa_mem_khi_doc_don_xoa_mem_van_tinh_la_ton_tai__khong_tat_bo_loc_tenant()
    {
        var m = new RepoDon();
        var co = Don();
        m.Repo.Them(co);

        await m.Probe.LocateExistingAsync([co.Id]);

        Assert.Equal([typeof(ISoftDelete)], m.Loc.DaTat); // tắt ĐÚNG một bộ lọc: xoá mềm
        var luc = Assert.Single(m.Loc.LucTat);
        Assert.False(luc.SoftDeleteBat); // đơn xoá mềm phải nhìn thấy được (bằng chứng CHẶT)
        Assert.True(luc.TenantBat);      // đơn của tenant khác vẫn bị loại — KHÔNG tắt filter tenant
        Assert.True(m.Loc.IsEnabled<ISoftDelete>()); // khôi phục sau truy vấn
    }

    [Fact]
    public async Task BR023_Probe_loi_DB_thi_NEM__khong_nuot_de_ben_goi_fail_closed()
    {
        var m = new RepoDon();
        var probe = new OrderExistenceProbe(m.Repo, System.Reflection.DispatchProxy.Create<IAsyncQueryableExecuter, ProxyNem>(), m.Loc);

        await Assert.ThrowsAsync<InvalidOperationException>(() => probe.LocateExistingAsync([Guid.NewGuid()]));
    }

    [Fact]
    public void BR023_Probe_la_ITransientDependency_chi_doc__khong_phai_app_service_khong_sinh_route_va_chi_expose_IOrderExistenceProbe()
    {
        var kieu = typeof(OrderExistenceProbe);
        Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(kieu));
        Assert.False(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(kieu));
        Assert.Contains(typeof(IOrderExistenceProbe), kieu.GetInterfaces());
        var expose = (Volo.Abp.DependencyInjection.ExposeServicesAttribute)Attribute.GetCustomAttribute(kieu, typeof(Volo.Abp.DependencyInjection.ExposeServicesAttribute))!;
        Assert.Equal([typeof(IOrderExistenceProbe)], expose.ServiceTypes);
        Assert.Empty(kieu.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)); // worker hệ thống, không có người dùng
    }
}

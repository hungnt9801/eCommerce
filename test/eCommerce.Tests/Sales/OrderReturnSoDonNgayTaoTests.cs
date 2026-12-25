using System.Reflection;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006`, `D-680` (6) — bên đọc phiếu trả có số đơn gốc và ngày tạo; số đơn của cả trang đọc bằng **một** truy vấn.
/// Tenant filter của truy vấn đơn nằm ở `eCommerce.IntegrationTests` (TC-28): repo giả ở đây không có bộ lọc.
/// </summary>
public class OrderReturnSoDonNgayTaoTests
{
    private static readonly DateTime Moc = new(2026, 12, 20, 3, 4, 5, DateTimeKind.Utc);

    public class RepoDonDem : DispatchProxy
    {
        internal RepoGia<Order> Goc { get; } = new();
        internal int SoLanGoi { get; private set; }

        // Đếm MỌI thành viên: đọc lẻ từng đơn bằng `FindAsync`/`GetAsync` cũng tính là thêm truy vấn.
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            SoLanGoi++;
            return method!.Invoke(Goc, args);
        }
    }

    private sealed class Bo
    {
        private readonly RepoGia<OrderReturn> _phieu = new();

        public Bo()
        {
            var repoDon = DispatchProxy.Create<IRepository<Order, Guid>, RepoDonDem>();
            Don = (RepoDonDem)(object)repoDon;

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ISettingProvider>(new SettingGia());
            services.AddSingleton<IAsyncQueryableExecuter>(new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());

            var dong = new RepoGia<OrderReturnLine>();
            var xuLy = new OrderReturnService(
                _phieu, dong, new RepoGia<OrderReturnHistory>(), repoDon, new RepoGia<OrderLine>(), new KhoaPhanTanGia(),
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
            Sut = new OrderReturnAppService(
                _phieu, dong, xuLy, null!, new eCommerce.Loyalty.Tests.HaTang.CongDiemGia(), new RepoGia<OrderRefund>(),
                new CongHoanTienGia(), new CorrelationGia()) { LazyServiceProvider = lazy };
        }

        public RepoDonDem Don { get; }
        public OrderReturnAppService Sut { get; }

        public Guid GieoDon(string so)
        {
            var don = new Order(Guid.NewGuid(), so, "web");
            Don.Goc.Them(don);
            return don.Id;
        }

        public OrderReturn GieoPhieu(Guid donId, string so, DateTime luc)
        {
            var phieu = new OrderReturn(
                Guid.NewGuid(), donId, so, "web", Guid.NewGuid(), "HANG_LOI", null, "K-" + so, new string('a', 64), "Staff", Guid.NewGuid());
            typeof(OrderReturn).GetProperty(nameof(OrderReturn.CreationTime))!.SetValue(phieu, luc);
            _phieu.Them(phieu);
            return phieu;
        }

        public async Task<IReadOnlyList<OrderReturnDto>> DanhSachAsync(string duong) => duong == "trang"
            ? (await Sut.GetPagedAsync(new OrderReturnListInput())).Items
            : await Sut.GetListAsync();
    }

    [Fact]
    public async Task D680_chi_tiet__co_so_don_va_ngay_tao()
    {
        var bo = new Bo();
        var phieu = bo.GieoPhieu(bo.GieoDon("WEB-A"), "RT-1", Moc);

        var dto = await bo.Sut.GetAsync(phieu.Id);

        Assert.Equal(("WEB-A", Moc), (dto.OrderNumber, dto.CreationTime));
    }

    [Fact]
    public async Task D680_don_khong_doc_duoc__OrderNumber_null__khong_NEM__phieu_khac_van_co_so()
    {
        var bo = new Bo();
        var mat = bo.GieoPhieu(Guid.NewGuid(), "RT-MAT", Moc);
        bo.GieoPhieu(bo.GieoDon("WEB-A"), "RT-CON", Moc.AddMinutes(-1));

        var chiTiet = await bo.Sut.GetAsync(mat.Id);

        Assert.Null(chiTiet.OrderNumber);
        Assert.Equal(("RT-MAT", Moc), (chiTiet.ReturnNumber, chiTiet.CreationTime));

        foreach (var duong in new[] { "trang", "tat-ca" })
        {
            Assert.Equal(
                [("RT-MAT", null), ("RT-CON", "WEB-A")],
                (await bo.DanhSachAsync(duong)).Select(x => (x.ReturnNumber, x.OrderNumber)));
        }
    }

    [Theory]
    [InlineData("trang")]               // `GetPagedAsync`
    [InlineData("tat-ca")]              // `GetListAsync`
    public async Task D680_danh_sach__dung_so_tung_phieu__MOT_truy_van_don_cho_ca_trang(string duong)
    {
        var bo = new Bo();
        var (a, b) = (bo.GieoDon("WEB-A"), bo.GieoDon("WEB-B"));
        bo.GieoPhieu(a, "RT-1", Moc.AddMinutes(3));
        bo.GieoPhieu(b, "RT-2", Moc.AddMinutes(2));
        bo.GieoPhieu(a, "RT-3", Moc.AddMinutes(1));

        var kq = await bo.DanhSachAsync(duong);

        Assert.Equal(
            [("RT-1", "WEB-A", Moc.AddMinutes(3)), ("RT-2", "WEB-B", Moc.AddMinutes(2)), ("RT-3", "WEB-A", Moc.AddMinutes(1))],
            kq.Select(x => (x.ReturnNumber, x.OrderNumber!, x.CreationTime)));
        Assert.Equal(1, bo.Don.SoLanGoi);
    }
}

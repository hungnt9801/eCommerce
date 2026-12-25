using System.Reflection;
using eCommerce.HttpApi.Controllers;
using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2g` — ca kiến trúc và chuẩn hoá tham số của bề mặt API phiếu trả: quyền ở **cả hai lớp** (TC-32, HTTP không
/// phân biệt được lớp nào đang chặn), 0 endpoint báo cáo (TC-37), số lượng cùng kiểu (TC-39), action không transaction, trần trang.
/// Ma trận `200/401/403` qua HTTP thật ở `SalesOrderReturnHostTestsHttp` (integration).
/// </summary>
public class OrderReturnApiTests
{
    private const string Xem = eCommerceConsts.Permissions.Orders.ReturnView;
    private const string YeuCauTra = eCommerceConsts.Permissions.Orders.ReturnRequest;
    private const string Duyet = eCommerceConsts.Permissions.Orders.ReturnApprove;
    private const string Nhan = eCommerceConsts.Permissions.Orders.ReturnReceive;
    private const string HoanTay = eCommerceConsts.Permissions.Orders.ReturnRefundManual;
    private const string HoanCong = eCommerceConsts.Permissions.Payments.Refund;

    private static List<MethodInfo> Ham(Type lop)
        => lop.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .ToList();

    private static string? Quyen(MemberInfo m) => Assert.Single(m.GetCustomAttributes<AuthorizeAttribute>()).Policy;

    // ── TC-32 ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TC32_controller__cap_class_Orders__moi_action_dung_route_va_quyen()
    {
        var lop = typeof(OrderReturnsController);

        Assert.Equal("api/v1/order-returns", lop.GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Equal(eCommerceConsts.Permissions.Orders.Default, Quyen(lop));
        Assert.Empty(lop.GetCustomAttributes<AllowAnonymousAttribute>());

        var that = Ham(lop).Select(m =>
        {
            Assert.Empty(m.GetCustomAttributes<AllowAnonymousAttribute>());
            var http = Assert.Single(m.GetCustomAttributes<HttpMethodAttribute>());
            return $"{http.HttpMethods.Single()} {http.Template} {Quyen(m)}";
        }).Order(StringComparer.Ordinal);

        Assert.Equal(
            new[]
            {
                $"GET  {Xem}", $"GET {{id:guid}} {Xem}", $"GET {{id:guid}}/history {Xem}", $"POST  {YeuCauTra}",
                $"POST {{id:guid}}/cancel {YeuCauTra}", $"POST {{id:guid}}/approve {Duyet}", $"POST {{id:guid}}/reject {Duyet}",
                $"POST {{id:guid}}/close {Duyet}", $"POST {{id:guid}}/receipt {Nhan}", $"POST {{id:guid}}/refund/manual {HoanTay}",
                $"POST {{id:guid}}/refund/settle {HoanTay}", $"POST {{id:guid}}/refund {HoanCong}"
            }.Order(StringComparer.Ordinal),
            that);
    }

    [Fact]
    public void TC32_app_service__cap_class_Orders__moi_method_dung_quyen__khong_route_quy_uoc()
    {
        var lop = typeof(OrderReturnAppService);

        Assert.Equal(eCommerceConsts.Permissions.Orders.Default, Quyen(lop));
        Assert.False(lop.GetCustomAttribute<RemoteServiceAttribute>()!.IsEnabled);

        Assert.Equal(
            new[]
            {
                $"ChotTienHoanAsync {HoanTay}", $"DongAsync {Duyet}", $"DuyetAsync {Duyet}", $"GetAsync {Xem}", $"GetHistoryAsync {Xem}",
                $"GetListAsync {Xem}", $"GetPagedAsync {Xem}", $"GhiNhanHoanTienAsync {HoanTay}", $"HoanQuaCongAsync {HoanCong}",
                $"HuyAsync {YeuCauTra}", $"NhanHangAsync {Nhan}", $"TaoPhieuAsync {YeuCauTra}", $"TuChoiAsync {Duyet}"
            }.Order(StringComparer.Ordinal),
            Ham(lop).Where(m => !m.IsStatic).Select(m => $"{m.Name} {Quyen(m)}").Order(StringComparer.Ordinal));
    }

    // ── TC-26 (vế tầng ứng dụng), TC-37 ───────────────────────────────────────────────────────────

    /// <summary>
    /// Danh sách đóng của hợp đồng: chỉ chi tiết chứng từ và thao tác trên **một** phiếu. Thêm endpoint tổng hợp (doanh thu, Σ hoàn
    /// theo kỳ) hoặc sửa/xoá lịch sử vào Sales ⇒ đỏ.
    /// </summary>
    [Fact]
    public void TC37_hop_dong_va_controller_chi_co_chi_tiet_chung_tu__0_bao_cao__0_sua_lich_su()
    {
        var kieuTra = new[]
        {
            typeof(Task<OrderReturnDto>), typeof(Task<List<OrderReturnDto>>), typeof(Task<PagedResultDto<OrderReturnDto>>),
            typeof(Task<PagedResultDto<OrderReturnHistoryDto>>)
        };

        Assert.Equal(
            new[]
            {
                "ChotTienHoanAsync", "DongAsync", "DuyetAsync", "GetAsync", "GetHistoryAsync", "GetListAsync", "GetPagedAsync",
                "GhiNhanHoanTienAsync", "HoanQuaCongAsync", "HuyAsync", "NhanHangAsync", "TaoPhieuAsync", "TuChoiAsync"
            }.Order(StringComparer.Ordinal),
            typeof(IOrderReturnAppService).GetMethods().Select(m => m.Name).Order(StringComparer.Ordinal));
        Assert.All(typeof(IOrderReturnAppService).GetMethods(), m => Assert.Contains(m.ReturnType, kieuTra));
        Assert.All(Ham(typeof(OrderReturnsController)), m => Assert.Contains(m.ReturnType, kieuTra));
    }

    [Fact]
    public void TC26_lich_su_phieu_khong_co_setter_cong_khai()
        => Assert.DoesNotContain(
            typeof(OrderReturnHistory).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
            p => p.SetMethod is { IsPublic: true });

    // ── TC-39 ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TC39_so_luong_cung_mot_kieu_tren_chuoi_don_tra_kho()
    {
        var thuocTinh = new (Type Lop, string Ten)[]
        {
            (typeof(OrderLine), nameof(OrderLine.Quantity)), (typeof(OrderLine), nameof(OrderLine.ReturnedQuantity)),
            (typeof(OrderReturnLine), nameof(OrderReturnLine.Quantity)), (typeof(OrderReturnLine), nameof(OrderReturnLine.ReceivedQuantity)),
            (typeof(StockReservation), nameof(StockReservation.Quantity)),
            (typeof(OrderReturnLineDto), nameof(OrderReturnLineDto.Quantity)),
            (typeof(OrderReturnLineDto), nameof(OrderReturnLineDto.ReceivedQuantity)),
            (typeof(OrderReturnLineDto), nameof(OrderReturnLineDto.OrderLineQuantity)),
            (typeof(CreateOrderReturnLineInput), nameof(CreateOrderReturnLineInput.Quantity)),
            (typeof(ReceiveOrderReturnLineInput), nameof(ReceiveOrderReturnLineInput.ReceivedQuantity))
        }.Select(x => (Cho: $"{x.Lop.Name}.{x.Ten}", Kieu: x.Lop.GetProperty(x.Ten)!.PropertyType)).ToList();

        // Phép kiểm kho chỉ đọc (`D-682`) không mang số lượng ⇒ loại đúng nó, theo tên. Chữ ký của nó chỉ có mã kho.
        var method = typeof(ICustomerReturnGateway).GetMethods()
            .Where(m => m.Name != nameof(ICustomerReturnGateway.KiemKhoNhanAsync)).ToList();
        var kiemKho = typeof(ICustomerReturnGateway).GetMethod(nameof(ICustomerReturnGateway.KiemKhoNhanAsync))!;
        Assert.Equal([typeof(Guid)], kiemKho.GetParameters().Select(p => p.ParameterType));
        var thamSo = method
            .SelectMany(m => m.GetParameters()
                .SelectMany(p => p.ParameterType.IsGenericType ? p.ParameterType.GetGenericArguments() : [])
                .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ValueTuple<,>))
                .Select(t => (Cho: $"ICustomerReturnGateway.{m.Name}", Kieu: t.GetGenericArguments()[1])))
            .ToList();

        Assert.Equal(method.Count, thamSo.Count);     // mỗi method có đúng một danh sách số lượng
        var kieu = typeof(OrderLine).GetProperty(nameof(OrderLine.Quantity))!.PropertyType;
        Assert.All(thuocTinh.Concat(thamSo), x => Assert.True(x.Kieu == kieu, $"{x.Cho}: {x.Kieu.Name} ≠ {kieu.Name}"));
    }

    // ── Hai action không transaction ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Tạo phiếu (dịch vụ miền tự mở UoW để thử lại khi trùng số) và hoàn qua cổng (lệnh gửi cổng nằm giữa hai UoW) phải khai
    /// `isTransactional: false` ở **cả** action và app service; không method nào khác khai như vậy.
    /// </summary>
    [Theory]
    [InlineData(typeof(OrderReturnsController), "CreateAsync", "RefundAsync")]
    [InlineData(typeof(OrderReturnAppService), "TaoPhieuAsync", "HoanQuaCongAsync")]
    public void Chi_tao_phieu_va_hoan_qua_cong_khong_transaction(Type lop, string tao, string hoan)
    {
        var khongTransaction = Ham(lop)
            .Where(m => m.GetCustomAttribute<UnitOfWorkAttribute>() is { IsTransactional: false, IsDisabled: false })
            .Select(m => m.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(new[] { tao, hoan }.Order(StringComparer.Ordinal), khongTransaction);
    }

    // ── Trần trang ────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(-1, -1, 1, 20)]
    [InlineData(0, 0, 1, 20)]
    [InlineData(1, 1, 1, 1)]
    [InlineData(3, 200, 3, 200)]
    [InlineData(3, 201, 3, 20)]
    public void Danh_sach__page_va_pageSize_ngoai_khoang_ve_mac_dinh(int page, int pageSize, int pageRa, int coRa)
    {
        var mac = new OrderReturnListInput();
        Assert.Equal((1, 20), (mac.Page, mac.PageSize));

        var input = new OrderReturnListInput { Page = page, PageSize = pageSize };

        Assert.Equal((pageRa, coRa), (input.Page, input.PageSize));
    }

    [Theory]
    [InlineData(0, 50, 0, 50)]
    [InlineData(-5, 0, 0, 50)]
    [InlineData(7, 1, 7, 1)]
    [InlineData(0, 200, 0, 200)]
    [InlineData(0, 201, 0, 50)]
    public async Task Lich_su__skip_am_ve_0__co_trang_ngoai_khoang_ve_50(int skip, int max, int skipRa, int maxRa)
    {
        var bat = DispatchProxy.Create<IOrderReturnAppService, BatThamSo>();
        var id = Guid.NewGuid();

        await new OrderReturnsController(bat).GetHistoryAsync(id, skip, max);

        var thamSo = ((BatThamSo)(object)bat).ThamSo!;
        var trang = Assert.IsType<PagedResultRequestDto>(thamSo[1]);
        Assert.Equal((id, skipRa, maxRa), ((Guid)thamSo[0]!, trang.SkipCount, trang.MaxResultCount));
    }

    [Fact]
    public void Lich_su__mac_dinh_cua_action_la_0_va_50()
    {
        var thamSo = typeof(OrderReturnsController).GetMethod(nameof(OrderReturnsController.GetHistoryAsync))!.GetParameters();

        Assert.Equal([0, 50], thamSo.Skip(1).Select(p => (int)p.DefaultValue!));
    }

    /// <summary>Đủ để giữ lại tham số controller chuyển xuống; không giả lập nghiệp vụ.</summary>
    public class BatThamSo : DispatchProxy
    {
        public object?[]? ThamSo { get; private set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            ThamSo = args;
            return Task.FromResult(new PagedResultDto<OrderReturnHistoryDto>());
        }
    }
}

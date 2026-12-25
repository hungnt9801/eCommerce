using System.Reflection;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// Màn MVC bắt `BusinessException` ⇒ ABP coi action thành công và commit UoW của request ⇒ controller phải tự rollback,
/// nếu không phần đã ghi dở (phiếu đổi trạng thái, đơn thì chưa) được lưu.
/// </summary>
public class WebTraHangRollbackTests
{
    [Theory]
    [InlineData("Duyet")]
    [InlineData("Dong")]
    [InlineData("GhiNhanHoanTien")]
    [InlineData("ChotTienHoan")]
    public async Task TraHang__loi_nghiep_vu__rollback_UoW_va_hien_ma(string action)
    {
        var uow = new UowDem();
        var c = GanTempData(new TraHangController(MvcGia.Nem<IOrderReturnAppService>(), null!, null!, uow, null!));

        var kq = action switch
        {
            "Duyet" => await c.Duyet(Guid.NewGuid(), null),
            "Dong" => await c.Dong(Guid.NewGuid(), null),
            "GhiNhanHoanTien" => await c.GhiNhanHoanTien(Guid.NewGuid(), "1000", "UNC-1", 1, null),
            _ => await c.ChotTienHoan(Guid.NewGuid(), "Khách bỏ phần còn lại", null)
        };

        Assert.IsType<RedirectToActionResult>(kq);
        Assert.Equal(1, uow.SoLanRollback);
        Assert.Contains(MvcGia.Ma, (string)c.TempData["LoiTraHang"]!, StringComparison.Ordinal);
    }

    /// <summary>TC-60 (v): hiện mã + `lyDo`; không có `lyDo` thì câu hướng dẫn chung; không bao giờ hiện `ex.Message`.</summary>
    [Theory]
    [InlineData("kho đã ngừng", "kho đã ngừng")]
    [InlineData(null, "Kiểm lại trạng thái hiện tại của phiếu (và quyền của bạn) rồi thử lại.")]
    public async Task TC60_v_man_MVC_hien_ma_va_lyDo__khong_hien_Message(string? lyDo, string mongDoi)
    {
        var app = DispatchProxy.Create<IOrderReturnAppService, NemLoi>();
        var loi = new BusinessException("eCommerce:Inventory:0002");
        ((NemLoi)(object)app).Loi = lyDo is null ? loi : loi.WithData("lyDo", lyDo);
        var c = GanTempData(new TraHangController(app, null!, null!, new UowDem(), null!));

        await c.Duyet(Guid.NewGuid(), null);

        Assert.Equal($"Không duyệt được phiếu: [eCommerce:Inventory:0002] {mongDoi}", c.TempData["LoiTraHang"]);
    }

    public class NemLoi : DispatchProxy
    {
        internal BusinessException Loi { get; set; } = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args) => throw Loi;
    }

    /// <summary>Phiếu không có hoặc thuộc tenant khác (`BR-SAL-006-019`): cũng phải rollback, không để lỗi lọt ra ngoài màn.</summary>
    [Fact]
    public async Task TraHang__khong_tim_thay_phieu__rollback_UoW_va_bao_loi()
    {
        var uow = new UowDem();
        var app = DispatchProxy.Create<IOrderReturnAppService, KhongThayPhieu>();
        var c = GanTempData(new TraHangController(app, null!, null!, uow, null!));

        var kq = await c.Duyet(Guid.NewGuid(), null);

        Assert.IsType<RedirectToActionResult>(kq);
        Assert.Equal(1, uow.SoLanRollback);
        Assert.Equal("Không duyệt được phiếu: không tìm thấy phiếu trả.", c.TempData["LoiTraHang"]);
    }

    public class KhongThayPhieu : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => throw new EntityNotFoundException(typeof(OrderReturn), args![0]);
    }

    internal static T GanTempData<T>(T c) where T : Controller
    {
        c.TempData = new TempDataDictionary(new DefaultHttpContext(), new KhongLuu());
        return c;
    }

    private sealed class KhongLuu : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}

/// <summary>App service giả: mọi lời gọi NÉM một lỗi nghiệp vụ.</summary>
public class MvcGia : DispatchProxy
{
    internal const string Ma = "eCommerce:Order:0010";

    internal static T Nem<T>() where T : class => Create<T, MvcGia>();

    protected override object? Invoke(MethodInfo? method, object?[]? args)
        => throw new BusinessException(Ma).WithData("lyDo", "lý do nghiệp vụ");
}

/// <summary>`Current` là một UoW chỉ đếm `RollbackAsync`.</summary>
internal sealed class UowDem : IUnitOfWorkManager
{
    public UowDem()
    {
        Current = DispatchProxy.Create<IUnitOfWork, Dem>();
        ((Dem)(object)Current).Cha = this;
    }

    public int SoLanRollback { get; private set; }

    public IUnitOfWork? Current { get; }

    public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false) => throw new NotSupportedException();

    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();

    public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

    public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options) => throw new NotSupportedException();

    public class Dem : DispatchProxy
    {
        internal UowDem Cha { get; set; } = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method!.Name != nameof(IUnitOfWork.RollbackAsync))
            {
                throw new NotSupportedException(method.Name);
            }

            Cha.SoLanRollback++;
            return Task.CompletedTask;
        }
    }
}

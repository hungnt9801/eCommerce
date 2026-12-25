using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.Sales.Dtos;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` TC-59 (`D-682`, BR-SAL-006-001/003) trên Host thật: tạo và duyệt phiếu kiểm kho nhận bằng phép kiểm thật của
/// `Inventory`; từ chối, huỷ và gửi lại yêu cầu đã thành công thì không kiểm kho.
/// </summary>
public partial class SalesOrderReturnHostTests
{
    private const string KhoHongMa = "eCommerce:Inventory:0002";

    private Task NgungKhoAsync(Guid khoId) => TrongUowAsync(async sp =>
    {
        var kho = sp.GetRequiredService<IRepository<Warehouse, Guid>>();
        var k = await kho.GetAsync(khoId);
        k.NgungSuDung();
        await kho.UpdateAsync(k, autoSave: true);
        return true;
    });

    /// <summary>Số dòng outbox có nhắc tới đơn: đo "không phát sự kiện" bằng hiệu trước và sau.</summary>
    private async Task<long> DemOutboxCuaDonAsync(Guid donId)
        => (long)(await DocAsync(
            """select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') ilike '%' || $1::text || '%'""", donId))!;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC59_i_tao_phieu_kho_ngung_hoac_khong_co__NEM_Inventory_0002__0_ghi(bool khongCo)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        if (!khongCo)
        {
            await NgungKhoAsync(khoId);
        }

        var outbox = await DemOutboxCuaDonAsync(donId);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khongCo ? Guid.NewGuid() : khoId, 2))));

        Assert.Equal(KhoHongMa, loi.Code);
        Assert.Equal(0L, await DemPhieuAsync(donId));
        Assert.Equal(0L, await DocAsync("""select count(*) from "OrdReturnLines" where "OrderLineId" = $1""", dongId));
        Assert.Equal(0, await DaGiuAsync(dongId));
        Assert.Equal((int)ReturnStatus.Open, await TrucKetThucAsync(donId));
        Assert.Equal(outbox, await DemOutboxCuaDonAsync(donId));
    }

    /// <summary>"Không có": kho của phiếu trỏ sang mã không tồn tại, vì đường tạo đã chặn mã sai.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC59_ii_duyet_phieu_kho_ngung_hoac_khong_co__NEM_Inventory_0002__giu_Requested(bool khongCo)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khoId, 2)));
        if (khongCo)
        {
            await DocAsync("""update "OrdReturns" set "WarehouseId" = $2 where "Id" = $1""", phieu.Id, Guid.NewGuid());
        }
        else
        {
            await NgungKhoAsync(khoId);
        }

        var outbox = await DemOutboxCuaDonAsync(donId);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GoiAsync(s => s.DuyetAsync(phieu.Id)));

        Assert.Equal(KhoHongMa, loi.Code);
        Assert.Equal("0|0|1|0|0", await PhieuAsync(phieu.Id));
        Assert.Equal((int)ReturnStatus.ReturnRequested, await TrucKetThucAsync(donId));
        Assert.Equal(1L, await DocAsync("""select count(*) from "OrdReturnHistory" where "ReturnId" = $1""", phieu.Id));
        Assert.Equal(0L, await DocAsync(
            """select count(*) from "OrdStatusHistory" where "OrderId" = $1 and "Axis" = 'Closure' and "ToStatus" = $2""",
            donId, (int)ReturnStatus.ReturnApproved));
        Assert.Equal(outbox, await DemOutboxCuaDonAsync(donId));
    }

    [Fact]
    public async Task TC59_iii_gui_lai_cung_khoa_sau_khi_kho_ngung__tra_phieu_cu_AlreadyExists()
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var yeuCau = YeuCau(donId, dongId, khoId, 2);
        var dau = await GoiAsync(s => s.TaoPhieuAsync(yeuCau));
        await NgungKhoAsync(khoId);

        var lai = await GoiAsync(s => s.TaoPhieuAsync(yeuCau));

        Assert.Equal((dau.Id, true), (lai.Id, lai.AlreadyExists));
        Assert.Equal(1L, await DemPhieuAsync(donId));
        Assert.Equal(2, await DaGiuAsync(dongId));
    }

    /// <summary>TC-59 (iv): lối ra của phiếu có kho hỏng.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC59_iv_kho_da_ngung__tu_choi_va_huy_van_duoc__nha_giu_cho(bool tuChoi)
    {
        var (donId, dongId, khoId, _) = await GieoDonDaGiaoAsync();
        var phieu = await GoiAsync(s => s.TaoPhieuAsync(YeuCau(donId, dongId, khoId, 2)));
        await NgungKhoAsync(khoId);
        var lyDo = new LyDoTraHangInput { LyDo = "Kho đã ngừng" };

        var dto = await GoiAsync(s => tuChoi ? s.TuChoiAsync(phieu.Id, lyDo) : s.HuyAsync(phieu.Id, lyDo));

        Assert.Equal(tuChoi ? "Rejected" : "Cancelled", dto.Status);
        Assert.Equal((int)(tuChoi ? ReturnStatus.ReturnRejected : ReturnStatus.Open), await TrucKetThucAsync(donId));
        Assert.Equal(0, await DaGiuAsync(dongId));
    }
}

using eCommerce.Inventory;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Tests.Inventory;

/// <summary>`SAL-006` TC-34 phía `Inventory` (`D-132`): hàng lỗi khách trả vào kho nhưng không bán được. Repository giả.</summary>
public class HangLoiKhachTraTests
{
    private static readonly DateTime Luc = new(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);
    private readonly RepoGia<StockDocument> _ct = new();
    private readonly RepoGia<StockDocumentLine> _dong = new();
    private readonly RepoGia<Warehouse> _kho = new();
    private readonly RepoGia<InventoryItem> _ton = new();
    private readonly RepoGia<StockLedgerEntry> _soCai = new();
    private readonly StockPostingService _ghiSo;
    private readonly CustomerReturnGateway _cong;
    private readonly Guid _khoId = Guid.NewGuid();

    public HangLoiKhachTraTests()
    {
        _kho.Them(new Warehouse(_khoId, "KHO", "Kho"));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());
        _ghiSo = new StockPostingService(
            _ct, _dong, _kho, _ton, _soCai, new KhoaPhanTanGia(), new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            LazyServiceProvider = lazy
        };
        _cong = new CustomerReturnGateway(_ct, _dong, _kho, _soCai, _ghiSo) { LazyServiceProvider = lazy };
    }

    [Fact]
    public void Ke_hoach__CustomerReturn_TRUOC_DamagedIn__ap_len_ton_0_khong_NEM__Available_khong_doi()
    {
        var ke = TinhButToanChungTu.ChoDongHangLoiKhachTra(2m, _khoId);

        Assert.Equal([StockMovementType.CustomerReturn, StockMovementType.DamagedIn], ke.Select(x => x.Loai));
        Assert.All(ke, x => Assert.Equal((_khoId, 2m), (x.WarehouseId, x.DoLon)));

        var ton = new InventoryItem(Guid.NewGuid(), _khoId, "A");
        foreach (var but in ke)
        {
            ton.ApplyMovement(but.Loai, but.DoLon);
        }

        Assert.Equal((2m, 2m, 0m), (ton.OnHand, ton.Damaged, ton.Available));
    }

    [Fact]
    public async Task TC34_i_v_mot_chung_tu__cap_but_toan_cung_dong__goi_lai_khong_them()
    {
        var id = await _cong.NhapHangLoiKhachTraAsync(_khoId, "TH-RT-1-1-L", [("A", 2), ("B", 1)], Luc);
        var lai = await _cong.NhapHangLoiKhachTraAsync(_khoId, "TH-RT-1-1-L", [("A", 2), ("B", 1)], Luc);

        Assert.Equal(id, lai);
        Assert.Equal(StockDocumentType.CustomerReturn, Assert.Single(_ct.TatCa).Type);
        Assert.Equal(4, _soCai.TatCa.Count);
        Assert.All(_soCai.TatCa.GroupBy(x => x.ReferenceLineId), dong => Assert.Equal(
            [StockMovementType.CustomerReturn, StockMovementType.DamagedIn], dong.Select(x => x.MovementType).Order()));
        Assert.Equal([(1m, 1m), (2m, 2m)], _ton.TatCa.Select(x => (x.OnHand, x.Damaged)).Order());
    }

    [Fact]
    public async Task TC34_iii_Restock_giu_nguyen__chi_CustomerReturn()
    {
        await _cong.NhapHangKhachTraAsync(_khoId, "TH-RT-1-1", [("A", 2)], Luc);

        Assert.Equal(StockMovementType.CustomerReturn, Assert.Single(_soCai.TatCa).MovementType);
        Assert.Equal((2m, 0m), (_ton.TatCa.Single().OnHand, _ton.TatCa.Single().Damaged));
    }

    /// <summary>Số chưa tồn tại: chỉ guard hậu tố chặn được, guard "chứng từ không phải hàng lỗi" không chạm tới.</summary>
    [Fact]
    public async Task So_hang_loi_thieu_hau_to_L__NEM__khong_tao_chung_tu()
    {
        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => _cong.NhapHangLoiKhachTraAsync(_khoId, "TH-RT-1-1", [("A", 2)], Luc));

        Assert.Equal(InventoryErrorCodes.KieuPhieuKhongKhopLoai, loi.Code);
        Assert.Empty(_ct.TatCa);
        Assert.Empty(_soCai.TatCa);
    }

    [Fact]
    public async Task So_L_da_thuoc_chung_tu_thuong__NEM__khong_coi_la_goi_lai()
    {
        await _cong.NhapHangKhachTraAsync(_khoId, "TH-RT-1-1-L", [("A", 2)], Luc);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => _cong.NhapHangLoiKhachTraAsync(_khoId, "TH-RT-1-1-L", [("A", 2)], Luc));

        Assert.Equal(InventoryErrorCodes.KieuPhieuKhongKhopLoai, loi.Code);
        Assert.Single(_soCai.TatCa);
    }

    [Fact]
    public async Task Ghi_so_kieu_hang_loi_cho_phieu_nhap__NEM__van_Draft()
    {
        var ct = new StockDocument(Guid.NewGuid(), StockDocumentType.GoodsReceipt, "PN-1", _khoId, Luc);
        _ct.Them(ct);
        _dong.Them(new StockDocumentLine(Guid.NewGuid(), ct.Id, "A", 1));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => _ghiSo.GhiSoAsync(ct.Id, Luc, hangLoiKhachTra: true));

        Assert.Equal(InventoryErrorCodes.KieuPhieuKhongKhopLoai, loi.Code);
        Assert.Equal(StockDocumentStatus.Draft, ct.Status);
        Assert.Empty(_soCai.TatCa);
    }
}

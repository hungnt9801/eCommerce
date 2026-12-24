using eCommerce.Customers;
using eCommerce.Loyalty.Tests.HaTang;
using Volo.Abp;
using Volo.Abp.Data;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `SAL-006` lát `W30-2d` — cổng **B1** (đơn `Sales` giao thành công) và **B2** (đóng phiếu trả), `LOY-001-arch` §3.1, `D-133`, `D-167`.
/// Khuôn A1/A3: repo/UoW/khoá giả, sổ khách **thật**. Phần chung với A1/A3 đã có ở `LoyaltyEarnGatewayTests`/`…A2A3Tests`; ở đây
/// chỉ kiểm chỗ khác nhau: loại chứng từ, tiền ghi sổ khách, và phép kiểm `T`/`V` chạy cả khi không có `Earn`.
/// </summary>
public class LoyaltyEarnGatewayB1B2Tests
{
    private static Task<KetQuaDiemDonHang> GiaoAsync(MoiTruongCong m, Guid? khach, Guid don, decimal tienHang, decimal tieu = 0m)
        => m.Cong.GhiNhanDiemDonHangAsync(khach, don, tienHang, tieu, 0m, "ORD:WEB-1");

    private static Task<KetQuaDaoDiem> DongAsync(MoiTruongCong m, Guid? khach, Guid don, Guid phieu, decimal t, decimal v, decimal vTruoc)
        => m.Cong.GhiNhanDaoDiemTraHangAsync(khach, don, phieu, t, v, vTruoc, 0m, "RMA:RT-1");

    private static (MoiTruongCong M, Customer K, Guid Don) Dung(decimal diem = 0m)
    {
        var m = new MoiTruongCong();
        m.ThemRule(rate: 0.0001m);
        return (m, m.ThemKhach(diem), Guid.NewGuid());
    }

    [Fact]
    public async Task B1_ghi_Earn_loai_Order__mot_lo__so_khach_mot_lan()
    {
        var (m, k, don) = Dung();

        var kq = await GiaoAsync(m, k.Id, don, 600_000m);

        var earn = Assert.Single(m.Entries.TatCa);
        Assert.Equal(new KetQuaDiemDonHang(60m, 0m, null, earn.Id), kq);
        Assert.Equal((LoyaltyLedgerEntryType.Earn, "Order", don.ToString("D"), 60m, 60m),
            (earn.EntryType, earn.ReferenceType, earn.ReferenceId, earn.AmountDelta, earn.BalanceAfter));
        Assert.Equal(60m, Assert.Single(m.Lots.TatCa).RemainingAmount);
        Assert.Equal([(k.Id, 600_000m, 60m, 0m, 0m, "ORD:WEB-1")],
            m.SoKhach.Cuoc.Select(c => (c.KhachId!.Value, c.TienHang, c.DiemTich, c.DiemSuDung, c.NoTang, c.Nguon)));
        Assert.Equal((60m, 600_000m), (k.Points, k.AccumulatedAmount));
    }

    [Fact]
    public async Task B1_co_tieu_diem__lo_tieu_gan_OrderId_khong_phai_RetailBillId()
    {
        var (m, k, don) = Dung(diem: 50m);
        m.ThemLo(m.ThemTaiKhoan(k.Id), 50m);

        await GiaoAsync(m, k.Id, don, 100_000m, tieu: 20m);

        var tieu = Assert.Single(m.Redemptions.TatCa);
        Assert.Equal((don, null, $"Order:{don:D}"), (tieu.OrderId, tieu.RetailBillId, tieu.IdempotencyKey));
        Assert.Equal(40m, k.Points);
    }

    [Fact]
    public async Task B1_B2_khach_vang_lai__0_ghi()
    {
        var (m, _, don) = Dung();

        Assert.Equal(new KetQuaDiemDonHang(0m, 0m, null, null), await GiaoAsync(m, null, don, 1m));
        Assert.Equal(new KetQuaDaoDiem(0m, 0m), await DongAsync(m, null, don, Guid.NewGuid(), 1m, 1m, 0m));
        Assert.Equal((0, 0), (m.TongGhiLoyalty, m.SoKhach.TongSoLanGoi));
    }

    /// <summary>R1: ba nguyên nhân làm `B1` NÉM ⇒ không ghi gì phía điểm và sổ khách không đổi.</summary>
    [Theory]
    [InlineData("khong-rule", "eCommerce:Loyalty:0002")]
    [InlineData("tai-khoan-khoa", "eCommerce:Loyalty:0009")]
    [InlineData("khach-bi-chan", "eCommerce:Customers:0005")]
    public async Task B1_NEM__khong_ghi_gi(string ca, string ma)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();
        if (ca != "khong-rule")
        {
            m.ThemRule(rate: 0.0001m);
        }

        m.ThemTaiKhoan(k.Id);
        if (ca == "tai-khoan-khoa")
        {
            m.Accounts.TatCa.Single().Suspend("QA");
        }
        else if (ca == "khach-bi-chan")
        {
            k.Chan("QA");
        }

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(m, k.Id, Guid.NewGuid(), 600_000m));

        Assert.Equal(ma, loi.Code);
        Assert.Empty(m.Entries.TatCa);
        Assert.Equal((0m, 0m), (k.Points, k.AccumulatedAmount));
    }

    [Fact]
    public async Task B1_B2_thieu_tham_chieu__NEM_0008()
    {
        var (m, k, don) = Dung();

        foreach (var goi in new Func<Task>[]
                 {
                     () => GiaoAsync(m, k.Id, Guid.Empty, 1m),
                     () => m.Cong.GhiNhanDiemDonHangAsync(k.Id, don, 1m, 0m, 0m, " "),
                     () => DongAsync(m, k.Id, Guid.Empty, Guid.NewGuid(), 1m, 1m, 0m),
                     () => DongAsync(m, k.Id, don, Guid.Empty, 1m, 1m, 0m)
                 })
        {
            Assert.Equal(LoyaltyErrorCodes.MissingReference, (await Assert.ThrowsAsync<BusinessException>(goi)).Code);
        }

        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    /// <summary>Trả ba lần của đơn 700.000 (70 điểm): Σ thu hồi đúng bằng điểm đã tích, sổ khách về 0.</summary>
    [Fact]
    public async Task B2_tra_nhieu_lan__tien_so_khach_la_phan_them__tong_thu_hoi_bang_E()
    {
        var (m, k, don) = Dung();
        await GiaoAsync(m, k.Id, don, 700_000m);
        var phieu = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var kq = new[]
        {
            await DongAsync(m, k.Id, don, phieu[0], 700_000m, 233_333m, 0m),
            await DongAsync(m, k.Id, don, phieu[1], 700_000m, 466_666m, 233_333m),
            await DongAsync(m, k.Id, don, phieu[2], 700_000m, 700_000m, 466_666m)
        };

        Assert.Equal(70m, kq.Sum(x => x.DiemDaDao));
        Assert.Equal([233_333m, 233_333m, 233_334m], m.SoKhach.CuocTra.Select(x => x.TienHangTra));
        var dao = m.Entries.TatCa.Where(x => x.EntryType == LoyaltyLedgerEntryType.Reversal).ToList();
        Assert.All(dao, x => Assert.Equal("OrderReturn", x.ReferenceType));
        Assert.Equal(phieu.Select(x => x.ToString("D")).Order(), dao.Select(x => x.ReferenceId).Order());
        Assert.Equal((0m, 0m, 0m), (k.Points, k.AccumulatedAmount, m.Lots.TatCa.Sum(x => x.RemainingAmount)));
    }

    /// <summary>Hoá đơn POS có cùng Id **không** được dùng làm điểm gốc của đơn.</summary>
    [Fact]
    public async Task B2_chi_doc_Earn_loai_Order()
    {
        var (m, k, id) = Dung();
        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, 600_000m, billId: id));

        var kq = await DongAsync(m, k.Id, id, Guid.NewGuid(), 600_000m, 600_000m, 0m);

        Assert.Equal(new KetQuaDaoDiem(0m, 0m), kq);
        Assert.Equal((60m, 0m), (k.Points, k.AccumulatedAmount));       // tiền vẫn đảo, điểm thì không
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(100, 50, 60)]           // V < V_trước
    [InlineData(100, 101, 0)]           // V > T
    [InlineData(100, 50, -1)]
    public async Task B2_T_V_sai__NEM_0015_ke_ca_khi_don_khong_co_Earn(int t, int v, int vTruoc)
    {
        var (m, k, don) = Dung();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => DongAsync(m, k.Id, don, Guid.NewGuid(), t, v, vTruoc));

        Assert.Equal(LoyaltyErrorCodes.InvalidReturnParameters, loi.Code);
        Assert.Equal((0, 0), (m.TongGhiLoyalty, m.SoKhach.TongSoLanGoi));
    }

    [Fact]
    public async Task B2_xung_dot_dong_thoi__0005__data_mang_orderId_va_returnId()
    {
        var (m, k, don) = Dung();
        var phieu = Guid.NewGuid();
        await GiaoAsync(m, k.Id, don, 600_000m);
        m.Uow.KhiLuu = () => throw new AbpDbConcurrencyException("lệch");

        var loi = await Assert.ThrowsAsync<BusinessException>(() => DongAsync(m, k.Id, don, phieu, 600_000m, 300_000m, 0m));

        Assert.Equal((LoyaltyErrorCodes.ConcurrencyConflict, (object)don, (object)phieu),
            (loi.Code, loi.Data["orderId"]!, loi.Data["returnId"]!));
        Assert.False(loi.Data.Contains("retailReturnId"));
    }

    [Fact]
    public async Task B1_xung_dot_dong_thoi__0005__data_mang_orderId()
    {
        var (m, k, don) = Dung();
        m.Uow.KhiLuu = () => throw new AbpDbConcurrencyException("lệch");

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GiaoAsync(m, k.Id, don, 600_000m));

        Assert.Equal((LoyaltyErrorCodes.ConcurrencyConflict, (object)don), (loi.Code, loi.Data["orderId"]));
        Assert.False(loi.Data.Contains("retailBillId"));
    }
}

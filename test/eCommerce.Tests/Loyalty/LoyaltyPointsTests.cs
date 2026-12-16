using Volo.Abp;
using Xunit;

namespace eCommerce.Loyalty.Tests;

/// <summary>`LOY-001` — cộng điểm, rule, tiêu FIFO, số dư (TC-01…TC-08).</summary>
public class LoyaltyPointsTests
{
    private static BusinessException Nem(Action a) => Assert.Throws<BusinessException>(a);

    /// <summary>TC-01 (BR-003, BR-008): 250.000 ₫ @ 1 điểm/10.000 ₫ = 25,00 điểm; đúng 1 bút toán + 1 lô.</summary>
    [Fact]
    public void TC01_cong_diem_theo_ty_le_dung_mot_but_toan_va_mot_lo()
    {
        var rule = LoyaltyTestKit.Rule();
        var account = LoyaltyTestKit.Account();

        var diem = LoyaltyPointsCalculator.CalculateEarn(LoyaltyTestKit.Vnd(250_000m), rule);
        var earning = LoyaltyEarningFactory.Earn(account, rule, diem, 25m, LoyaltyConsts.ReferenceTypes.Order,
            Guid.NewGuid().ToString(), Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now);

        Assert.Equal(25.00m, diem);
        Assert.NotNull(earning);
        Assert.Equal(LoyaltyLedgerEntryType.Earn, earning!.Entry.EntryType);
        Assert.Equal(25.00m, earning.Entry.AmountDelta);
        Assert.Equal(earning.Entry.Id, earning.Lot.SourceLedgerEntryId);
        Assert.Equal(25.00m, earning.Lot.OriginalAmount);
        Assert.Equal(25.00m, earning.Lot.RemainingAmount);
        Assert.Null(earning.Lot.ExpiresAtUtc); // PointExpiryDays NULL = không hết hạn (BR-020)
    }

    /// <summary>TC-02 (BR-007): làm tròn XUỐNG 2 chữ số — 25.000 ₫ ⇒ 2,50; 25.999 ₫ ⇒ 2,59 (không phải 2,60).</summary>
    [Theory]
    [InlineData(25_000, 2.50)]
    [InlineData(25_999, 2.59)]
    [InlineData(25_500, 2.55)]
    [InlineData(99, 0.00)]
    public void TC02_lam_tron_xuong_hai_chu_so(double tien, double mongDoi)
    {
        var diem = LoyaltyPointsCalculator.CalculateEarn(LoyaltyTestKit.Vnd((decimal)tien), LoyaltyTestKit.Rule());

        Assert.Equal((decimal)mongDoi, diem);
        Assert.True(diem <= (decimal)tien * 0.0001m); // BR-002: dùng <=, không ==
    }

    /// <summary>T2: tiền khác tiền tệ ⇒ NÉM, không tự quy đổi.</summary>
    [Fact]
    public void TC02b_tien_khong_phai_VND_thi_nem()
        => Assert.Throws<ArgumentException>(() =>
            LoyaltyPointsCalculator.CalculateEarn(Kernel.Money.Money.Usd(10m), LoyaltyTestKit.Rule()));

    /// <summary>TC-03 (BR-015): không có rule hiệu lực ⇒ NÉM 0002 (fail-closed, không nhánh "0 điểm").</summary>
    [Fact]
    public void TC03_khong_co_rule_hieu_luc_thi_nem_0002()
    {
        var rules = new[]
        {
            LoyaltyTestKit.Rule(from: new DateOnly(2026, 1, 1), to: new DateOnly(2026, 6, 1)),
            LoyaltyTestKit.Rule(from: new DateOnly(2027, 1, 1)),
            LoyaltyTestKit.Rule(from: new DateOnly(2026, 1, 1), active: false)
        };

        var ex = Nem(() => LoyaltyProgramRule.Resolve(rules, new DateOnly(2026, 12, 12)));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, ex.Code);
        Assert.Equal("eCommerce:Loyalty:0002", ex.Code);
    }

    [Fact]
    public void TC03b_rule_hieu_luc_chon_dung_va_khoang_ket_thuc_la_loai_tru()
    {
        var cu = LoyaltyTestKit.Rule(from: new DateOnly(2026, 1, 1), to: new DateOnly(2026, 12, 12));
        var moi = LoyaltyTestKit.Rule(from: new DateOnly(2026, 12, 12));

        Assert.Same(cu, LoyaltyProgramRule.Resolve(new[] { cu, moi }, new DateOnly(2026, 12, 11)));
        Assert.Same(moi, LoyaltyProgramRule.Resolve(new[] { cu, moi }, new DateOnly(2026, 12, 12))); // [From, To)
    }

    /// <summary>TC-04 (BR-006): 2 lô 50 (hết hạn sớm) + 100 (muộn hơn); tiêu 70 ⇒ hết lô 1 + 20 của lô 2.</summary>
    [Fact]
    public void TC04_tieu_diem_FIFO_theo_han_gan_nhat()
    {
        var muon = LoyaltyTestKit.Lot(100m, LoyaltyTestKit.Now.AddDays(60));
        var som = LoyaltyTestKit.Lot(50m, LoyaltyTestKit.Now.AddDays(10));
        var khongHan = LoyaltyTestKit.Lot(500m, expires: null, earned: LoyaltyTestKit.Now.AddDays(-90));

        var phanBo = LoyaltyLotAllocator.AllocateRedeem(new[] { muon, khongHan, som }, 70m, LoyaltyTestKit.Now);

        Assert.Equal(2, phanBo.Count);
        Assert.Equal(som.Id, phanBo[0].LotId);
        Assert.Equal(50m, phanBo[0].Amount);
        Assert.Equal(muon.Id, phanBo[1].LotId);
        Assert.Equal(20m, phanBo[1].Amount);
        Assert.Equal(0m, som.RemainingAmount);
        Assert.Equal(80m, muon.RemainingAmount);
        Assert.Equal(500m, khongHan.RemainingAmount); // lô không hạn xếp CUỐI
    }

    /// <summary>TC-05a (BR-006, BR-020): lô duy nhất đã hết hạn ⇒ khả dụng 0 ⇒ NÉM 0001, 0 phân bổ.</summary>
    [Fact]
    public void TC05a_lo_da_het_han_khong_duoc_tieu()
    {
        var het = LoyaltyTestKit.Lot(50m, LoyaltyTestKit.Now.AddDays(-1));

        var ex = Nem(() => LoyaltyLotAllocator.AllocateRedeem(new[] { het }, 10m, LoyaltyTestKit.Now));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.Equal(50m, het.RemainingAmount);
    }

    /// <summary>TC-05b (NFR-003): cửa sổ hết hạn — 30 đã hết hạn + 20 còn hạn, yêu cầu 40 ⇒ NÉM 0001; 0 lô tiêu, `Σ lô` vẫn 50.</summary>
    [Fact]
    public void TC05b_cua_so_het_han_khong_ghi_thieu()
    {
        var het = LoyaltyTestKit.Lot(30m, LoyaltyTestKit.Now.AddHours(-1));
        var con = LoyaltyTestKit.Lot(20m, LoyaltyTestKit.Now.AddDays(5));
        var lots = new[] { het, con };

        var ex = Nem(() => LoyaltyLotAllocator.AllocateRedeem(lots, 40m, LoyaltyTestKit.Now));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.Equal(20m, LoyaltyLotAllocator.AvailableBalance(lots, LoyaltyTestKit.Now));
        Assert.Equal(50m, lots.Sum(l => l.RemainingAmount)); // pointsFromLots == Customer.Points (50): không đổi lô nào
        Assert.Equal(30m, het.RemainingAmount);
        Assert.Equal(20m, con.RemainingAmount);
    }

    /// <summary>TC-06 (BR-005): số dư 50, yêu cầu 100 ⇒ NÉM 0001.</summary>
    [Fact]
    public void TC06_tieu_qua_so_du_thi_nem_0001()
    {
        var lot = LoyaltyTestKit.Lot(50m);

        var ex = Nem(() => LoyaltyLotAllocator.AllocateRedeem(new[] { lot }, 100m, LoyaltyTestKit.Now));

        Assert.Equal("eCommerce:Loyalty:0001", ex.Code);
        Assert.Equal(50m, ex.Data["available"]);
    }

    /// <summary>TC-07 (BR-005): hai lượt tiêu liên tiếp cùng vượt ⇒ lượt 2 NÉM; số dư không âm.</summary>
    [Fact]
    public void TC07_hai_luot_tieu_cung_vuot_thi_luot_hai_nem_va_khong_am()
    {
        var lots = new[] { LoyaltyTestKit.Lot(50m), LoyaltyTestKit.Lot(0.01m) };

        LoyaltyLotAllocator.AllocateRedeem(lots, 30m, LoyaltyTestKit.Now);
        var ex = Nem(() => LoyaltyLotAllocator.AllocateRedeem(lots, 30m, LoyaltyTestKit.Now));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.All(lots, l => Assert.True(l.RemainingAmount >= 0m));
        Assert.Equal(20.01m, lots.Sum(l => l.RemainingAmount));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void TC06b_so_diem_khong_duong_thi_nem_0003(double amount)
    {
        var ex = Nem(() => LoyaltyLotAllocator.AllocateRedeem(new[] { LoyaltyTestKit.Lot(50m) }, (decimal)amount, LoyaltyTestKit.Now));
        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, ex.Code);
    }

    /// <summary>TC-08 (BR-011): `Suspended` ⇒ NÉM 0009 cho cả cộng và tiêu (và `Closed`).</summary>
    [Fact]
    public void TC08_tai_khoan_Suspended_thi_nem_0009_ca_cong_va_tieu()
    {
        var account = LoyaltyTestKit.Account();
        account.Suspend("khach yeu cau");

        var cong = Nem(() => LoyaltyEarningFactory.Earn(account, LoyaltyTestKit.Rule(), 5m, 5m, LoyaltyConsts.ReferenceTypes.Order, "o-1",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now));
        var tieu = Nem(() => LoyaltyRedemption.Begin(Guid.NewGuid(), account, 5m, "key-1", Guid.NewGuid(), null, LoyaltyTestKit.Now));

        Assert.Equal("eCommerce:Loyalty:0009", cong.Code);
        Assert.Equal("eCommerce:Loyalty:0009", tieu.Code);
    }

    /// <summary>D-494: điểm tích `&lt;= 0` ⇒ 0 bút toán, 0 lô (người gọi vẫn ghi sổ khách).</summary>
    [Fact]
    public void TC01b_diem_tich_khong_duong_thi_khong_but_toan_khong_lo()
    {
        var diem = LoyaltyPointsCalculator.CalculateEarn(LoyaltyTestKit.Vnd(250_000m), LoyaltyTestKit.Rule(rate: 0m));

        var earning = LoyaltyEarningFactory.Earn(LoyaltyTestKit.Account(), LoyaltyTestKit.Rule(rate: 0m), diem, 0m, LoyaltyConsts.ReferenceTypes.Order, "o-1",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now);

        Assert.Equal(0m, diem);
        Assert.Null(earning);
    }

    /// <summary>BR-020: có `PointExpiryDays` ⇒ lô có hạn = lúc cộng + N ngày.</summary>
    [Fact]
    public void TC41_lo_co_han_khi_rule_dat_PointExpiryDays()
    {
        var rule = LoyaltyTestKit.Rule(expiryDays: 365);

        var earning = LoyaltyEarningFactory.Earn(LoyaltyTestKit.Account(), rule, 10m, 10m, LoyaltyConsts.ReferenceTypes.Order, "o-2",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyTestKit.Now.AddDays(365), earning!.Lot.ExpiresAtUtc);
    }
}

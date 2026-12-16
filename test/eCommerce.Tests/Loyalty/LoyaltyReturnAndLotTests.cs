using System.Reflection;
using Volo.Abp;
using Xunit;

namespace eCommerce.Loyalty.Tests;

/// <summary>`LOY-001` — thu hồi luỹ kế (TC-29…31, TC-27), giảm lô `D-167` (TC-13/TC-50), hoàn lô (TC-26), TC-19, khoá, mã lỗi.</summary>
public class LoyaltyReturnAndLotTests
{
    private static BusinessException Nem(Action a) => Assert.Throws<BusinessException>(a);

    /// <summary>TC-29 (BR-021): 3 dòng 100k/200k/300k, E = 60 ⇒ 10,00 + 20,00 + 30,00 = 60,00.</summary>
    [Fact]
    public void TC29_thu_hoi_luy_ke_tra_het_thi_dung_E()
    {
        const decimal e = 60m, t = 600_000m;

        var k1 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 100_000m, 0m);
        var k2 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 300_000m, 100_000m);
        var k3 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 600_000m, 300_000m);

        Assert.Equal(10.00m, k1);
        Assert.Equal(20.00m, k2);
        Assert.Equal(30.00m, k3);
        Assert.Equal(e, k1 + k2 + k3);
    }

    /// <summary>TC-30 (BR-021): E = 25, 3 dòng bằng nhau ⇒ 8,33 / 8,33 / 8,34; Σ = 25,00 (không lệch tổng).</summary>
    [Fact]
    public void TC30_lam_tron_xuong_luy_ke_khong_lech_tong()
    {
        const decimal e = 25m, t = 300_000m;

        var k1 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 100_000m, 0m);
        var k2 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 200_000m, 100_000m);
        var k3 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 300_000m, 200_000m);

        Assert.Equal(8.33m, k1);
        Assert.Equal(8.33m, k2);
        Assert.Equal(8.34m, k3);
        Assert.Equal(25.00m, k1 + k2 + k3);
    }

    /// <summary>TC-31 (BR-021): `V &gt; T` ⇒ NÉM 0015, 0 ghi. Cũng `V &lt; V_trước`, `T &lt; 0`.</summary>
    [Theory]
    [InlineData(25, 300000, 300001, 0)]
    [InlineData(25, 300000, 100000, 200000)]
    [InlineData(25, -1, 0, 0)]
    [InlineData(25, 300000, 100000, -1)]
    public void TC31_bat_bien_tra_hang_bi_pha_thi_nem_0015(double e, double t, double v, double vTruoc)
    {
        var ex = Nem(() => LoyaltyPointsCalculator.ComputeReturnPoints((decimal)e, (decimal)t, (decimal)v, (decimal)vTruoc));
        Assert.Equal("eCommerce:Loyalty:0015", ex.Code);
    }

    /// <summary>`E &lt;= 0` ∨ `T == 0` ⇒ no-op phần điểm (0), KHÔNG ném (SRS §6.2 `0015`, `D-494`).</summary>
    [Theory]
    [InlineData(0, 300000, 100000, 0)]
    [InlineData(-1, 300000, 100000, 0)]
    [InlineData(25, 0, 0, 0)]
    public void TC31b_E_khong_duong_hoac_T_bang_0_la_no_op(double e, double t, double v, double vTruoc)
        => Assert.Equal(0m, LoyaltyPointsCalculator.ComputeReturnPoints((decimal)e, (decimal)t, (decimal)v, (decimal)vTruoc));

    /// <summary>TC-27 (BR-017): kẹp 0 "cắn" phiếu 1 ⇒ phiếu 2 vẫn dùng `V_trước` YÊU CẦU — không đòi lại phần hụt.</summary>
    [Fact]
    public void TC27_phieu_hai_dung_V_truoc_yeu_cau_khong_doi_lai_phan_hut()
    {
        const decimal e = 25m, t = 100_000m;

        var phieu1 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 60_000m, 0m);      // 15 — giả sử chỉ đảo thực được 10 (kẹp)
        var phieu2 = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, 100_000m, 60_000m); // 10, không phải 15

        Assert.Equal(15m, phieu1);
        Assert.Equal(10m, phieu2);
        Assert.Equal(e, phieu1 + phieu2);
    }

    /// <summary>D-167 (3): lô gốc của đơn TRƯỚC, rồi FIFO theo hạn; lô hết hạn chưa quét VẪN được giảm (đảo ≠ tiêu).</summary>
    [Fact]
    public void D167_giam_lo_goc_truoc_roi_FIFO_va_lay_ca_lo_het_han()
    {
        var earnEntry = Guid.NewGuid();
        var khacSom = LoyaltyTestKit.Lot(10m, LoyaltyTestKit.Now.AddDays(1));
        var hetHan = LoyaltyTestKit.Lot(5m, LoyaltyTestKit.Now.AddDays(-1));
        var goc = LoyaltyTestKit.Lot(8m, LoyaltyTestKit.Now.AddDays(200), source: earnEntry);
        var khongHan = LoyaltyTestKit.Lot(100m);

        var kq = LoyaltyLotAllocator.ReduceForReversal(new[] { khongHan, khacSom, goc, hetHan }, 20m, earnEntry);

        Assert.Equal(new[] { goc.Id, hetHan.Id, khacSom.Id }, kq.Items.Select(i => i.LotId).ToArray());
        Assert.Equal(new[] { 8m, 5m, 7m }, kq.Items.Select(i => i.Amount).ToArray());
        Assert.Equal(20m, kq.Reduced);
        Assert.Equal(0m, kq.Shortfall);
        Assert.Equal(3m, khacSom.RemainingAmount);
        Assert.Equal(100m, khongHan.RemainingAmount);
    }

    /// <summary>D-167 / BR-010: Σ lô `&lt; DiemDaDao` ⇒ về 0, KHÔNG NÉM, `Shortfall &gt; 0` để tầng app log `Critical`.</summary>
    [Fact]
    public void D167_thieu_lo_thi_ve_0_khong_nem_va_bao_shortfall()
    {
        var lots = new[] { LoyaltyTestKit.Lot(4m), LoyaltyTestKit.Lot(3m) };

        var kq = LoyaltyLotAllocator.ReduceForReversal(lots, 10m, originEarnEntryId: null);

        Assert.Equal(7m, kq.Reduced);
        Assert.Equal(3m, kq.Shortfall);
        Assert.All(lots, l => Assert.Equal(0m, l.RemainingAmount));
    }

    /// <summary>TC-13 (BR-010): kẹp 0 (`DiemDaDao = 0`) ⇒ 0 giảm lô, không ném; entry `Reversal` `AmountDelta = 0` ghi được.</summary>
    [Fact]
    public void TC13_kep_0_khong_giam_lo_khong_nem_va_ghi_Reversal_0()
    {
        var lot = LoyaltyTestKit.Lot(0.01m);

        var kq = LoyaltyLotAllocator.ReduceForReversal(new[] { lot }, 0m, null);
        var entry = LoyaltyPointLedgerEntry.Create(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            LoyaltyLedgerEntryType.Reversal, 0m, 0m, LoyaltyConsts.ReferenceTypes.OrderReturn, "r-1", null, LoyaltyTestKit.Now);

        Assert.Empty(kq.Items);
        Assert.Equal(0m, kq.Reduced);
        Assert.Equal(0.01m, lot.RemainingAmount);
        Assert.Equal(0m, entry.AmountDelta);
        Assert.Throws<ArgumentOutOfRangeException>(() => LoyaltyLotAllocator.ReduceForReversal(new[] { lot }, -1m, null));
    }

    /// <summary>TC-26 (BR-016): void hoàn `RemainingAmount` về ĐÚNG các lô đã tiêu, giữ `ExpiresAtUtc` gốc.</summary>
    [Fact]
    public void TC26_void_hoan_ve_dung_cac_lo_da_tieu()
    {
        var som = LoyaltyTestKit.Lot(50m, LoyaltyTestKit.Now.AddDays(10));
        var muon = LoyaltyTestKit.Lot(100m, LoyaltyTestKit.Now.AddDays(60));
        var lots = new[] { som, muon };
        var redemptionId = Guid.NewGuid();
        var phanBo = LoyaltyLotAllocator.AllocateRedeem(lots, 70m, LoyaltyTestKit.Now);
        var consumptions = phanBo.Select(p => new LoyaltyPointConsumption(Guid.NewGuid(), null, redemptionId, p.LotId, p.Amount)).ToList();
        var hanSom = som.ExpiresAtUtc;

        LoyaltyLotAllocator.RestoreRedeem(lots, consumptions);

        Assert.Equal(50m, som.RemainingAmount);
        Assert.Equal(100m, muon.RemainingAmount);
        Assert.Equal(hanSom, som.ExpiresAtUtc);
        Assert.Throws<InvalidOperationException>(() => som.Restore(1m)); // không vượt OriginalAmount
        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount,
            Nem(() => new LoyaltyPointConsumption(Guid.NewGuid(), null, redemptionId, som.Id, 0m)).Code);
    }

    /// <summary>BR-020: job hết hạn chỉ thu lô quá hạn; lô không hạn / chưa hạn giữ nguyên.</summary>
    [Fact]
    public void TC41b_het_han_chi_thu_lo_qua_han()
    {
        var het = LoyaltyTestKit.Lot(12.5m, LoyaltyTestKit.Now.AddDays(-1));
        var con = LoyaltyTestKit.Lot(7m, LoyaltyTestKit.Now.AddDays(1));
        var khong = LoyaltyTestKit.Lot(9m);

        Assert.Equal(12.5m, het.ExpireRemaining(LoyaltyTestKit.Now));
        Assert.Equal(0m, het.RemainingAmount);
        Assert.Equal(0m, het.ExpireRemaining(LoyaltyTestKit.Now)); // idempotent
        Assert.Equal(0m, con.ExpireRemaining(LoyaltyTestKit.Now));
        Assert.Equal(0m, khong.ExpireRemaining(LoyaltyTestKit.Now));
    }

    /// <summary>
    /// TC-19 (BR-001, NFR-004): chỉ `decimal` cho thuộc tính điểm/tiền; **0** `double`/`float` ở mọi thuộc tính/tham số công khai
    /// của assembly Loyalty.Domain. (`PointExpiryDays` là **số ngày**, không phải điểm — loại trừ có chú thích.)
    /// </summary>
    [Fact]
    public void TC19_khong_double_float_va_truong_diem_tien_chi_decimal()
    {
        var asm = typeof(LoyaltyAccount).Assembly;
        var kieuCam = new[] { typeof(double), typeof(float), typeof(double?), typeof(float?) };
        var sai = new List<string>();

        foreach (var t in asm.GetTypes())
        {
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (kieuCam.Contains(p.PropertyType))
                    sai.Add($"{t.Name}.{p.Name}:{p.PropertyType.Name}");
                var ten = p.Name;
                var laTruongDiem = (ten.Contains("Point", StringComparison.Ordinal) || ten.Contains("Amount", StringComparison.Ordinal))
                    && ten != "PointExpiryDays" && ten != "MaxRedeemPercentOfOrder";
                if (laTruongDiem && p.PropertyType != typeof(decimal) && p.PropertyType != typeof(decimal?))
                    sai.Add($"{t.Name}.{p.Name}:{p.PropertyType.Name} (điểm/tiền phải decimal)");
            }
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (kieuCam.Contains(m.ReturnType))
                    sai.Add($"{t.Name}.{m.Name}() trả {m.ReturnType.Name}");
                sai.AddRange(m.GetParameters().Where(a => kieuCam.Contains(a.ParameterType)).Select(a => $"{t.Name}.{m.Name}({a.Name}:{a.ParameterType.Name})"));
            }
        }

        Assert.Empty(sai);
        Assert.Contains(asm.GetTypes(), t => t.GetProperties().Any(p => p.PropertyType == typeof(decimal))); // quét thật, không rỗng
    }

    /// <summary>Khoá phân tán (arch §6.2): một khuôn, KHÔNG tiền tố `ecommerce:`, host = "host", kỳ `yyyy-MM-dd`.</summary>
    [Fact]
    public void LockKeys_dung_bang_arch_6_2_va_khong_tien_to_ecommerce()
    {
        var t = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var c = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var d = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var r = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var ky = new DateOnly(2026, 12, 12);

        Assert.Equal($"loyalty:redeem:{t}:{c}", LoyaltyConsts.LockKeys.Redeem(t, c));
        Assert.Equal($"loyalty:account:{t}:{c}", LoyaltyConsts.LockKeys.Account(t, c));
        Assert.Equal($"loyalty:void:{t}:{c}:{r}", LoyaltyConsts.LockKeys.Void(t, c, r));
        Assert.Equal($"loyalty:reverse:{t}:{c}:{d}:{r}", LoyaltyConsts.LockKeys.Reverse(t, c, d, r));
        Assert.Equal($"loyalty:expire-job:{t}:2026-12-12", LoyaltyConsts.LockKeys.ExpireJob(t, ky));
        Assert.Equal("loyalty:orphan-reconcile:host:2026-12-12", LoyaltyConsts.LockKeys.OrphanReconcile(null, ky));
        Assert.Equal($"loyalty:redeem:host:{c}", LoyaltyConsts.LockKeys.Redeem(null, c));
        Assert.DoesNotContain("ecommerce:", LoyaltyConsts.LockKeys.Redeem(null, c));
    }

    /// <summary>Mã lỗi: đủ `0001…0017` trừ `0007` (giữ chỗ, không phát); không trùng; đúng tiền tố.</summary>
    [Fact]
    public void ErrorCodes_du_0001_den_0017_tru_0007_khong_trung()
    {
        var mong = Enumerable.Range(1, 17).Where(i => i != 7).Select(i => $"eCommerce:Loyalty:{i:0000}").ToArray();

        Assert.Equal(mong.OrderBy(x => x), LoyaltyErrorCodes.All.OrderBy(x => x));
        Assert.Equal(LoyaltyErrorCodes.All.Count, LoyaltyErrorCodes.All.Distinct().Count());
        var hang = typeof(LoyaltyErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToList();
        Assert.Equal(mong.OrderBy(x => x), hang.OrderBy(x => x));
    }

    /// <summary>B2: giá trị enum lưu DB đúng dải SRS §5.2 — chỉ thêm ở cuối.</summary>
    [Fact]
    public void Enums_giu_nguyen_gia_tri_luu_DB()
    {
        Assert.Equal(new[] { 0, 1, 2 }, Enum.GetValues<LoyaltyAccountStatus>().Select(v => (int)v).ToArray());
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, Enum.GetValues<LoyaltyLedgerEntryType>().Select(v => (int)v).ToArray());
        Assert.Equal(new[] { 0, 1, 2, 3 }, Enum.GetValues<LoyaltyRedemptionStatus>().Select(v => (int)v).ToArray());
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, Enum.GetValues<LoyaltyAdjustmentStatus>().Select(v => (int)v).ToArray());
        Assert.Equal(LoyaltyLedgerEntryType.Adjust, (LoyaltyLedgerEntryType)5);
    }

    /// <summary>TC-42 (BR-015): rule không phân biệt kênh — `LoyaltyProgramRule` KHÔNG có `ChannelCode`; đúng 10 cột dữ liệu.</summary>
    [Fact]
    public void TC42_rule_khong_co_ChannelCode_va_dung_10_cot_du_lieu()
    {
        var cot = typeof(LoyaltyProgramRule).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(p => p.Name).OrderBy(n => n).ToArray();

        Assert.DoesNotContain("ChannelCode", cot);
        Assert.Equal(new[] { "EarningRate", "EffectiveFrom", "EffectiveTo", "IsActive", "MaxRedeemPercentOfOrder", "MinRedeemAmount", "Name", "PointExpiryDays", "TenantId" }
            .OrderBy(n => n), cot); // + Id (kế thừa) = 10 cột
    }
}

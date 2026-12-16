using System.Reflection;
using Volo.Abp;
using Xunit;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` — ca QA bổ sung (phiên N223) sau khi đối chiếu bản nháp của `be` với SRS: lấp chỗ assert yếu/thiếu
/// (`Closed` ⇒ `0009`, biên ngưỡng duyệt, huỷ yêu cầu hợp lệ, dấu `0`, hành vi `0015` ở `T &lt; 0`/`T == 0`, quét `TC-19` đủ 3 assembly,
/// không `ChannelCode` ở hàm tính điểm `TC-42`, ctor validate).
/// </summary>
public class LoyaltyQaGapTests
{
    private static BusinessException Nem(Action a) => Assert.Throws<BusinessException>(a);

    /// <summary>TC-08 (BR-011): `Closed` cũng ⇒ `0009` cho cả cộng và tiêu (SRS §6.2 `0009` "Suspended/Closed").</summary>
    [Fact]
    public void TC08b_tai_khoan_Closed_thi_nem_0009_ca_cong_va_tieu()
    {
        var account = LoyaltyTestKit.Account();
        account.Close(unusedPoints: 0m, hasPendingAdjustment: false);

        var cong = Nem(() => LoyaltyEarningFactory.Earn(account, LoyaltyTestKit.Rule(), 5m, 5m, LoyaltyConsts.ReferenceTypes.Order, "o-9",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now));
        var tieu = Nem(() => LoyaltyRedemption.Begin(Guid.NewGuid(), account, 5m, "key-9", Guid.NewGuid(), null, LoyaltyTestKit.Now));

        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, cong.Code);
        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, tieu.Code);
    }

    /// <summary>TC-08 (BR-011): sau khi `Reactivate` thì cộng/tiêu lại được (không khoá vĩnh viễn).</summary>
    [Fact]
    public void TC08c_Reactivate_thi_cong_tieu_lai_duoc()
    {
        var account = LoyaltyTestKit.Account();
        account.Suspend("gian lan");
        account.Reactivate("da xac minh");

        var earning = LoyaltyEarningFactory.Earn(account, LoyaltyTestKit.Rule(), 5m, 5m, LoyaltyConsts.ReferenceTypes.Order, "o-10",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now);
        var tieu = LoyaltyRedemption.Begin(Guid.NewGuid(), account, 5m, "key-10", Guid.NewGuid(), null, LoyaltyTestKit.Now);

        Assert.NotNull(earning);
        Assert.Equal(LoyaltyRedemptionStatus.Pending, tieu.Status);
    }

    /// <summary>TC-11 (BR-001): thêm ca dấu `0` cho `Expire`/`VoidRedeem` (SRS §3: `Redeem`/`Expire` &lt; 0, `Earn`/`VoidRedeem` &gt; 0).</summary>
    [Theory]
    [InlineData(LoyaltyLedgerEntryType.Expire, 0)]
    [InlineData(LoyaltyLedgerEntryType.VoidRedeem, 0)]
    [InlineData(LoyaltyLedgerEntryType.Reversal, 0.01)]
    [InlineData(LoyaltyLedgerEntryType.Redeem, 0.01)]
    public void TC11d_dau_AmountDelta_sai_bo_sung_thi_nem_0013(LoyaltyLedgerEntryType type, double delta)
    {
        var ex = Nem(() => LoyaltyPointLedgerEntry.EnsureSign(type, (decimal)delta));
        Assert.Equal("eCommerce:Loyalty:0013", ex.Code);
    }

    /// <summary>TC-11 (BR-001): factory cộng điểm chỉ nhận `Earn`/`Adjust`; kiểu khác (vd `Redeem`) ⇒ `0013`; `Adjust (+)` tạo lô.</summary>
    [Fact]
    public void TC11e_factory_cong_diem_chi_nhan_Earn_va_Adjust_va_Adjust_cong_tao_lo()
    {
        var account = LoyaltyTestKit.Account();

        var sai = Nem(() => LoyaltyEarningFactory.Earn(account, LoyaltyTestKit.Rule(), 5m, 5m, LoyaltyConsts.ReferenceTypes.Order, "o-11",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now, LoyaltyLedgerEntryType.Redeem));
        var adjust = LoyaltyEarningFactory.Earn(account, LoyaltyTestKit.Rule(expiryDays: 30), 100m, 100m, LoyaltyConsts.ReferenceTypes.Adjustment, "adj-1",
            Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now, LoyaltyLedgerEntryType.Adjust);

        Assert.Equal(LoyaltyErrorCodes.InvalidLedgerSign, sai.Code);
        Assert.NotNull(adjust);
        Assert.Equal(LoyaltyLedgerEntryType.Adjust, adjust!.Entry.EntryType);
        Assert.Equal(100m, adjust.Lot.RemainingAmount); // TC-50(a): Adjust (+) ⇒ 1 lô
        Assert.Equal(LoyaltyTestKit.Now.AddDays(30), adjust.Lot.ExpiresAtUtc);
        Assert.Equal(adjust.Entry.Id, adjust.Lot.SourceLedgerEntryId);
    }

    /// <summary>TC-50(b) (BR-024): `Adjust (−)` giảm lô theo thứ tự tất định; `Σ lô &lt; 30` ⇒ về 0, không ném, Shortfall &gt; 0.</summary>
    [Fact]
    public void TC50b_Adjust_tru_giam_lo_tat_dinh_va_thieu_thi_ve_0_khong_nem()
    {
        var som = LoyaltyTestKit.Lot(20m, LoyaltyTestKit.Now.AddDays(5));
        var muon = LoyaltyTestKit.Lot(50m, LoyaltyTestKit.Now.AddDays(50));
        var lots = new[] { muon, som };

        var kq = LoyaltyLotAllocator.ReduceForReversal(lots, 30m, originEarnEntryId: null);

        Assert.Equal(new[] { som.Id, muon.Id }, kq.Items.Select(i => i.LotId).ToArray());
        Assert.Equal(30m, kq.Reduced);
        Assert.Equal(40m, lots.Sum(l => l.RemainingAmount)); // Σ giảm đúng 30 (§8.1 #11)

        var het = LoyaltyLotAllocator.ReduceForReversal(lots, 100m, null);
        Assert.Equal(40m, het.Reduced);
        Assert.Equal(60m, het.Shortfall);
        Assert.All(lots, l => Assert.Equal(0m, l.RemainingAmount));
    }

    /// <summary>TC-38 (BR-024): biên ngưỡng — `|amount| = ngưỡng` ⇒ tự áp; `-1001` (âm) cũng vượt ngưỡng theo trị tuyệt đối.</summary>
    [Fact]
    public void TC38b_bien_nguong_dung_tri_tuyet_doi_va_bang_nguong_la_tu_ap()
    {
        var a = LoyaltyTestKit.Account();

        var bang = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 1000m, "bu", "TCK-6", Guid.NewGuid(), 1000m, LoyaltyTestKit.Now);
        var amVuot = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, -1001m, "tru", "TCK-7", Guid.NewGuid(), 1000m, LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyAdjustmentStatus.Applied, bang.Status);
        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, amVuot.Status);
        Assert.Null(amVuot.AppliedAtUtc);
    }

    /// <summary>TC-40 (BR-024): ngưỡng trống ⇒ KỂ CẢ điều chỉnh rất nhỏ cũng phải duyệt; số điều chỉnh bằng 0 ⇒ `0013`.</summary>
    [Fact]
    public void TC40b_nguong_trong_dieu_chinh_nho_van_cho_duyet_va_so_0_bi_chan()
    {
        var a = LoyaltyTestKit.Account();

        var nho = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 0.01m, "bu", "TCK-8", Guid.NewGuid(), null, LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, nho.Status);
        Assert.Equal(LoyaltyErrorCodes.InvalidLedgerSign,
            Nem(() => LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 0m, "bu", "TCK-9", Guid.NewGuid(), 10m, LoyaltyTestKit.Now)).Code);
    }

    /// <summary>TC-39 (BR-024): `Cancel` hợp lệ từ `PendingApproval` và từ `Approved`; sau đó là trạng thái hấp thụ (`0016`).</summary>
    [Fact]
    public void TC39d_huy_hop_le_tu_PendingApproval_va_Approved_roi_hap_thu()
    {
        var a = LoyaltyTestKit.Account();
        var cho = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 5m, "bu", "TCK-10", Guid.NewGuid(), null, LoyaltyTestKit.Now);
        var daDuyet = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 5m, "bu", "TCK-11", Guid.NewGuid(), null, LoyaltyTestKit.Now);
        daDuyet.Approve(Guid.NewGuid(), requireDifferentUser: false, LoyaltyTestKit.Now);

        cho.Cancel("khach rut yeu cau", LoyaltyTestKit.Now);
        daDuyet.Cancel("sai ma phieu", LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyAdjustmentStatus.Cancelled, cho.Status);
        Assert.Equal(LoyaltyAdjustmentStatus.Cancelled, daDuyet.Status);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => cho.Approve(Guid.NewGuid(), false, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => daDuyet.MarkApplied(LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => cho.Cancel("lan nua", LoyaltyTestKit.Now)).Code);
    }

    /// <summary>TC-39 (BR-024): `Reject` cũng chịu guard người duyệt ≠ người tạo khi Setting bật; tắt Setting thì cùng người được.</summary>
    [Fact]
    public void TC39e_Reject_chiu_guard_nguoi_duyet_khac_nguoi_tao()
    {
        var nguoiTao = Guid.NewGuid();
        var r1 = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 5m, "bu", "TCK-12", nguoiTao, null, LoyaltyTestKit.Now);
        var r2 = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 5m, "bu", "TCK-13", nguoiTao, null, LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r1.Reject(nguoiTao, requireDifferentUser: true, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, r1.Status);
        r2.Reject(nguoiTao, requireDifferentUser: false, LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyAdjustmentStatus.Rejected, r2.Status);
    }

    /// <summary>
    /// SRS §6.2 `0015` MƠ HỒ ở `T &lt; 0` (đầu vào vừa "T ≤ 0 ⇒ no-op" vừa "T &lt; 0 ⇒ NÉM"). Hành vi `be` được GHIM LẠI để không trôi:
    /// `E ≤ 0` ⇒ 0 (xét trước); `T &lt; 0` ⇒ NÉM; `T == 0` ⇒ 0 (kể cả `V &gt; 0`). Xem `openQuestions` của báo cáo N223.
    /// </summary>
    [Theory]
    [InlineData(0, -1, 0, 0)]      // E = 0 xét trước T < 0 ⇒ 0
    [InlineData(-5, -1, 0, 0)]     // E < 0 xét trước T < 0 ⇒ 0
    [InlineData(25, 0, 100, 0)]    // T == 0 ⇒ 0 trước cả V > T
    public void TC31c_ghim_hanh_vi_E_khong_duong_va_T_bang_0_xet_truoc_0015(double e, double t, double v, double vTruoc)
        => Assert.Equal(0m, LoyaltyPointsCalculator.ComputeReturnPoints((decimal)e, (decimal)t, (decimal)v, (decimal)vTruoc));

    /// <summary>TC-31 (BR-021): `V == T` và `V == V_trước` đều HỢP LỆ (không ném); `V == V_trước` ⇒ 0 điểm.</summary>
    [Fact]
    public void TC31d_bien_V_bang_T_va_V_bang_Vtruoc_khong_nem()
    {
        Assert.Equal(25m, LoyaltyPointsCalculator.ComputeReturnPoints(25m, 300_000m, 300_000m, 0m));
        Assert.Equal(0m, LoyaltyPointsCalculator.ComputeReturnPoints(25m, 300_000m, 100_000m, 100_000m));
    }

    /// <summary>
    /// TC-19 (BR-001, NFR-004): quét ĐỦ ba assembly Loyalty (Domain + Application.Contracts [chứa ETO/DTO] + Application) —
    /// không `double`/`float` ở thuộc tính/trả về/tham số công khai; thuộc tính tên chứa `Point`/`Amount` phải `decimal`.
    /// </summary>
    [Fact]
    public void TC19b_quet_du_ba_assembly_khong_double_float_va_diem_chi_decimal()
    {
        var assemblies = new[]
        {
            typeof(LoyaltyAccount).Assembly,
            typeof(Contracts.LoyaltyApplicationContractsModule).Assembly,
            typeof(LoyaltyApplicationModule).Assembly
        };
        var kieuCam = new[] { typeof(double), typeof(float), typeof(double?), typeof(float?) };
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var sai = new List<string>();

        foreach (var asm in assemblies)
        {
            foreach (var t in asm.GetTypes())
            {
                foreach (var p in t.GetProperties(flags))
                {
                    if (kieuCam.Contains(p.PropertyType))
                        sai.Add($"{t.FullName}.{p.Name}:{p.PropertyType.Name}");
                    var laDiem = (p.Name.Contains("Point", StringComparison.Ordinal) || p.Name.Contains("Amount", StringComparison.Ordinal))
                        && p.Name != "PointExpiryDays" && p.Name != "MaxRedeemPercentOfOrder";
                    if (laDiem && p.PropertyType != typeof(decimal) && p.PropertyType != typeof(decimal?))
                        sai.Add($"{t.FullName}.{p.Name}:{p.PropertyType.Name} (điểm/tiền phải decimal)");
                }

                foreach (var m in t.GetMethods(flags))
                {
                    if (kieuCam.Contains(m.ReturnType))
                        sai.Add($"{t.FullName}.{m.Name}() trả {m.ReturnType.Name}");
                    sai.AddRange(m.GetParameters().Where(a => kieuCam.Contains(a.ParameterType))
                        .Select(a => $"{t.FullName}.{m.Name}({a.Name}:{a.ParameterType.Name})"));
                }
            }
        }

        Assert.Empty(sai);
    }

    /// <summary>TC-42 (BR-015): hàm tính điểm KHÔNG nhận kênh — chữ ký chỉ `(Money, LoyaltyProgramRule)` ⇒ cùng đầu vào, cùng điểm.</summary>
    [Fact]
    public void TC42b_ham_tinh_diem_khong_nhan_kenh()
    {
        var tham = typeof(LoyaltyPointsCalculator).GetMethod(nameof(LoyaltyPointsCalculator.CalculateEarn))!.GetParameters();
        var rule = LoyaltyTestKit.Rule();

        Assert.Equal(2, tham.Length);
        Assert.DoesNotContain(tham, p => p.Name!.Contains("channel", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(LoyaltyPointsCalculator.CalculateEarn(LoyaltyTestKit.Vnd(250_000m), rule),
            LoyaltyPointsCalculator.CalculateEarn(LoyaltyTestKit.Vnd(250_000m), rule));
    }

    /// <summary>BR-015: tham số chính sách ở dữ liệu — ctor rule chặn giá trị phi lý (không hard-code ở nơi khác).</summary>
    [Fact]
    public void BR015_ctor_rule_chan_gia_tri_phi_ly()
    {
        var tu = new DateOnly(2026, 1, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoyaltyProgramRule(Guid.NewGuid(), "r", -0.1m, 0m, 50, null, tu));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoyaltyProgramRule(Guid.NewGuid(), "r", 0.1m, 0m, 101, null, tu));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LoyaltyProgramRule(Guid.NewGuid(), "r", 0.1m, 0m, 50, 0, tu));
        Assert.Throws<ArgumentException>(() => new LoyaltyProgramRule(Guid.NewGuid(), "r", 0.1m, 0m, 50, null, tu, tu));
        Assert.Throws<ArgumentException>(() => new LoyaltyProgramRule(Guid.NewGuid(), " ", 0.1m, 0m, 50, null, tu));
    }

    /// <summary>BR-011: tài khoản không có khách ⇒ `0008` (thiếu tham chiếu).</summary>
    [Fact]
    public void BR011_tai_khoan_thieu_CustomerId_thi_nem_0008()
        => Assert.Equal(LoyaltyErrorCodes.MissingReference, Nem(() => new LoyaltyAccount(Guid.NewGuid(), null, Guid.Empty)).Code);

    /// <summary>TC-26 (BR-016): void đảo lô tiêu — redemption `Voided` cùng lúc lô hoàn; lịch sử `Consumption` KHÔNG bị xoá/đổi.</summary>
    [Fact]
    public void TC26b_void_giu_nguyen_consumption_lich_su()
    {
        var lot = LoyaltyTestKit.Lot(50m, LoyaltyTestKit.Now.AddDays(10));
        var r = LoyaltyRedemption.Begin(Guid.NewGuid(), LoyaltyTestKit.Account(), 30m, "k-26", Guid.NewGuid(), null, LoyaltyTestKit.Now);
        var phanBo = LoyaltyLotAllocator.AllocateRedeem(new[] { lot }, 30m, LoyaltyTestKit.Now);
        var cons = phanBo.Select(p => new LoyaltyPointConsumption(Guid.NewGuid(), null, r.Id, p.LotId, p.Amount)).ToList();
        r.MarkApplied(20m, LoyaltyTestKit.Now);

        r.MarkVoided("Void", LoyaltyTestKit.Now);
        LoyaltyLotAllocator.RestoreRedeem(new[] { lot }, cons);

        Assert.Equal(LoyaltyRedemptionStatus.Voided, r.Status);
        Assert.Equal(50m, lot.RemainingAmount);
        Assert.Single(cons);
        Assert.Equal(30m, cons[0].Amount); // bản ghi tiêu cũ nguyên vẹn
    }
}

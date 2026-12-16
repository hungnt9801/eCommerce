using Volo.Abp;
using Xunit;

namespace eCommerce.Loyalty.Tests;

/// <summary>`LOY-001` — máy trạng thái NÉM lỗi (TC-09…TC-11, TC-24, TC-38…TC-40; BR-011, quy ước #11).</summary>
public class LoyaltyStateMachineTests
{
    private static BusinessException Nem(Action a) => Assert.Throws<BusinessException>(a);

    private static LoyaltyRedemption Moi(LoyaltyAccount? account = null)
        => LoyaltyRedemption.Begin(Guid.NewGuid(), account ?? LoyaltyTestKit.Account(), 100m, "key-1", Guid.NewGuid(), null, LoyaltyTestKit.Now);

    private static LoyaltyRedemption DaApplied()
    {
        var r = Moi();
        r.MarkApplied(40m, LoyaltyTestKit.Now);
        return r;
    }

    /// <summary>TC-09 (BR-011): `Applied → Applied`, `Voided → Applied` ⇒ NÉM 0010.</summary>
    [Fact]
    public void TC09_chuyen_trang_thai_lo_tieu_sai_thi_nem_0010()
    {
        var applied = DaApplied();
        Assert.Equal("eCommerce:Loyalty:0010", Nem(() => applied.MarkApplied(1m, LoyaltyTestKit.Now)).Code);

        var voided = DaApplied();
        voided.MarkVoided("Void", LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyRedemptionStatus.Voided, voided.Status);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => voided.MarkApplied(1m, LoyaltyTestKit.Now)).Code);
        // Trạng thái hấp thụ: Voided/Rejected không đi đâu nữa.
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => voided.MarkVoided("again", LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => voided.MarkRejected()).Code);

        var rejected = Moi();
        rejected.MarkRejected();
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => rejected.MarkApplied(1m, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => rejected.MarkVoided("x", LoyaltyTestKit.Now)).Code);
    }

    [Fact]
    public void TC09b_Pending_khong_void_duoc_va_Applied_khong_bao_gio_Expired()
    {
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => Moi().MarkVoided("x", LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => DaApplied().MarkExpired()).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, Nem(() => Moi().MarkExpired()).Code);
    }

    [Fact]
    public void TC09c_void_khong_ly_do_thi_nem_0008_va_trang_thai_khong_doi()
    {
        var applied = DaApplied();

        Assert.Equal(LoyaltyErrorCodes.MissingReference, Nem(() => applied.MarkVoided(" ", LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyRedemptionStatus.Applied, applied.Status);
    }

    [Fact]
    public void TC09d_void_hop_le_ghi_ly_do_va_thoi_diem()
    {
        var r = DaApplied();

        r.MarkVoided("OrphanReconcile", LoyaltyTestKit.Now.AddHours(1));

        Assert.Equal(LoyaltyRedemptionStatus.Voided, r.Status);
        Assert.Equal("OrphanReconcile", r.VoidReason);
        Assert.Equal(LoyaltyTestKit.Now.AddHours(1), r.VoidedAtUtc);
    }

    /// <summary>TC-24 (BR-013): thiếu khoá idempotency ⇒ NÉM 0006, không tạo lô tiêu.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TC24_thieu_idempotency_key_thi_nem_0006(string? key)
    {
        var ex = Nem(() => LoyaltyRedemption.Begin(Guid.NewGuid(), LoyaltyTestKit.Account(), 10m, key!, Guid.NewGuid(), null, LoyaltyTestKit.Now));
        Assert.Equal("eCommerce:Loyalty:0006", ex.Code);
    }

    [Fact]
    public void TC24b_tieu_khong_duong_0003_va_mot_nguon_chung_tu()
    {
        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount,
            Nem(() => LoyaltyRedemption.Begin(Guid.NewGuid(), LoyaltyTestKit.Account(), 0m, "k", null, null, LoyaltyTestKit.Now)).Code);
        Assert.Throws<ArgumentException>(() =>
            LoyaltyRedemption.Begin(Guid.NewGuid(), LoyaltyTestKit.Account(), 5m, "k", Guid.NewGuid(), Guid.NewGuid(), LoyaltyTestKit.Now));
    }

    /// <summary>TC-10 (BR-011): `Closed → Active` ⇒ 0011; đóng khi còn điểm ⇒ 0012.</summary>
    [Fact]
    public void TC10_chuyen_trang_thai_tai_khoan_sai_thi_nem_0011_va_dong_khi_con_diem_thi_0012()
    {
        var closed = LoyaltyTestKit.Account();
        closed.Close(unusedPoints: 0m, hasPendingAdjustment: false);
        Assert.Equal(LoyaltyAccountStatus.Closed, closed.Status);
        Assert.Equal("eCommerce:Loyalty:0011", Nem(() => closed.Reactivate("mo lai")).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAccountTransition, Nem(() => closed.Suspend("x")).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAccountTransition, Nem(() => closed.Close(0m, false)).Code);

        var conDiem = LoyaltyTestKit.Account();
        Assert.Equal("eCommerce:Loyalty:0012", Nem(() => conDiem.Close(10.5m, false)).Code);
        Assert.Equal(LoyaltyErrorCodes.AccountHasUnusedPoints, Nem(() => conDiem.Close(0m, hasPendingAdjustment: true)).Code);
        Assert.Equal(LoyaltyAccountStatus.Active, conDiem.Status);
    }

    [Fact]
    public void TC10b_Suspend_Reactivate_can_ly_do_va_dung_nguon()
    {
        var a = LoyaltyTestKit.Account();

        Assert.Equal(LoyaltyErrorCodes.InvalidAccountTransition, Nem(() => a.Suspend("")).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAccountTransition, Nem(() => a.Reactivate("x")).Code); // Active → Active
        a.Suspend("gian lan");
        Assert.Equal(LoyaltyErrorCodes.InvalidAccountTransition, Nem(() => a.Suspend("lan nua")).Code);
        a.Reactivate("da xac minh");
        Assert.Equal(LoyaltyAccountStatus.Active, a.Status);
        a.Suspend("lai");
        a.Close(0m, false); // Suspended → Closed hợp lệ
        Assert.Equal(LoyaltyAccountStatus.Closed, a.Status);
    }

    /// <summary>TC-11 (BR-001): dấu `AmountDelta` sai với `EntryType` ⇒ NÉM 0013.</summary>
    [Theory]
    [InlineData(LoyaltyLedgerEntryType.Earn, -5)]
    [InlineData(LoyaltyLedgerEntryType.Earn, 0)]
    [InlineData(LoyaltyLedgerEntryType.VoidRedeem, -1)]
    [InlineData(LoyaltyLedgerEntryType.Redeem, 5)]
    [InlineData(LoyaltyLedgerEntryType.Redeem, 0)]
    [InlineData(LoyaltyLedgerEntryType.Expire, 3)]
    [InlineData(LoyaltyLedgerEntryType.Reversal, 1)]
    [InlineData(LoyaltyLedgerEntryType.Adjust, 0)]
    public void TC11_dau_AmountDelta_sai_thi_nem_0013(LoyaltyLedgerEntryType type, double delta)
    {
        var ex = Nem(() => Tao(type, (decimal)delta));
        Assert.Equal("eCommerce:Loyalty:0013", ex.Code);
    }

    [Theory]
    [InlineData(LoyaltyLedgerEntryType.Earn, 5)]
    [InlineData(LoyaltyLedgerEntryType.VoidRedeem, 5)]
    [InlineData(LoyaltyLedgerEntryType.Redeem, -5)]
    [InlineData(LoyaltyLedgerEntryType.Expire, -5)]
    [InlineData(LoyaltyLedgerEntryType.Reversal, -5)]
    [InlineData(LoyaltyLedgerEntryType.Reversal, 0)] // ca kẹp 0 (D-167)
    [InlineData(LoyaltyLedgerEntryType.Adjust, 5)]
    [InlineData(LoyaltyLedgerEntryType.Adjust, -5)]
    public void TC11b_dau_hop_le_ghi_duoc(LoyaltyLedgerEntryType type, double delta)
    {
        var e = Tao(type, (decimal)delta);
        Assert.Equal((decimal)delta, e.AmountDelta);
        Assert.Equal(type, e.EntryType);
    }

    [Fact]
    public void TC11c_BalanceAfter_lech_Customer_Points_thi_nem_0014_va_khong_am()
    {
        Assert.Equal(LoyaltyErrorCodes.BalanceMismatch, Nem(() => LoyaltyPointLedgerEntry.EnsureBalanceMatches(10m, 10.01m)).Code);
        LoyaltyPointLedgerEntry.EnsureBalanceMatches(10m, 10m);
        Assert.Equal(LoyaltyErrorCodes.BalanceMismatch,
            Nem(() => LoyaltyPointLedgerEntry.Create(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
                LoyaltyLedgerEntryType.Earn, 5m, -1m, LoyaltyConsts.ReferenceTypes.Order, "o", null, LoyaltyTestKit.Now)).Code);
    }

    /// <summary>TC-21 (phần domain): ledger KHÔNG có đường sửa — 0 setter public, 0 method public thay đổi trạng thái.</summary>
    [Fact]
    public void TC21_ledger_append_only_o_domain_khong_setter_va_khong_method_sua()
    {
        var type = typeof(LoyaltyPointLedgerEntry);

        Assert.All(type.GetProperties().Where(p => p.DeclaringType == type),
            p => Assert.True(p.SetMethod is null || !p.SetMethod.IsPublic, $"{p.Name} có setter public"));
        var methods = type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName).ToList();
        Assert.Empty(methods);
    }

    /// <summary>TC-38 (BR-024): ngưỡng 1.000, điều chỉnh 1.001 ⇒ `PendingApproval`.</summary>
    [Fact]
    public void TC38_dieu_chinh_vuot_nguong_thi_cho_duyet_va_tu_dong_khi_trong_nguong()
    {
        var a = LoyaltyTestKit.Account();

        var vuot = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, 1001m, "bu diem", "TCK-1", Guid.NewGuid(), 1000m, LoyaltyTestKit.Now);
        var trong = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), a, -1000m, "tru diem", "TCK-2", Guid.NewGuid(), 1000m, LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, vuot.Status);
        Assert.Null(vuot.AppliedAtUtc);
        Assert.Equal(LoyaltyAdjustmentStatus.Applied, trong.Status);
    }

    /// <summary>TC-40 (BR-024): ngưỡng TRỐNG ⇒ mọi điều chỉnh phải duyệt (fail-closed).</summary>
    [Fact]
    public void TC40_nguong_trong_thi_moi_dieu_chinh_phai_duyet()
    {
        var r = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 1m, "bu", "TCK-3", Guid.NewGuid(), null, LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, r.Status);
    }

    /// <summary>TC-39 (BR-024): duyệt ⇒ `Applied`; duyệt lại ⇒ NÉM 0016. Thiếu reason/ticket ⇒ 0017; người duyệt trùng người tạo ⇒ 0016.</summary>
    [Fact]
    public void TC39_duyet_roi_ap_dung_va_duyet_lai_thi_nem_0016()
    {
        var nguoiTao = Guid.NewGuid();
        var r = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 50m, "bu", "TCK-4", nguoiTao, null, LoyaltyTestKit.Now);

        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Approve(nguoiTao, requireDifferentUser: true, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.MarkApplied(LoyaltyTestKit.Now)).Code); // chưa duyệt
        r.Approve(Guid.NewGuid(), requireDifferentUser: true, LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyAdjustmentStatus.Approved, r.Status);
        Assert.Equal("eCommerce:Loyalty:0016", Nem(() => r.Approve(Guid.NewGuid(), false, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Reject(Guid.NewGuid(), false, LoyaltyTestKit.Now)).Code);

        r.MarkApplied(LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyAdjustmentStatus.Applied, r.Status);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.MarkApplied(LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Cancel("x", LoyaltyTestKit.Now)).Code);
    }

    [Theory]
    [InlineData("", "TCK")]
    [InlineData("ly do", "")]
    [InlineData(null, null)]
    public void TC39b_thieu_ly_do_hoac_ma_phieu_thi_nem_0017(string? reason, string? ticket)
    {
        var ex = Nem(() => LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 5m, reason!, ticket!, Guid.NewGuid(), 10m, LoyaltyTestKit.Now));
        Assert.Equal("eCommerce:Loyalty:0017", ex.Code);
    }

    [Fact]
    public void TC39c_huy_yeu_cau_can_ly_do_va_Rejected_la_hap_thu()
    {
        var r = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), LoyaltyTestKit.Account(), 5m, "bu", "TCK-5", Guid.NewGuid(), null, LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Cancel("", LoyaltyTestKit.Now)).Code);
        r.Reject(Guid.NewGuid(), false, LoyaltyTestKit.Now);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Approve(Guid.NewGuid(), false, LoyaltyTestKit.Now)).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, Nem(() => r.Cancel("x", LoyaltyTestKit.Now)).Code);
    }

    private static LoyaltyPointLedgerEntry Tao(LoyaltyLedgerEntryType type, decimal delta)
        => LoyaltyPointLedgerEntry.Create(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), type, delta, 10m,
            LoyaltyConsts.ReferenceTypes.Order, "ref-1", null, LoyaltyTestKit.Now);
}

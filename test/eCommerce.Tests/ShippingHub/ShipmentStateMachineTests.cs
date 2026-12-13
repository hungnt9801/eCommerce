using System.Reflection;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2d` (phiên `N237`, vai `qa`) — **máy trạng thái giai đoạn TẠO** (§3.1/§3.2, <c>BR-SHP-001-0xx</c> "máy trạng thái NÉM", <c>0104</c>/<c>0105</c>):
/// <see cref="ShipmentStateMachine"/> (6 cạnh, 13 × 13 cặp) và các hàm đổi trạng thái của <see cref="Shipment"/> (<c>ApplyCreateSubmitting/Succeeded/Failed/Cancel</c>, <c>CoTheHuy</c>).
/// Ánh xạ SRS: <c>TC-20</c> (huỷ sau khi hãng đã lấy hàng ⇒ <c>0105</c>), <c>TC-51</c> (không huỷ <c>Submitting</c>), <c>TC-06</c>/<c>TC-12</c> (mã chỉ vào <c>Shipment</c> ở cạnh Created),
/// <c>BR-022</c> (retry cùng <c>Shipment</c> KHÔNG đổi <c>ClientOrderCode</c>/<c>Generation</c>). Quyết định <c>decider</c> Q3 (TẠM CHỐT): <c>CoTheHuy</c> fail-closed.
/// Trạng thái ngoài giai đoạn TẠO (<c>PickedUp…</c>) và <c>LastProviderEventAtUtc</c>/<c>PendingConfirmStatus</c> do <c>SHP-002</c> ghi ⇒ test đặt bằng reflection (setter private).
/// </summary>
public class ShipmentStateMachineTests
{
    private static readonly DateTime Moc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    private static Shipment NewDraft(int generation = 1, string? clientOrderCode = null)
    {
        var orderId = Guid.NewGuid();
        return new Shipment(Guid.NewGuid(), tenantId: null, orderId, "DH-001", generation, "pos", "ghn",
            clientOrderCode ?? ShipmentCodes.TaoClientOrderCode(orderId, generation), codAmount: 250000m, codCurrency: "VND", Moc);
    }

    private static void Dat(Shipment s, string thuocTinh, object? giaTri)
        => typeof(Shipment).GetProperty(thuocTinh, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, giaTri);

    private static Shipment O(ShipmentStatus status)
    {
        var s = NewDraft();
        Dat(s, nameof(Shipment.Status), status);
        return s;
    }

    private static Shipment DangSubmitting()
    {
        var s = NewDraft();
        s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
        return s;
    }

    private static Shipment DaCreated()
    {
        var s = DangSubmitting();
        s.ApplyCreateSucceeded("GHN-1", 25000m, "VND");
        return s;
    }

    private static string MaLoi(BusinessException ex) => ex.Code ?? "(null)";

    private static void Nem0105(Action hanhDong)
        => Assert.Equal(ShippingHubErrorCodes.InvalidStatusTransition, MaLoi(Assert.Throws<BusinessException>(hanhDong)));

    // ═════════════════════════ ShipmentStateMachine — 6 cạnh, NÉM 0105 ═════════════════════════

    private static readonly (ShipmentStatus From, ShipmentStatus To)[] SauCanh =
    {
        (ShipmentStatus.Draft, ShipmentStatus.Submitting),
        (ShipmentStatus.SubmitFailed, ShipmentStatus.Submitting),
        (ShipmentStatus.Submitting, ShipmentStatus.Created),
        (ShipmentStatus.Submitting, ShipmentStatus.SubmitFailed),
        (ShipmentStatus.Draft, ShipmentStatus.Cancelled),
        (ShipmentStatus.Created, ShipmentStatus.Cancelled),
    };

    [Fact]
    public void SM_AllowedEdges_dung_6_canh_gõ_lai_tung_canh()
    {
        Assert.Equal(6, ShipmentStateMachine.AllowedEdges.Count);
        Assert.Equal(SauCanh.OrderBy(c => c.From).ThenBy(c => c.To), ShipmentStateMachine.AllowedEdges.OrderBy(c => c.From).ThenBy(c => c.To));
    }

    [Fact]
    public void SM_MOI_cap_13x13_chi_6_canh_hop_le_con_lai_EnsureAllowed_NEM_0105_ke_ca_tu_chuyen_ve_chinh_no()
    {
        var tatCa = Enum.GetValues<ShipmentStatus>();
        Assert.Equal(13, tatCa.Length);

        var hopLe = 0;
        foreach (var from in tatCa)
        foreach (var to in tatCa)
        {
            var mongDoi = SauCanh.Contains((from, to));
            Assert.Equal(mongDoi, ShipmentStateMachine.IsAllowed(from, to));
            if (mongDoi)
            {
                hopLe++;
                ShipmentStateMachine.EnsureAllowed(from, to);
            }
            else
            {
                var ex = Assert.Throws<BusinessException>(() => ShipmentStateMachine.EnsureAllowed(from, to));
                Assert.Equal("eCommerce:Shipping:0105", MaLoi(ex));
            }
        }

        Assert.Equal(6, hopLe);
    }

    [Fact]
    public void SM_Cancelled_la_hap_thu_va_Created_chi_di_duoc_toi_Cancelled_trong_giai_doan_TAO()
    {
        foreach (var to in Enum.GetValues<ShipmentStatus>())
            Assert.False(ShipmentStateMachine.IsAllowed(ShipmentStatus.Cancelled, to));

        Assert.Equal(new[] { ShipmentStatus.Cancelled }, Enum.GetValues<ShipmentStatus>().Where(t => ShipmentStateMachine.IsAllowed(ShipmentStatus.Created, t)));
        Assert.False(ShipmentStateMachine.IsAllowed(ShipmentStatus.Submitting, ShipmentStatus.Cancelled)); // TC-51
        Assert.False(ShipmentStateMachine.IsAllowed(ShipmentStatus.Draft, ShipmentStatus.Created));        // không nhảy cóc
        Assert.False(ShipmentStateMachine.IsAllowed(ShipmentStatus.SubmitFailed, ShipmentStatus.Created));
    }

    // ═════════════════════════ Shipment.ApplyCreateSubmitting ═════════════════════════

    [Fact]
    public void Shipment_ctor_ban_dau_Draft_Command_dem_0_va_bat_bien_khoi_tao_NEM()
    {
        var s = NewDraft();
        Assert.Equal(ShipmentStatus.Draft, s.Status);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource);
        Assert.Equal(0, s.SubmitAttemptCount);
        Assert.Null(s.ProviderTrackingCode);

        var orderId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new Shipment(Guid.NewGuid(), null, Guid.Empty, null, 1, null, "ghn", "x", 0m, "VND", Moc));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Shipment(Guid.NewGuid(), null, orderId, null, 0, null, "ghn", "x", 0m, "VND", Moc));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Shipment(Guid.NewGuid(), null, orderId, null, 1, null, "ghn", "x", -1m, "VND", Moc));
        Assert.Throws<ArgumentException>(() => new Shipment(Guid.NewGuid(), null, orderId, null, 1, null, "ghn", "x", 0m, "vnd", Moc));
        Assert.Throws<ArgumentException>(() => new Shipment(Guid.NewGuid(), null, orderId, null, 1, null, "ghn", "  ", 0m, "VND", Moc));
    }

    [Fact]
    public void TC_Submitting_Draft_den_Submitting_tang_SubmitAttemptCount_dat_Command()
    {
        var s = NewDraft();
        s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);

        Assert.Equal(ShipmentStatus.Submitting, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource);
    }

    [Fact]
    public void E7_Submitting_expectedStatus_lech_trang_thai_that_NEM_0105_va_khong_doi_gi()
    {
        var s = NewDraft();

        Nem0105(() => s.ApplyCreateSubmitting(ShipmentStatus.SubmitFailed, 5));

        Assert.Equal(ShipmentStatus.Draft, s.Status);
        Assert.Equal(0, s.SubmitAttemptCount);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.Delivered)]
    public void SM_Submitting_tu_trang_thai_ngoai_Draft_SubmitFailed_NEM_0105_du_expected_khop_trang_thai_that(ShipmentStatus tu)
    {
        var s = O(tu);

        Nem0105(() => s.ApplyCreateSubmitting(tu, 5));

        Assert.Equal(tu, s.Status);
        Assert.Equal(0, s.SubmitAttemptCount);
    }

    [Fact]
    public void E5_Submitting_tu_SubmitFailed_da_cham_tran_NEM_0104_duoi_tran_thi_di_tiep()
    {
        var chamTran = O(ShipmentStatus.SubmitFailed);
        Dat(chamTran, nameof(Shipment.SubmitAttemptCount), 5);
        var ex = Assert.Throws<BusinessException>(() => chamTran.ApplyCreateSubmitting(ShipmentStatus.SubmitFailed, 5));
        Assert.Equal(ShippingHubErrorCodes.SubmitAttemptsExceeded, MaLoi(ex));
        Assert.Equal(ShipmentStatus.SubmitFailed, chamTran.Status);
        Assert.Equal(5, chamTran.SubmitAttemptCount);

        var duoiTran = O(ShipmentStatus.SubmitFailed);
        Dat(duoiTran, nameof(Shipment.SubmitAttemptCount), 4);
        duoiTran.ApplyCreateSubmitting(ShipmentStatus.SubmitFailed, 5);
        Assert.Equal(ShipmentStatus.Submitting, duoiTran.Status);
        Assert.Equal(5, duoiTran.SubmitAttemptCount);
    }

    [Fact]
    public void Submitting_maxSubmitAttempts_nho_hon_1_la_loi_lap_trinh()
        => Assert.Throws<ArgumentOutOfRangeException>(() => NewDraft().ApplyCreateSubmitting(ShipmentStatus.Draft, 0));

    // ═════════════════════════ Shipment.ApplyCreateSucceeded / ApplyCreateFailed ═════════════════════════

    [Fact]
    public void TC06_Succeeded_Submitting_den_Created_gan_ma_phi_tien_te_sla_va_xoa_dau_vet_loi()
    {
        var s = DangSubmitting();
        s.ApplyCreateFailed("eCommerce:Shipping:0103", "lỗi tạm");
        s.ApplyCreateSubmitting(ShipmentStatus.SubmitFailed, 5);
        Assert.NotNull(s.FailureCode);
        var sla = Moc.AddDays(2);

        s.ApplyCreateSucceeded("GHN-XYZ", 25000m, "VND", sla);

        Assert.Equal(ShipmentStatus.Created, s.Status);
        Assert.Equal("GHN-XYZ", s.ProviderTrackingCode);
        Assert.Equal(0, decimal.Compare(25000m, s.ShippingFee!.Value));
        Assert.Equal("VND", s.ShippingFeeCurrency);
        Assert.Equal(sla, s.SlaDueAtUtc);
        Assert.Null(s.FailureCode);
        Assert.Null(s.FailureReason);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource);
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    [InlineData(ShipmentStatus.Created)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void SM_Succeeded_chi_tu_Submitting_con_lai_NEM_0105_va_KHONG_gan_ma_hang(ShipmentStatus tu)
    {
        var s = O(tu);

        Nem0105(() => s.ApplyCreateSucceeded("GHN-1", 1m, "VND"));

        Assert.Equal(tu, s.Status);
        Assert.Null(s.ProviderTrackingCode);
        Assert.Null(s.ShippingFee);
    }

    [Fact]
    public void TC12_Succeeded_tham_so_sai_la_loi_lap_trinh_khong_doi_trang_thai_va_khong_Created_thieu_phi()
    {
        var s = DangSubmitting();

        Assert.Throws<ArgumentException>(() => s.ApplyCreateSucceeded(null!, 1m, "VND"));
        Assert.Throws<ArgumentException>(() => s.ApplyCreateSucceeded("  ", 1m, "VND"));
        Assert.Throws<ArgumentException>(() => s.ApplyCreateSucceeded(new string('A', 65), 1m, "VND"));
        Assert.Throws<ArgumentOutOfRangeException>(() => s.ApplyCreateSucceeded("GHN-1", -0.01m, "VND"));
        Assert.Throws<ArgumentException>(() => s.ApplyCreateSucceeded("GHN-1", 1m, "vnd"));
        Assert.Throws<ArgumentException>(() => s.ApplyCreateSucceeded("GHN-1", 1m, null!));

        Assert.Equal(ShipmentStatus.Submitting, s.Status);
        Assert.Null(s.ProviderTrackingCode);
    }

    [Fact]
    public void D517_Failed_Submitting_den_SubmitFailed_ghi_FailureCode_va_KHONG_gan_ma_hang()
    {
        var s = DangSubmitting();

        s.ApplyCreateFailed(ShippingHubErrorCodes.CarrierRejected, "hãng từ chối");

        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, s.FailureCode);
        Assert.Equal("hãng từ chối", s.FailureReason);
        Assert.Null(s.ProviderTrackingCode);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource);
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    [InlineData(ShipmentStatus.Created)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void SM_Failed_chi_tu_Submitting_con_lai_NEM_0105(ShipmentStatus tu)
    {
        var s = O(tu);

        Nem0105(() => s.ApplyCreateFailed(ShippingHubErrorCodes.CarrierRejected, null));

        Assert.Equal(tu, s.Status);
        Assert.Null(s.FailureCode);
    }

    [Fact]
    public void Failed_FailureCode_rong_hoac_qua_dai_la_loi_lap_trinh()
    {
        var s = DangSubmitting();

        Assert.Throws<ArgumentException>(() => s.ApplyCreateFailed("", null));
        Assert.Throws<ArgumentException>(() => s.ApplyCreateFailed(new string('x', 65), null));
        Assert.Equal(ShipmentStatus.Submitting, s.Status);
    }

    [Fact]
    public void BR022_Retry_cung_Shipment_Draft_Submitting_SubmitFailed_Submitting_Created_KHONG_doi_ClientOrderCode_Generation_dem_lan_goi_hang_la_2()
    {
        var s = NewDraft(generation: 3);
        var ma = s.ClientOrderCode;

        s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
        s.ApplyCreateFailed(ShippingHubErrorCodes.CarrierRejected, null);
        s.ApplyCreateSubmitting(ShipmentStatus.SubmitFailed, 5);
        s.ApplyCreateSucceeded("GHN-9", 10m, "VND");

        Assert.Equal(ShipmentStatus.Created, s.Status);
        Assert.Equal(2, s.SubmitAttemptCount);
        Assert.Equal(ma, s.ClientOrderCode);
        Assert.Equal(3, s.Generation);
        Assert.EndsWith("-3", s.ClientOrderCode, StringComparison.Ordinal);
    }

    // ═════════════════════════ CoTheHuy / ApplyCancel — Q3, TC-20, TC-51 ═════════════════════════

    [Fact]
    public void Q3_CoTheHuy_bang_chan_ly_Draft_va_Created_sach_moi_trang_thai_khac_false()
    {
        foreach (var status in Enum.GetValues<ShipmentStatus>())
        {
            var s = O(status);
            var mongDoi = status is ShipmentStatus.Draft or ShipmentStatus.Created;
            Assert.Equal(mongDoi, s.CoTheHuy());
        }
    }

    [Fact]
    public void Q3_CoTheHuy_Created_co_LastProviderEventAtUtc_hoac_PendingConfirmStatus_la_false_fail_closed_Draft_luon_true()
    {
        var coSuKien = DaCreated();
        Dat(coSuKien, nameof(Shipment.LastProviderEventAtUtc), Moc);
        Assert.False(coSuKien.CoTheHuy());

        var choDoiSoat = DaCreated();
        Dat(choDoiSoat, nameof(Shipment.PendingConfirmStatus), ShipmentStatus.PickedUp);
        Assert.False(choDoiSoat.CoTheHuy());

        var caHai = DaCreated();
        Dat(caHai, nameof(Shipment.LastProviderEventAtUtc), Moc);
        Dat(caHai, nameof(Shipment.PendingConfirmStatus), ShipmentStatus.Delivered);
        Assert.False(caHai.CoTheHuy());

        Assert.True(DaCreated().CoTheHuy());

        var draft = NewDraft();
        Dat(draft, nameof(Shipment.LastProviderEventAtUtc), Moc);
        Assert.True(draft.CoTheHuy());
    }

    [Fact]
    public void Cancel_Draft_den_Cancelled_Command()
    {
        var s = NewDraft();

        s.ApplyCancel(ShipmentStatus.Draft);

        Assert.Equal(ShipmentStatus.Cancelled, s.Status);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource);
    }

    [Fact]
    public void Cancel_Created_sach_den_Cancelled_giu_nguyen_ma_hang_de_doi_soat()
    {
        var s = DaCreated();

        s.ApplyCancel(ShipmentStatus.Created);

        Assert.Equal(ShipmentStatus.Cancelled, s.Status);
        Assert.Equal("GHN-1", s.ProviderTrackingCode);
    }

    [Fact]
    public void TC20_Cancel_Created_nhung_hang_da_co_su_kien_PickedUp_NEM_0105_trang_thai_khong_doi()
    {
        var s = DaCreated();
        Dat(s, nameof(Shipment.LastProviderEventAtUtc), Moc.AddHours(1));

        Nem0105(() => s.ApplyCancel(ShipmentStatus.Created));

        Assert.Equal(ShipmentStatus.Created, s.Status);
    }

    [Fact]
    public void Q3_TC20_Cancel_Created_dang_cho_doi_soat_PendingConfirmStatus_NEM_0105_trang_thai_khong_doi()
    {
        var s = DaCreated();
        Dat(s, nameof(Shipment.PendingConfirmStatus), ShipmentStatus.PickedUp);

        Nem0105(() => s.ApplyCancel(ShipmentStatus.Created));

        Assert.Equal(ShipmentStatus.Created, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Submitting)]    // TC-51
    [InlineData(ShipmentStatus.SubmitFailed)]
    [InlineData(ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    public void TC51_Cancel_tu_Submitting_SubmitFailed_Cancelled_va_trang_thai_SHP002_NEM_0105_khong_doi(ShipmentStatus tu)
    {
        var s = O(tu);

        Nem0105(() => s.ApplyCancel(tu));

        Assert.Equal(tu, s.Status);
    }

    [Fact]
    public void E7_Cancel_expectedStatus_lech_NEM_0105_khong_doi()
    {
        var s = NewDraft();

        Nem0105(() => s.ApplyCancel(ShipmentStatus.Created));

        Assert.Equal(ShipmentStatus.Draft, s.Status);
    }
}

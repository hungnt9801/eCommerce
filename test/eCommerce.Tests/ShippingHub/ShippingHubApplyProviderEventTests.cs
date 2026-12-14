using System.Reflection;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2a` lượt 2 (phiên `N248`, vai `qa`) — <b>máy trạng thái GIAO trên thực thể</b>: <see cref="Shipment.ApplyProviderEvent"/>, <see cref="Shipment.ConfirmFromReconciliation"/>,
/// <see cref="Shipment.ClearPendingConfirm"/>, <see cref="Shipment.OverrideStatus"/>. Kỳ vọng từ SRS `shp-002` v0.4.8 §3.2/§3.3 + <c>D-541</c> (#3) + <c>D-543</c> (Q1/Q2/Q3/Q6/Q7) — chỗ SRS lệch D-543 thì theo D-543
/// (mẫu SRS §14.2 cũ trả <c>bool</c>/<c>IsDeliveryConfirmed</c> là SAI: chữ ký thật trả <see cref="ProviderEventDecision"/>, BR-004 đọc qua <c>Status + StatusSource + ConfirmedAtUtc</c>).
/// BR phủ: <c>BR-SHP-002-003</c> (NÉM 0205, không im lặng), <c>BR-SHP-002-004</c> (Delivered/Returned chỉ đối soát xác nhận), <c>BR-SHP-002-008</c> (mã <c>eCommerce:Shipping:02NN</c>).
/// Thực thể khởi tạo ở <c>Draft</c> rồi đặt <c>Status</c>/<c>LastProviderEventAtUtc</c>/… bằng reflection (setter private — khuôn <see cref="ShipmentStateMachineTests"/>); bất biến kiểm trên đối tượng thật, không giả.
/// </summary>
public class ShippingHubApplyProviderEventTests
{
    private const string Err0205 = "eCommerce:Shipping:0205";
    private const string Err0206 = "eCommerce:Shipping:0206";
    private const string Err0208 = "eCommerce:Shipping:0208";

    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);

    private static void Dat(Shipment s, string thuocTinh, object? giaTri)
        => typeof(Shipment).GetProperty(thuocTinh, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, giaTri);

    private static Shipment VanDon(
        ShipmentStatus status,
        ShipmentStatusSource nguon = ShipmentStatusSource.Command,
        DateTime? mocCuoi = null,
        string? maHang = null,
        ShipmentStatus? dangCho = null,
        DateTime? daXacNhan = null)
    {
        var orderId = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), tenantId: null, orderId, "DH-002", 1, "pos", "ghn",
            ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", T0);
        Dat(s, nameof(Shipment.Status), status);
        Dat(s, nameof(Shipment.StatusSource), nguon);
        Dat(s, nameof(Shipment.LastProviderEventAtUtc), mocCuoi);
        Dat(s, nameof(Shipment.ProviderStatusCode), maHang);
        Dat(s, nameof(Shipment.PendingConfirmStatus), dangCho);
        Dat(s, nameof(Shipment.ConfirmedAtUtc), daXacNhan);
        return s;
    }

    private record Chup(ShipmentStatus Status, ShipmentStatusSource Nguon, DateTime? Xn, ShipmentStatus? Cho, string? Ma, DateTime? Moc);

    private static Chup Anh(Shipment s) => new(s.Status, s.StatusSource, s.ConfirmedAtUtc, s.PendingConfirmStatus, s.ProviderStatusCode, s.LastProviderEventAtUtc);

    private static ProviderEventDecision Ap(Shipment s, ShipmentStatus dich, ShipmentStatusSource nguon, string? ma = "RAW", DateTime? xayRa = null, bool coLyDo = false, DateTime? nhan = null)
        => s.ApplyProviderEvent(dich, nguon, ma, xayRa, nhan ?? xayRa ?? T0.AddMinutes(30), coLyDo, Now);

    private static BusinessException Nem(Func<object?> act)
        => Assert.Throws<BusinessException>(() => act());

    // ═════════════════════════ TC-09 / TC-11 — hấp thụ + đích khác ⇒ 0205 ═════════════════════════

    [Fact]
    public void TC09_BR003_Returned_va_webhook_InTransit_NEM_0205_khong_doi_truong_nao()
    {
        var s = VanDon(ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, mocCuoi: T0, maHang: "RET", daXacNhan: T0);
        var truoc = Anh(s);

        var ex = Nem(() => Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(10)));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal("Absorbing", ex.Data["reason"]);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC09_BR003_fixture_LastProviderEventAtUtc_null_cung_NEM_0205()
    {
        var s = VanDon(ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, mocCuoi: null, daXacNhan: T0);

        var ex = Nem(() => Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, xayRa: T0));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(ShipmentStatus.Returned, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Pull)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatusSource.Pull)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Pull)]
    public void TC11_D543_Q1iii_hap_thu_va_su_kien_T_khac_S_moc_moi_NEM_0205_khong_doi_gi(ShipmentStatus hapThu, ShipmentStatusSource nguon)
    {
        var s = VanDon(hapThu, ShipmentStatusSource.Reconciliation, mocCuoi: T0, daXacNhan: T0);
        var truoc = Anh(s);

        var ex = Nem(() => Ap(s, ShipmentStatus.InTransit, nguon, xayRa: T0.AddHours(2)));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC11_BR003_Delivered_den_Returned_cung_NEM_0205_khong_chuyen_giua_hai_hap_thu()
    {
        var s = VanDon(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, daXacNhan: T0);

        var ex = Nem(() => Ap(s, ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, xayRa: T0.AddMinutes(5)));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(ShipmentStatus.Delivered, s.Status);
    }

    // ═════════════════════════ TC-10 / D-543 Q2 — #14 IgnoredStale ═════════════════════════

    [Fact]
    public void TC10_BR003_su_kien_cu_hon_moc_da_ap_IgnoredStale_khong_nem_khong_doi_truong_nao()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0.AddMinutes(10), maHang: "CU");
        var truoc = Anh(s);

        var d = Ap(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, ma: "MOI", xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(ShipmentEventStatus.IgnoredStale, d.EventStatus);
        Assert.False(d.StatusChanged);
        Assert.False(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.InTransit, d.FromStatus);
        Assert.Equal(ShipmentStatus.OutForDelivery, d.ToStatus);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC10_su_kien_dung_bang_moc_da_ap_KHONG_phai_cu_so_sanh_nghiem_ngat()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0);

        var d = Ap(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
    }

    [Fact]
    public void TC10_hang_khong_gui_gio_moc_la_ReceivedAtUtc_cu_hon_thi_bo_qua_moi_hon_thi_ap()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0.AddMinutes(10));

        var cu = s.ApplyProviderEvent(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, "RAW", providerOccurredAtUtc: null, receivedAtUtc: T0.AddMinutes(9), hasCarrierReason: false, Now);
        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, cu.Kind);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);

        var moi = s.ApplyProviderEvent(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, "RAW", providerOccurredAtUtc: null, receivedAtUtc: T0.AddMinutes(11), hasCarrierReason: false, Now);
        Assert.Equal(ProviderEventDecisionKind.Applied, moi.Kind);
        Assert.Equal(T0.AddMinutes(11), s.LastProviderEventAtUtc);
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void D543_Q2_su_kien_cu_toi_van_don_hap_thu_la_IgnoredStale_KHONG_NEM_0205(ShipmentStatus hapThu)
    {
        var s = VanDon(hapThu, ShipmentStatusSource.Reconciliation, mocCuoi: T0.AddMinutes(10), daXacNhan: T0);
        var truoc = Anh(s);

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void D543_Q2_IgnoredStale_kiem_TRUOC_moi_guard_khac_ke_ca_dich_khong_den_duoc_va_thieu_ly_do_DeliveryFailed()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0.AddMinutes(10));

        // Cancelled không đến được từ InTransit (⇒ 0205 nếu mới) và DeliveryFailed thiếu lý do — nhưng sự kiện CŨ ⇒ bỏ qua có ghi vết, không ném.
        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, Ap(s, ShipmentStatus.Cancelled, ShipmentStatusSource.Webhook, xayRa: T0).Kind);
        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, Ap(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, xayRa: T0, coLyDo: false).Kind);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
    }

    // ═════════════════════════ TC-34 / TC-35 — chuyển nhiều bước #16, BR-004 ═════════════════════════

    [Fact]
    public void TC34_D119_Created_va_webhook_InTransit_Applied_SkippedSteps_true()
    {
        var s = VanDon(ShipmentStatus.Created);

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, ma: "STORING", xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.SkippedSteps);
        Assert.True(d.StatusChanged);
        Assert.Equal(ShipmentEventStatus.Applied, d.EventStatus);
        Assert.Equal(ShipmentStatus.Created, d.FromStatus);
        Assert.Equal(ShipmentStatus.InTransit, d.ToStatus);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
        Assert.Equal(ShipmentStatusSource.Webhook, s.StatusSource);
        Assert.Equal(T0, s.LastProviderEventAtUtc);
        Assert.Equal("STORING", s.ProviderStatusCode);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus);
    }

    [Fact]
    public void TC34_canh_truc_tiep_Created_PickedUp_Applied_SkippedSteps_false()
    {
        var s = VanDon(ShipmentStatus.Created);

        var d = Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.False(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.PickedUp, s.Status);
    }

    [Fact]
    public void D541_canh2_Created_Cancelled_qua_Webhook_ap_duoc_StatusSource_Webhook_khong_cho_xac_nhan()
    {
        var s = VanDon(ShipmentStatus.Created);

        var d = Ap(s, ShipmentStatus.Cancelled, ShipmentStatusSource.Webhook, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.False(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.Cancelled, s.Status);
        Assert.Equal(ShipmentStatusSource.Webhook, s.StatusSource);
        Assert.Null(s.ConfirmedAtUtc);
    }

    [Fact]
    public void D541_canh2_Created_Cancelled_qua_Reconciliation_ap_duoc_khong_dat_ConfirmedAtUtc()
    {
        var s = VanDon(ShipmentStatus.Created);

        var d = Ap(s, ShipmentStatus.Cancelled, ShipmentStatusSource.Reconciliation, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(ShipmentStatus.Cancelled, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Null(s.ConfirmedAtUtc); // chỉ Delivered/Returned đặt ConfirmedAtUtc (CK_ShpShipments_BR004)
    }

    [Fact]
    public void TC36_BR003_InTransit_va_webhook_Cancelled_NEM_0205_khong_doi_gi()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0);
        var truoc = Anh(s);

        var ex = Nem(() => Ap(s, ShipmentStatus.Cancelled, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5)));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC35_BR004_PickedUp_va_webhook_Delivered_PendingConfirmation_Status_giu_ConfirmedAtUtc_null_SkippedSteps()
    {
        var s = VanDon(ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "PICKED");

        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, ma: "DELIVERED", xayRa: T0.AddMinutes(20));

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Equal(ShipmentEventStatus.PendingConfirmation, d.EventStatus);
        Assert.False(d.StatusChanged);
        Assert.True(d.SkippedSteps); // #16
        Assert.Equal(ShipmentStatus.PickedUp, d.FromStatus);
        Assert.Equal(ShipmentStatus.Delivered, d.ToStatus);
        Assert.Equal(ShipmentStatus.PickedUp, s.Status);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.Equal(ShipmentStatusSource.Webhook, s.StatusSource);
    }

    [Fact]
    public void TC35_BR004_PickedUp_va_Reconciliation_Delivered_Applied_ConfirmedAtUtc_StatusSource_Reconciliation()
    {
        var s = VanDon(ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, mocCuoi: T0, dangCho: ShipmentStatus.Delivered);

        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, ma: "DELIVERED", xayRa: T0.AddMinutes(20));

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.StatusChanged);
        Assert.True(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.Delivered, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus); // thoả CK_ShpShipments_BR004
        Assert.Equal(T0.AddMinutes(20), s.LastProviderEventAtUtc);
        Assert.Equal("DELIVERED", s.ProviderStatusCode);
    }

    // ═════════════════════════ BR-004 — Delivered/Returned chỉ Reconciliation xác nhận (cạnh trực tiếp + #16) ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]   // #6
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]         // #10
    [InlineData(ShipmentStatus.PickedUp, ShipmentStatus.Delivered)]         // #16
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Returned)]         // #16
    [InlineData(ShipmentStatus.Created, ShipmentStatus.Delivered)]          // #16
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.Returned)]    // #16
    public void BR004_webhook_va_Pull_KHONG_xac_nhan_duoc_Delivered_Returned_chi_dat_PendingConfirmStatus(ShipmentStatus tu, ShipmentStatus den)
    {
        foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Pull })
        {
            var s = VanDon(tu, ShipmentStatusSource.Command);

            var d = Ap(s, den, nguon, xayRa: T0);

            Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
            Assert.Equal(tu, s.Status);
            Assert.Equal(den, s.PendingConfirmStatus);
            Assert.Null(s.ConfirmedAtUtc);
            Assert.Equal(ShipmentStatusSource.Command, s.StatusSource); // KHÔNG ghi đè nguồn của lệnh SHP-001
        }
    }

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.PickedUp, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Returned)]
    public void BR004_chi_Reconciliation_xac_nhan_Delivered_Returned_dat_ConfirmedAtUtc_xoa_cho(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook, dangCho: den);

        var d = Ap(s, den, ShipmentStatusSource.Reconciliation, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(den, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus);
    }

    // ═════════════════════════ D-543 Q6 — Pull như Webhook ═════════════════════════

    [Fact]
    public void D543_Q6_Pull_di_may_trang_thai_nhu_Webhook_ap_duoc_canh_thuong_va_nhay_cap_StatusSource_Pull()
    {
        var s = VanDon(ShipmentStatus.Created);

        var d = Ap(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Pull, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Equal(ShipmentStatusSource.Pull, s.StatusSource);
    }

    [Fact]
    public void D543_Q6_Pull_Delivered_PendingConfirmation_ConfirmedAtUtc_null_KHONG_thoa_BR004()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook);

        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Pull, xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.NotEqual(ShipmentStatusSource.Reconciliation, s.StatusSource);
    }

    // ═════════════════════════ D-543 Q3 — PendingConfirmation KHÔNG dời mốc / mã ═════════════════════════

    [Fact]
    public void D543_Q3_PendingConfirmation_khong_doi_LastProviderEventAtUtc_va_ProviderStatusCode()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "OFD");

        var d = Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, ma: "DELIVERED", xayRa: T0.AddDays(1)); // mốc TƯƠNG LAI

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Equal(T0, s.LastProviderEventAtUtc);
        Assert.Equal("OFD", s.ProviderStatusCode);
    }

    [Fact]
    public void D543_Q3_webhook_Delivered_gia_mang_moc_tuong_lai_khong_bien_su_kien_that_ve_sau_thanh_IgnoredStale()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "OFD");
        Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, xayRa: T0.AddDays(1));

        // Sự kiện thật về sau: cũ hơn mốc tương lai của tin giả, mới hơn mốc đã áp ⇒ phải ÁP, không IgnoredStale.
        var that = Ap(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, ma: "FAILED", xayRa: T0.AddHours(1), coLyDo: true);

        Assert.Equal(ProviderEventDecisionKind.Applied, that.Kind);
        Assert.Equal(ShipmentStatus.DeliveryFailed, s.Status);
        Assert.Equal(T0.AddHours(1), s.LastProviderEventAtUtc);
    }

    // ═════════════════════════ D-543 Q7 — webhook không kết thúc giữ PendingConfirmStatus ═════════════════════════

    [Fact]
    public void D543_Q7_webhook_khong_ket_thuc_DeliveryFailed_co_ly_do_Applied_nhung_GIU_PendingConfirmStatus()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0, dangCho: ShipmentStatus.Delivered);

        var d = Ap(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(5), coLyDo: true);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(ShipmentStatus.DeliveryFailed, s.Status);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus);
    }

    [Fact]
    public void D543_Q7_PendingConfirmStatus_chi_bi_xoa_khi_doi_soat_xac_nhan_hoac_ClearPendingConfirm()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, dangCho: ShipmentStatus.Delivered);

        // Một lần webhook PendingConfirmation nữa (cùng đích) vẫn giữ.
        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, Ap(s, ShipmentStatus.Delivered, ShipmentStatusSource.Webhook, xayRa: T0).Kind);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus);

        Assert.Equal(ShipmentStatus.Delivered, s.ClearPendingConfirm());
        Assert.Null(s.PendingConfirmStatus);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status); // Status không đổi
    }

    // ═════════════════════════ D-543 Q1 — #17 cùng trạng thái ⇒ Unchanged ═════════════════════════

    [Fact]
    public void D543_Q1i_InTransit_va_cung_trang_thai_ma_khac_Unchanged_EventStatus_Applied_chi_doi_moc_va_ma()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "MA_CU");

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, ma: "MA_MOI", xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.Equal(ShipmentEventStatus.Applied, d.EventStatus);
        Assert.False(d.StatusChanged);
        Assert.False(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.InTransit, d.FromStatus);
        Assert.Equal(ShipmentStatus.InTransit, d.ToStatus);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
        Assert.Equal(ShipmentStatusSource.Webhook, s.StatusSource);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.Equal("MA_MOI", s.ProviderStatusCode);
        Assert.Equal(T0.AddMinutes(5), s.LastProviderEventAtUtc);
    }

    [Fact]
    public void D543_Q1i_Unchanged_ma_null_giu_ma_cu_va_moc_bang_moc_cu_khong_lui()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0.AddMinutes(5), maHang: "MA_CU");

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, ma: null, xayRa: T0.AddMinutes(5));

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.Equal("MA_CU", s.ProviderStatusCode);
        Assert.Equal(T0.AddMinutes(5), s.LastProviderEventAtUtc);
    }

    [Fact]
    public void D543_Q1i_Unchanged_khi_Last_null_dat_moc_lan_dau()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Command, mocCuoi: null);

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, ma: "X", xayRa: T0);

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.Equal(T0, s.LastProviderEventAtUtc);
        Assert.Equal(ShipmentStatusSource.Command, s.StatusSource); // KHÔNG đổi StatusSource
    }

    [Fact]
    public void D543_Q1i_Unchanged_khong_dung_PendingConfirmStatus_va_ConfirmedAtUtc()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: T0, dangCho: ShipmentStatus.Delivered);

        var d = Ap(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(1));

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus);
        Assert.Null(s.ConfirmedAtUtc);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created)]
    [InlineData(ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.Redelivery)]
    [InlineData(ShipmentStatus.Returning)]
    public void D543_Q1_moi_trang_thai_hoat_dong_T_bang_S_ma_moi_Unchanged_khong_nem(ShipmentStatus s0)
    {
        var s = VanDon(s0, ShipmentStatusSource.Webhook, mocCuoi: T0);

        foreach (var nguon in new[] { ShipmentStatusSource.Webhook, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull })
            Assert.Equal(ProviderEventDecisionKind.Unchanged, Ap(s, s0, nguon, xayRa: T0.AddMinutes(1), coLyDo: false).Kind);

        Assert.Equal(s0, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Command, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Command, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatusSource.Command, ShipmentStatusSource.Pull)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Reconciliation)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Webhook)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatusSource.Reconciliation, ShipmentStatusSource.Pull)]
    public void D543_Q1ii_hap_thu_va_su_kien_cung_trang_thai_Unchanged_0_truong_doi_PendingConfirmStatus_null(ShipmentStatus hapThu, ShipmentStatusSource nguonVanDon, ShipmentStatusSource nguonSuKien)
    {
        var xn = hapThu == ShipmentStatus.Cancelled ? (DateTime?)null : T0;
        var s = VanDon(hapThu, nguonVanDon, mocCuoi: T0, maHang: "MA_CU", daXacNhan: xn);
        var truoc = Anh(s);

        var d = Ap(s, hapThu, nguonSuKien, ma: "MA_KHAC", xayRa: T0.AddHours(3));

        Assert.Equal(ProviderEventDecisionKind.Unchanged, d.Kind);
        Assert.False(d.StatusChanged);
        Assert.Equal(ShipmentEventStatus.Applied, d.EventStatus);
        Assert.Equal(truoc, Anh(s));
        Assert.Null(s.PendingConfirmStatus);
    }

    [Fact]
    public void D543_Q1ii_Draft_va_su_kien_Draft_KHONG_phai_Unchanged_NEM_0205_NotDeliveryStatus()
    {
        var s = VanDon(ShipmentStatus.Draft);

        var ex = Nem(() => Ap(s, ShipmentStatus.Draft, ShipmentStatusSource.Webhook, xayRa: T0));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal("NotDeliveryStatus", ex.Data["reason"]);
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    public void BR003_van_don_SHP001_chua_Created_nhan_su_kien_hang_NEM_0205(ShipmentStatus tu)
    {
        var s = VanDon(tu);

        var ex = Nem(() => Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, xayRa: T0));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(tu, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    public void BR003_hang_khong_the_bao_dich_Draft_Submitting_SubmitFailed_NEM_0205(ShipmentStatus dich)
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook);

        var ex = Nem(() => Ap(s, dich, ShipmentStatusSource.Webhook, xayRa: T0));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
    }

    // ═════════════════════════ #4 — DeliveryFailed cần lý do hãng ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.PickedUp)]       // cạnh #4
    [InlineData(ShipmentStatus.InTransit)]      // cạnh #4
    [InlineData(ShipmentStatus.OutForDelivery)] // cạnh #4
    [InlineData(ShipmentStatus.Created)]        // #16
    [InlineData(ShipmentStatus.Redelivery)]     // #16
    public void BR003_DeliveryFailed_thieu_ly_do_hang_NEM_0205_MissingCarrierReason_khong_doi_gi(ShipmentStatus tu)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "CU");
        var truoc = Anh(s);

        var ex = Nem(() => Ap(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, xayRa: T0.AddMinutes(1), coLyDo: false));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal("MissingCarrierReason", ex.Data["reason"]);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void BR003_DeliveryFailed_co_ly_do_hang_Applied()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook);

        var d = Ap(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, xayRa: T0, coLyDo: true);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(ShipmentStatus.DeliveryFailed, s.Status);
    }

    // ═════════════════════════ Tham số ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatusSource.Manual)]
    [InlineData(ShipmentStatusSource.Command)]
    public void BR003_ApplyProviderEvent_nguon_Manual_Command_NEM_ArgumentException_sua_tay_di_OverrideStatus(ShipmentStatusSource nguon)
    {
        var s = VanDon(ShipmentStatus.Created);

        Assert.Throws<ArgumentException>(() => Ap(s, ShipmentStatus.PickedUp, nguon, xayRa: T0));
        Assert.Equal(ShipmentStatus.Created, s.Status);
    }

    [Fact]
    public void BR003_ApplyProviderEvent_enum_la_NEM_va_ma_tho_hon_64_ky_tu_NEM_khong_doi_gi()
    {
        var s = VanDon(ShipmentStatus.Created);
        var truoc = Anh(s);

        Assert.ThrowsAny<ArgumentException>(() => Ap(s, (ShipmentStatus)99, ShipmentStatusSource.Webhook, xayRa: T0));
        Assert.ThrowsAny<ArgumentException>(() => Ap(s, ShipmentStatus.PickedUp, (ShipmentStatusSource)99, xayRa: T0));
        Assert.Throws<ArgumentException>(() => Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, ma: new string('x', 65), xayRa: T0));
        Assert.Equal(truoc, Anh(s));

        // 64 ký tự vừa đủ.
        Assert.Equal(ProviderEventDecisionKind.Applied, Ap(s, ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, ma: new string('x', 64), xayRa: T0).Kind);
    }

    [Fact]
    public void BR003_Applied_ma_null_giu_ma_cu_moc_chi_tien_len()
    {
        var s = VanDon(ShipmentStatus.PickedUp, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "MA_CU");

        var d = Ap(s, ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, ma: null, xayRa: T0.AddMinutes(3));

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal("MA_CU", s.ProviderStatusCode);
        Assert.Equal(T0.AddMinutes(3), s.LastProviderEventAtUtc);
    }

    // ═════════════════════════ ConfirmFromReconciliation / ClearPendingConfirm ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered, false)]
    [InlineData(ShipmentStatus.PickedUp, ShipmentStatus.Delivered, true)]   // TC-30: mất webhook vẫn đóng được qua đối soát
    [InlineData(ShipmentStatus.Created, ShipmentStatus.Delivered, true)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned, false)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Returned, true)]
    public void BR004_ConfirmFromReconciliation_Applied_dat_ConfirmedAtUtc_nguon_Reconciliation_xoa_cho_khong_dung_moc(ShipmentStatus tu, ShipmentStatus den, bool nhayCap)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "MA", dangCho: den);

        var d = s.ConfirmFromReconciliation(den, Now);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(nhayCap, d.SkippedSteps);
        Assert.Equal(tu, d.FromStatus);
        Assert.Equal(den, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus);
        Assert.Equal(T0, s.LastProviderEventAtUtc); // không đổi mốc
        Assert.Equal("MA", s.ProviderStatusCode);
    }

    [Theory]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.Created)]
    public void BR004_ConfirmFromReconciliation_dich_khac_Delivered_Returned_NEM_ArgumentOutOfRange(ShipmentStatus dich)
    {
        var s = VanDon(ShipmentStatus.OutForDelivery);

        Assert.Throws<ArgumentOutOfRangeException>(() => s.ConfirmFromReconciliation(dich, Now));
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Delivered)]  // không đến được
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.Delivered)]  // đã hấp thụ cùng đích: bên gọi KHÔNG được gọi (D-543 (6)) ⇒ NÉM
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Draft, ShipmentStatus.Delivered)]
    public void BR004_ConfirmFromReconciliation_khong_den_duoc_hoac_hap_thu_NEM_0205_khong_doi_gi(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Reconciliation, mocCuoi: T0);
        var truoc = Anh(s);

        var ex = Nem(() => s.ConfirmFromReconciliation(den, Now));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void BR004_ConfirmFromReconciliation_OutForDelivery_den_Returned_den_duoc_theo_16_Applied_SkippedSteps()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook);

        var d = s.ConfirmFromReconciliation(ShipmentStatus.Returned, Now);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.SkippedSteps);
        Assert.Equal(ShipmentStatus.Returned, s.Status);
        Assert.Equal(Now, s.ConfirmedAtUtc);
    }

    [Fact]
    public void D544_ClearPendingConfirm_tra_trang_thai_cho_vua_xoa_Status_khong_doi()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, dangCho: ShipmentStatus.Delivered);

        var daXoa = s.ClearPendingConfirm();

        Assert.Equal(ShipmentStatus.Delivered, daXoa);
        Assert.Null(s.PendingConfirmStatus);
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Null(s.ConfirmedAtUtc);
    }

    [Fact]
    public void D544_ClearPendingConfirm_khong_co_gi_dang_cho_NEM_0205_NoPendingConfirmation_khong_im_lang()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, dangCho: null);

        var ex = Nem(() => s.ClearPendingConfirm());

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal("NoPendingConfirmation", ex.Data["reason"]);
    }

    // ═════════════════════════ TC-28 / A5 — OverrideStatus ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.Created, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Created, ShipmentStatus.Cancelled)]     // D-541 #3, S16
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Cancelled)]
    public void TC28_BR004_sua_tay_sang_Delivered_Returned_Cancelled_NEM_0206_Status_giu_nguyen(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook);
        var truoc = Anh(s);

        var ex = Nem(() => s.OverrideStatus(den, "CSKH sửa", Now));

        Assert.Equal(Err0206, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TC28_0206_kiem_DAU_TIEN_truoc_ca_ly_do_ly_do_rong_van_ra_0206(string? lyDo)
    {
        var s = VanDon(ShipmentStatus.InTransit);

        var ex = Nem(() => s.OverrideStatus(ShipmentStatus.Delivered, lyDo!, Now));

        Assert.Equal(Err0206, ex.Code);
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void TC28_0206_truoc_0208_van_don_hap_thu_sua_tay_sang_dich_cam_van_ra_0206(ShipmentStatus hapThu)
    {
        var s = VanDon(hapThu, ShipmentStatusSource.Reconciliation, daXacNhan: T0);

        var ex = Nem(() => s.OverrideStatus(ShipmentStatus.Delivered, "x", Now));

        Assert.Equal(Err0206, ex.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void TC28_thu_tu_ly_do_rong_NEM_ArgumentException_TRUOC_0208_va_0205(string? lyDo)
    {
        var hapThu = VanDon(ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, daXacNhan: T0);
        Assert.Throws<ArgumentException>(() => hapThu.OverrideStatus(ShipmentStatus.InTransit, lyDo!, Now));   // sẽ là 0208 nếu lý do hợp lệ

        var khongHopLe = VanDon(ShipmentStatus.InTransit);
        Assert.Throws<ArgumentException>(() => khongHopLe.OverrideStatus(ShipmentStatus.PickedUp, lyDo!, Now)); // sẽ là 0205 nếu lý do hợp lệ
    }

    [Fact]
    public void TC28_ly_do_dai_hon_500_NEM_ArgumentException_dung_500_thi_duoc()
    {
        var s = VanDon(ShipmentStatus.Created);

        Assert.Throws<ArgumentException>(() => s.OverrideStatus(ShipmentStatus.PickedUp, new string('a', 501), Now));
        Assert.Equal(ShipmentStatus.Created, s.Status);

        Assert.Equal(ProviderEventDecisionKind.Applied, s.OverrideStatus(ShipmentStatus.PickedUp, new string('a', 500), Now).Kind);
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void TC28_0208_van_don_hap_thu_sua_tay_sang_dich_hop_le_NEM_0208_khong_doi_gi(ShipmentStatus hapThu)
    {
        var s = VanDon(hapThu, ShipmentStatusSource.Reconciliation, daXacNhan: T0);
        var truoc = Anh(s);

        var ex = Nem(() => s.OverrideStatus(ShipmentStatus.InTransit, "đã lỡ tay", Now));

        Assert.Equal(Err0208, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void D543_Q1iv_OverrideStatus_cung_Status_NEM_0205_khong_co_Unchanged_cho_sua_tay()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: T0);
        var truoc = Anh(s);

        var ex = Nem(() => s.OverrideStatus(ShipmentStatus.InTransit, "bấm nhầm", Now));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, ShipmentStatus.InTransit)]          // #16 — sửa tay KHÔNG nhảy cấp
    [InlineData(ShipmentStatus.Created, ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.PickedUp)]         // lùi
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Created)]          // Created không là đích của cạnh nào
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.OutForDelivery)]
    public void TC28_0205_sua_tay_chi_canh_truc_tiep_nhay_cap_va_lui_NEM_0205(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook);
        var truoc = Anh(s);

        var ex = Nem(() => s.OverrideStatus(den, "cskh", Now));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(s));
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft, ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.Submitting, ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.SubmitFailed, ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Draft)]
    public void TC28_0205_sua_tay_ngoai_may_giao_van_Draft_Submitting_SubmitFailed_NEM_0205(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu);

        var ex = Nem(() => s.OverrideStatus(den, "cskh", Now));

        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(tu, s.Status);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.PickedUp, ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.PickedUp, ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery)]
    [InlineData(ShipmentStatus.Redelivery, ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.Redelivery, ShipmentStatus.Returning)]
    [InlineData(ShipmentStatus.DeliveryFailed, ShipmentStatus.Returning)]
    public void A5_OverrideStatus_10_canh_truc_tiep_duoc_Applied_StatusSource_Manual_khong_dat_ConfirmedAtUtc_khong_doi_moc_hang_va_cho(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook, mocCuoi: T0, maHang: "MA", dangCho: ShipmentStatus.Delivered);

        var d = s.OverrideStatus(den, "CSKH xác nhận qua điện thoại", Now);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.StatusChanged);
        Assert.False(d.SkippedSteps);
        Assert.Equal(tu, d.FromStatus);
        Assert.Equal(den, d.ToStatus);
        Assert.Equal(den, s.Status);
        Assert.Equal(ShipmentStatusSource.Manual, s.StatusSource);
        Assert.Null(s.ConfirmedAtUtc);                              // BR-004: Manual không xác nhận
        Assert.Equal(T0, s.LastProviderEventAtUtc);                 // không đổi mốc hãng
        Assert.Equal("MA", s.ProviderStatusCode);
        Assert.Equal(ShipmentStatus.Delivered, s.PendingConfirmStatus); // không đụng trạng thái chờ
    }

    [Fact]
    public void A5_OverrideStatus_enum_la_NEM_ArgumentOutOfRange()
    {
        var s = VanDon(ShipmentStatus.Created);

        Assert.ThrowsAny<ArgumentException>(() => s.OverrideStatus((ShipmentStatus)99, "x", Now));
    }

    // ═════════════════════════ TC-55 — D-551 C2: ngoại lệ #14 của đối soát xác nhận đích kết thúc ═════════════════════════
    // BR-SHP-002-004 (xác nhận cuối chỉ qua đối soát), BR-SHP-002-003 (không im lặng nuốt 0205).

    private static readonly DateTime M1000 = T0;                 // "10:00" — mốc cũ của hãng
    private static readonly DateTime M1005 = T0.AddMinutes(5);   // "10:05" — webhook trung gian đã áp

    private static ProviderEventDecision ApNhan(Shipment s, ShipmentStatus dich, ShipmentStatusSource nguon, DateTime? hangBao, DateTime nhan, bool coLyDo = false, string? ma = "RAW")
        => s.ApplyProviderEvent(dich, nguon, ma, hangBao, nhan, coLyDo, Now);

    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    public void TC55_BR004_D551_C2_doi_soat_xac_nhan_dich_ket_thuc_khong_bi_14_chan_ke_ca_khi_moc_hang_cu_hon(ShipmentStatus tu, ShipmentStatus den)
    {
        var s = VanDon(tu, ShipmentStatusSource.Webhook, mocCuoi: M1005, maHang: "TRUNG-GIAN");

        var d = ApNhan(s, den, ShipmentStatusSource.Reconciliation, hangBao: M1000, nhan: M1000);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(tu, d.FromStatus);
        Assert.Equal(den, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus);
        Assert.Equal(M1005, s.LastProviderEventAtUtc);   // chỉ tiến khi mốc lớn hơn ⇒ giữ 10:05
    }

    [Fact]
    public void TC55_BR003_D551_C2_ngoai_le_chi_bo_kiem_14_phan_sau_van_chay_nhay_cap_va_0205_khong_bi_nuot()
    {
        // #16 nhảy nhiều bước vẫn áp được (InTransit → Delivered), SkippedSteps = true.
        var nhay = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: M1005);
        var d = ApNhan(nhay, ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, M1000, M1000);
        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.True(d.SkippedSteps);
        Assert.NotNull(nhay.ConfirmedAtUtc);

        // Draft chưa phải vận đơn giao ⇒ EnsureAllowed vẫn NÉM 0205 (không bị #14 che thành IgnoredStale).
        var draft = VanDon(ShipmentStatus.Draft, ShipmentStatusSource.Command, mocCuoi: M1005);
        var truoc = Anh(draft);
        var ex = Nem(() => ApNhan(draft, ShipmentStatus.Delivered, ShipmentStatusSource.Reconciliation, M1000, M1000));
        Assert.Equal(Err0205, ex.Code);
        Assert.Equal(truoc, Anh(draft));
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.InTransit)]
    public void TC55_BR004_D551_C2_webhook_van_chiu_14_moc_10h00_sau_10h05_IgnoredStale(ShipmentStatus dich)
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: M1005, maHang: "TRUNG-GIAN");
        var truoc = Anh(s);

        var d = ApNhan(s, dich, ShipmentStatusSource.Webhook, hangBao: M1000, nhan: M1000);

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC55_BR004_D551_C2_nguon_Pull_van_chiu_14_IgnoredStale()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: M1005);
        var truoc = Anh(s);

        var d = ApNhan(s, ShipmentStatus.Delivered, ShipmentStatusSource.Pull, M1000, M1000);

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(truoc, Anh(s));
        Assert.Null(s.ConfirmedAtUtc);
    }

    [Fact]
    public void TC55_BR004_D551_C2_doi_soat_dich_KHONG_ket_thuc_van_chiu_14_IgnoredStale()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, mocCuoi: M1005);
        var truoc = Anh(s);

        var d = ApNhan(s, ShipmentStatus.Returning, ShipmentStatusSource.Reconciliation, M1000, M1000);

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(truoc, Anh(s));
    }

    [Theory]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.Returned)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returned, ShipmentStatus.Delivered)]
    public void TC55_BR003_D551_C2_van_don_da_hap_thu_khong_duoc_ngoai_le_D543_Q2_giu_IgnoredStale(ShipmentStatus hapThu, ShipmentStatus dich)
    {
        var s = VanDon(hapThu, ShipmentStatusSource.Reconciliation, mocCuoi: M1005, daXacNhan: M1005);
        var truoc = Anh(s);

        var d = ApNhan(s, dich, ShipmentStatusSource.Reconciliation, hangBao: M1000, nhan: M1000);

        Assert.Equal(ProviderEventDecisionKind.IgnoredStale, d.Kind);
        Assert.Equal(hapThu, s.Status);
        Assert.Equal(truoc, Anh(s));
    }

    // ═════════════════════════ TC-56 — D-551 A2: kẹp mốc tương lai + Kind = Local ⇒ ném ═════════════════════════
    // BR-SHP-002-003 (mốc #14), BR-SHP-002-005 (sự kiện thật về sau không bị IgnoredStale oan).

    [Theory]
    [InlineData(7 * 60)]             // +7 giờ — giờ VN không offset đọc thành UTC
    [InlineData(60 * 24 * 365 * 73)] // ~ năm 2099 (đồng hồ hãng hỏng)
    public void TC56_BR003_D551_A2_moc_hang_o_tuong_lai_bi_kep_ve_ReceivedAtUtc_su_kien_that_sau_do_van_ap_duoc(int phutLech)
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: M1000);
        var nhan1 = T0.AddMinutes(10);

        var dau = ApNhan(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, hangBao: nhan1.AddMinutes(phutLech), nhan: nhan1);

        Assert.Equal(ProviderEventDecisionKind.Applied, dau.Kind);
        Assert.Equal(nhan1, s.LastProviderEventAtUtc);   // mốc đã KẸP — không phải giá trị hãng

        var that = ApNhan(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, hangBao: nhan1.AddMinutes(1), nhan: nhan1.AddMinutes(1), coLyDo: true, ma: "FAILED");

        Assert.Equal(ProviderEventDecisionKind.Applied, that.Kind);   // không IgnoredStale oan
        Assert.Equal(ShipmentStatus.DeliveryFailed, s.Status);
        Assert.Equal(nhan1.AddMinutes(1), s.LastProviderEventAtUtc);
    }

    [Fact]
    public void TC56_BR003_D551_A2_moc_hang_lech_6_phut_tuong_lai_cung_bi_kep_nguong_5_phut_chi_la_nguong_log_o_ben_goi()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: M1000);
        var nhan = T0.AddMinutes(10);

        var d = ApNhan(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, hangBao: nhan.AddMinutes(6), nhan: nhan);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(nhan, s.LastProviderEventAtUtc);
        Assert.Equal(TimeSpan.FromMinutes(5), Shipment.ProviderClockSkewWarnThreshold);
    }

    [Fact]
    public void TC56_BR003_D551_A2_moc_hang_nho_hon_ReceivedAtUtc_dung_moc_hang_va_thieu_moc_hang_dung_ReceivedAtUtc()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: null);

        var a = ApNhan(s, ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, hangBao: M1005, nhan: T0.AddMinutes(30));
        Assert.Equal(ProviderEventDecisionKind.Applied, a.Kind);
        Assert.Equal(M1005, s.LastProviderEventAtUtc);   // min = mốc hãng

        var b = ApNhan(s, ShipmentStatus.DeliveryFailed, ShipmentStatusSource.Webhook, hangBao: null, nhan: T0.AddMinutes(40), coLyDo: true);
        Assert.Equal(ProviderEventDecisionKind.Applied, b.Kind);
        Assert.Equal(T0.AddMinutes(40), s.LastProviderEventAtUtc);   // thiếu mốc hãng ⇒ ReceivedAtUtc
    }

    [Theory]
    [InlineData("providerOccurredAtUtc")]
    [InlineData("receivedAtUtc")]
    [InlineData("nowUtc")]
    public void TC56_BR003_D551_A2_Kind_Local_o_mot_trong_ba_thoi_diem_NEM_ArgumentException_khong_doi_truong_nao(string thamSo)
    {
        var local = DateTime.SpecifyKind(T0, DateTimeKind.Local);
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: M1000, maHang: "CU");
        var truoc = Anh(s);

        var ex = Assert.Throws<ArgumentException>(() => s.ApplyProviderEvent(
            ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, "MOI",
            providerOccurredAtUtc: thamSo == "providerOccurredAtUtc" ? local : T0.AddMinutes(10),
            receivedAtUtc: thamSo == "receivedAtUtc" ? local : T0.AddMinutes(10),
            hasCarrierReason: false,
            nowUtc: thamSo == "nowUtc" ? local : Now));

        Assert.Equal(thamSo, ex.ParamName);
        Assert.Equal(truoc, Anh(s));
    }

    [Fact]
    public void TC56_BR003_D551_A2_Kind_Unspecified_van_nhan_khong_doi_quy_uoc_o_ben_goi()
    {
        var s = VanDon(ShipmentStatus.InTransit, ShipmentStatusSource.Webhook, mocCuoi: M1000);
        var khongRo = DateTime.SpecifyKind(T0.AddMinutes(10), DateTimeKind.Unspecified);

        var d = s.ApplyProviderEvent(ShipmentStatus.OutForDelivery, ShipmentStatusSource.Webhook, "RAW", khongRo, khongRo, false, Now);

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
    }
}

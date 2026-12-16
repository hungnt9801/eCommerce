using System.Reflection;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` N257 lượt QA 2 — <b>TC-54 (D-550)</b> tầng UNIT: hợp đồng của <c>Shipment.ApplyProviderEvent</c> + <c>ShipmentEtoFactory</c> mà reconciler dựa vào khi chọn nguồn theo cờ
/// <c>IsConfirmedByCarrier</c> (cờ <c>false</c> ⇒ nguồn <c>Pull</c>; cờ <c>true</c> ⇒ <c>Reconciliation</c>). Việc CHỌN nguồn theo cờ nằm trong <c>ShipmentReconciler.ApplyInUnitOfWorkAsync</c>
/// (cần DB + UoW + outbox) nên được chứng minh ở integration (<c>ShippingHubW212dHostTests.TC54_*</c>, <c>ShippingHubW212eHostTests.TC54_*</c>) + negative control NC-99/NC-100.
/// </summary>
public class ShippingHubTc54ConfirmFlagTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);

    private static void Dat(Shipment s, string thuocTinh, object? giaTri)
        => typeof(Shipment).GetProperty(thuocTinh, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, giaTri);

    private static Shipment VanDon(ShipmentStatus status)
    {
        var orderId = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), Guid.NewGuid(), orderId, "DH-54", 1, "pos", "ghn",
            ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", T0);
        Dat(s, nameof(Shipment.Status), status);
        Dat(s, nameof(Shipment.StatusSource), ShipmentStatusSource.Webhook);
        Dat(s, nameof(Shipment.ProviderTrackingCode), "TRK-54");
        Dat(s, nameof(Shipment.LastProviderEventAtUtc), T0);
        return s;
    }

    private static ShipmentEvent Su()
        => new(Guid.NewGuid(), null, "ghn", "reconcile:run:" + Guid.NewGuid().ToString("N"), "TRK-54", "RAW", T0.AddMinutes(10), Now.AddMinutes(-1), new string('a', 64), 1, "{}", null, "corr-54");

    private static ProviderEventDecision Ap(Shipment s, ShipmentStatus dich, ShipmentStatusSource nguon)
        => s.ApplyProviderEvent(dich, nguon, "RAW", T0.AddMinutes(10), T0.AddMinutes(30), hasCarrierReason: false, nowUtc: Now);

    /// <summary>TC-54 (a)(c): cờ false ⇒ reconciler đi nguồn <c>Pull</c> ⇒ chỉ ghi nhận chờ — 0 ConfirmedAtUtc, StatusSource/Status không đổi, 0 ETO.</summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    public void TC54_BR004_D550_a_c_nguon_Pull_Delivered_Returned_PendingConfirmation_0_ConfirmedAt_StatusSource_khong_doi_0_ETO(ShipmentStatus tu, ShipmentStatus dich)
    {
        var s = VanDon(tu);

        var d = Ap(s, dich, ShipmentStatusSource.Pull);

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Equal(ShipmentEventStatus.PendingConfirmation, d.EventStatus);
        Assert.Equal(tu, s.Status);
        Assert.Equal(dich, s.PendingConfirmStatus);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.Equal(ShipmentStatusSource.Webhook, s.StatusSource);
        Assert.Empty(ShipmentEtoFactory.ForProviderEvent(s, d, Su()));
    }

    /// <summary>TC-54 (b)(c): cờ true ⇒ nguồn <c>Reconciliation</c> ⇒ Applied + Reconciliation + ConfirmedAtUtc + ĐÚNG 1 ETO Delivered (hoặc Returned) kèm StatusChanged, không ETO của loại kia.</summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    public void TC54_BR004_D550_b_c_nguon_Reconciliation_Applied_ConfirmedAt_1_ETO_dung_loai(ShipmentStatus tu, ShipmentStatus dich)
    {
        var s = VanDon(tu);

        var d = Ap(s, dich, ShipmentStatusSource.Reconciliation);
        var etos = ShipmentEtoFactory.ForProviderEvent(s, d, Su());

        Assert.Equal(ProviderEventDecisionKind.Applied, d.Kind);
        Assert.Equal(dich, s.Status);
        Assert.Equal(ShipmentStatusSource.Reconciliation, s.StatusSource);
        Assert.Equal(Now, s.ConfirmedAtUtc);
        Assert.Null(s.PendingConfirmStatus);
        Assert.Single(etos, e => e is ShipmentStatusChangedEto);
        if (dich == ShipmentStatus.Delivered)
        {
            Assert.Single(etos, e => e is ShipmentDeliveredEto);
            Assert.DoesNotContain(etos, e => e is ShipmentReturnedEto);
        }
        else
        {
            Assert.Single(etos, e => e is ShipmentReturnedEto);
            Assert.DoesNotContain(etos, e => e is ShipmentDeliveredEto);
        }
    }

    /// <summary>TC-54 (d): nguồn <c>Webhook</c> (đường duy nhất của webhook — không đọc cờ) với Delivered/Returned luôn PendingConfirmation, 0 ConfirmedAtUtc, 0 ETO.</summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.Returning, ShipmentStatus.Returned)]
    public void TC54_BR004_D550_d_nguon_Webhook_Delivered_Returned_luon_PendingConfirmation_khong_phu_thuoc_co(ShipmentStatus tu, ShipmentStatus dich)
    {
        var s = VanDon(tu);

        var d = Ap(s, dich, ShipmentStatusSource.Webhook);

        Assert.Equal(ProviderEventDecisionKind.PendingConfirmation, d.Kind);
        Assert.Null(s.ConfirmedAtUtc);
        Assert.Equal(tu, s.Status);
        Assert.Empty(ShipmentEtoFactory.ForProviderEvent(s, d, Su()));
    }

    /// <summary>TC-54: mapper trả cờ cùng trạng thái trong MỘT bản ghi (<c>CarrierStatusResolution</c>) — không tách hai lần tra (cùng một dòng cho cả trạng thái và cờ).</summary>
    [Fact]
    public void TC54_BR004_D550_CarrierStatusResolution_mang_trang_thai_va_co_cung_mot_ban_ghi()
    {
        var kq = new CarrierStatusResolution(ShipmentStatus.Delivered, IsConfirmedByCarrier: true);

        Assert.Equal(ShipmentStatus.Delivered, kq.InternalStatus);
        Assert.True(kq.IsConfirmedByCarrier);
        Assert.NotEqual(kq, kq with { IsConfirmedByCarrier = false });
        Assert.Equal(new[] { nameof(CarrierStatusResolution.InternalStatus), nameof(CarrierStatusResolution.IsConfirmedByCarrier) },
            typeof(CarrierStatusResolution).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "EqualityContract").Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
    }
}

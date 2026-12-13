using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2c` (phiên `N237`) — **enum lưu DB: số ĐÍCH DANH** (`D-17`, `D-114` Q16, `SHP-001-arch` §4 "Enum lưu DB"). Đã ghi DB thì KHÔNG đổi
/// số, chỉ thêm ở **cuối**: test so **toàn bộ** cặp tên→số (thêm/xoá/đổi một giá trị đều đỏ — thêm cuối phải kèm sửa test này cùng PR, có chủ đích).
/// 🚨 Số `ShipmentStatus` KHÔNG xếp theo tiến độ (`DeliveryFailed = 4`, `Redelivery = 5`) và CHECK của DB cứng theo số
/// (`CK_ShpShipments_PhiKhiCoTrangThaiHang` dùng 9–12, `CK_ShpShipments_BR004` dùng 7/8 + `StatusSource = 1`) ⇒ đổi số = CHECK sai im lặng.
/// </summary>
public class ShippingHubEnumTests
{
    private static Dictionary<string, int> Map<T>() where T : struct, Enum
        => Enum.GetValues<T>().ToDictionary(v => v.ToString(), v => Convert.ToInt32(v), StringComparer.Ordinal);

    [Fact]
    public void D17_ShipmentStatus_dung_13_gia_tri_so_dich_danh()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Created"] = 0, ["PickedUp"] = 1, ["InTransit"] = 2, ["OutForDelivery"] = 3, ["DeliveryFailed"] = 4, ["Redelivery"] = 5,
            ["Returning"] = 6, ["Delivered"] = 7, ["Returned"] = 8, ["Cancelled"] = 9, ["Draft"] = 10, ["Submitting"] = 11, ["SubmitFailed"] = 12,
        }, Map<ShipmentStatus>());
    }

    /// <summary>`Command = 4` (`D-516` (2), G2): số 4 cố định — CHECK BR-004 chỉ cho `Reconciliation = 1` vào `Delivered`/`Returned`, `4` KHÔNG vào được.</summary>
    [Fact]
    public void D516_ShipmentStatusSource_dung_5_gia_tri_Command_la_4_Reconciliation_la_1()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Webhook"] = 0, ["Reconciliation"] = 1, ["Manual"] = 2, ["Pull"] = 3, ["Command"] = 4,
        }, Map<ShipmentStatusSource>());
        Assert.Equal(4, (int)ShipmentStatusSource.Command);
        Assert.Equal(1, (int)ShipmentStatusSource.Reconciliation);
    }

    [Fact]
    public void D17_ShipmentAttemptResult_dung_5_gia_tri_so_dich_danh()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Created"] = 0, ["Rejected"] = 1, ["TransientFailure"] = 2, ["DuplicateIgnored"] = 3, ["Cancelled"] = 4,
        }, Map<ShipmentAttemptResult>());
    }

    [Fact]
    public void D17_CarrierAddressModel_ShippingRateSource_CarrierFailureKind_so_dich_danh()
    {
        Assert.Equal(new Dictionary<string, int> { ["TwoLevel"] = 0, ["ThreeLevel"] = 1, ["Both"] = 2 }, Map<CarrierAddressModel>());
        Assert.Equal(new Dictionary<string, int> { ["Manual"] = 0, ["SyncedFromCarrier"] = 1 }, Map<ShippingRateSource>());
        Assert.Equal(new Dictionary<string, int> { ["None"] = 0, ["Business"] = 1, ["Transient"] = 2, ["Configuration"] = 3 }, Map<CarrierFailureKind>());
    }

    /// <summary>Cả 6 enum lưu bằng `int` (không `byte`/`long`) — cột DB là `integer`.</summary>
    [Fact]
    public void D17_ca_6_enum_co_kieu_nen_int()
    {
        foreach (var t in new[] { typeof(ShipmentStatus), typeof(ShipmentStatusSource), typeof(ShipmentAttemptResult),
                     typeof(CarrierAddressModel), typeof(ShippingRateSource), typeof(CarrierFailureKind) })
        {
            Assert.Equal(typeof(int), Enum.GetUnderlyingType(t));
        }
    }

    /// <summary>
    /// Số trong CHECK của DB khớp số enum (CHECK viết bằng số thô — nếu enum đổi số mà CHECK không đổi, DB cho/chặn SAI trạng thái).
    /// Đối chiếu từng hằng số mà `ShippingHubDbContextModelCreatingExtensions` dùng.
    /// </summary>
    [Fact]
    public void D516_so_trong_CHECK_cua_DB_khop_so_enum()
    {
        // PhiKhiCoTrangThaiHang: miễn 9/10/11/12 = Cancelled/Draft/Submitting/SubmitFailed.
        Assert.Equal(new[] { 9, 10, 11, 12 }, new[] { ShipmentStatus.Cancelled, ShipmentStatus.Draft, ShipmentStatus.Submitting, ShipmentStatus.SubmitFailed }.Select(s => (int)s));
        // BR004: 7/8 = Delivered/Returned, StatusSource = 1 = Reconciliation.
        Assert.Equal(new[] { 7, 8 }, new[] { ShipmentStatus.Delivered, ShipmentStatus.Returned }.Select(s => (int)s));
        // Created_TrackingCode (shipment): Status <> 0 ⇒ 0 = Created; attempt: Result 0 = Created, 4 = Cancelled (AttemptNo = 0).
        Assert.Equal(0, (int)ShipmentStatus.Created);
        Assert.Equal(0, (int)ShipmentAttemptResult.Created);
        Assert.Equal(4, (int)ShipmentAttemptResult.Cancelled);
    }

    [Fact]
    public void Hang_ten_cot_va_hang_seed_ghn()
    {
        Assert.Equal("Shp", ShippingHubConsts.DbTablePrefix);
        Assert.Equal("ghn", ShippingHubConsts.GhnProviderCode);
        Assert.True(ShippingHubConsts.GhnProviderCode.Length <= ShippingHubConsts.ProviderCodeMaxLength);
        Assert.Equal("eCommerce:Shipping:0101", ShippingHubErrorCodes.CarrierNotConfigured);
        Assert.Equal(18, ShippingHubConsts.MoneyPrecision);
        Assert.Equal(4, ShippingHubConsts.MoneyScale);
    }
}

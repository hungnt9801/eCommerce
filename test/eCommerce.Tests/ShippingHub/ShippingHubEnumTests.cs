using System.Reflection;
using System.Text.RegularExpressions;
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

    /// <summary>`SHP-002` W21-2a — `ShipmentEventStatus` số ĐÍCH DANH (D-17): trigger BR-005 cứng theo `OLD."Status" &lt;&gt; 0` ⇒ `Received` PHẢI = 0; thêm chỉ ở cuối.</summary>
    [Fact]
    public void D17_ShipmentEventStatus_dung_7_gia_tri_so_dich_danh__Received_la_0__kieu_nen_int()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Received"] = 0, ["Applied"] = 1, ["Duplicate"] = 2, ["IgnoredStale"] = 3, ["Rejected"] = 4, ["Unmatched"] = 5, ["PendingConfirmation"] = 6,
        }, Map<ShipmentEventStatus>());
        Assert.Equal(0, (int)ShipmentEventStatus.Received);
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(ShipmentEventStatus)));
    }

    /// <summary>`SHP-002` W21-2a — `ShipmentDiscrepancyKind` số ĐÍCH DANH (D-17); `UnmatchedEvent = 5` là giữ chỗ (D-536 AQ4); `6`/`7` thêm cuối bởi `SHP-003` (W28-2a).</summary>
    [Fact]
    public void D17_ShipmentDiscrepancyKind_dung_8_gia_tri_so_dich_danh__kieu_nen_int()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["StatusMismatch"] = 0, ["StuckInTransit"] = 1, ["WebhookOnly"] = 2, ["AmountMismatch"] = 3, ["UnmappedStatusCode"] = 4, ["UnmatchedEvent"] = 5,
            ["CodAdjustNotApplied"] = 6, ["CodAdjustUnknown"] = 7,
        }, Map<ShipmentDiscrepancyKind>());
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(ShipmentDiscrepancyKind)));
    }

    /// <summary>`SHP-003` W28-2a — `CodAdjustmentStatus` số ĐÍCH DANH (D-17): partial UNIQUE `…_Open` dùng 0,1,2,3,6; CHECK dùng 2,3,5 — đổi số ⇒ DB chặn sai trạng thái im lặng.</summary>
    [Fact]
    public void D17_CodAdjustmentStatus_dung_9_gia_tri_so_dich_danh__kieu_nen_int()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Requested"] = 0, ["PendingApproval"] = 1, ["OtpSent"] = 2, ["OtpFailed"] = 3, ["OtpExpired"] = 4,
            ["Confirmed"] = 5, ["Unknown"] = 6, ["Failed"] = 7, ["Rejected"] = 8,
        }, Map<CodAdjustmentStatus>());
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(CodAdjustmentStatus)));
    }

    /// <summary>`SHP-003` W28-2a — `ShipmentCodRecordStatus` số ĐÍCH DANH (D-17): CHECK `_ReconLine` dùng 1,2,3; backfill dùng 0/4.</summary>
    [Fact]
    public void D17_ShipmentCodRecordStatus_dung_5_gia_tri_so_dich_danh__kieu_nen_int()
    {
        Assert.Equal(new Dictionary<string, int>
        {
            ["Pending"] = 0, ["Collected"] = 1, ["Remitted"] = 2, ["Reconciled"] = 3, ["Cancelled"] = 4,
        }, Map<ShipmentCodRecordStatus>());
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(ShipmentCodRecordStatus)));
    }

    /// <summary>
    /// D-512 ⑥ / D-539 — dải mã lỗi: mọi hằng `ShippingHubErrorCodes` khớp `eCommerce:Shipping:0[123]xx`, tên PascalCase, KHÔNG trùng giá trị,
    /// tổng 38, dải 01xx = 0101–0113 liên tục, dải 02xx = 0201–0210 liên tục, dải 03xx = 0301–0315 liên tục (SHP-003, W28-2a) (không lỗ, không nhảy cóc).
    /// </summary>
    [Fact]
    public void D512_ShippingHubErrorCodes_dai_ma__moi_hang_khop_regex_0_1_2_3_xx__ten_PascalCase__0_trung__tong_38__01xx_0101_0113__02xx_0201_0210__03xx_0301_0315_lien_tuc()
    {
        var hang = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (Ten: f.Name, Ma: (string)f.GetRawConstantValue()!))
            .ToList();

        var regexMa = new Regex(@"^eCommerce:Shipping:0[123][0-9]{2}$");
        var regexTen = new Regex(@"^[A-Z][A-Za-z0-9]*$");
        foreach (var (ten, ma) in hang)
        {
            Assert.True(regexMa.IsMatch(ma), $"{ten} = '{ma}' không khớp dải eCommerce:Shipping:0[123]xx.");
            Assert.True(regexTen.IsMatch(ten), $"Tên hằng '{ten}' không phải PascalCase.");
        }

        Assert.Equal(hang.Count, hang.Select(h => h.Ma).Distinct(StringComparer.Ordinal).Count()); // 0 giá trị trùng
        Assert.Equal(38, hang.Count);

        var so = hang.Select(h => int.Parse(h.Ma[^4..])).OrderBy(x => x).ToList();
        Assert.Equal(Enumerable.Range(101, 13), so.Where(n => n is >= 100 and < 200)); // 0101–0113 liên tục
        Assert.Equal(Enumerable.Range(201, 10), so.Where(n => n is >= 200 and < 300)); // 0201–0210 liên tục
        Assert.Equal(Enumerable.Range(301, 15), so.Where(n => n is >= 300 and < 400)); // 0301–0315 liên tục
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

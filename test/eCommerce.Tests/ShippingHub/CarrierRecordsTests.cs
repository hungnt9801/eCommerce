using System.Reflection;
using eCommerce.ShippingHub.Carriers;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2e` (phiên `N238`, vai `qa`) — bất biến <c>D-129</c> của các record cổng adapter (`SHP-001` §6.1): dựng sai ⇒ NÉM đúng loại; dựng đúng ⇒ ok;
/// thuộc tính chỉ-đọc nên <c>with</c> KHÔNG thể đổi giá trị (không bỏ qua bất biến). Hàm thuần, 0 DI, 0 giả lập.
/// </summary>
public class CarrierRecordsTests
{
    internal static CarrierAddress Dia(string ten = "Nguyen Van A", string sdt = "0912345678", string dc = "1 Le Loi")
        => new(ten, sdt, dc, "P1", "Province", "D1", "District", "W1", "Ward");

    internal static CarrierCreateShipmentRequest Req(string code = "order-1", int gram = 500, long cod = 0, string ccy = "VND", IReadOnlyList<CarrierShipmentItem>? items = null)
        => new(code, Dia(), Dia("Kho", "0900000001", "Kho 1"), gram, cod, ccy, null, null, items ?? new[] { new CarrierShipmentItem("SKU1", 1m, 100) }, "corr-1");

    // ═════════════════════════ CarrierAddress ═════════════════════════

    [Theory]
    [InlineData(null, "0912345678", "dc")]
    [InlineData("", "0912345678", "dc")]
    [InlineData("  ", "0912345678", "dc")]
    [InlineData("ten", null, "dc")]
    [InlineData("ten", " ", "dc")]
    [InlineData("ten", "0912345678", null)]
    [InlineData("ten", "0912345678", "")]
    public void D129_CarrierAddress_ten_sdt_diachi_rong_NEM_ArgumentException(string? ten, string? sdt, string? dc)
        => Assert.Throws<ArgumentException>(() => new CarrierAddress(ten!, sdt!, dc!, null, null, null, null, null, null));

    [Fact]
    public void D129_CarrierAddress_quá_độ_dài_NEM_va_dung_ok_ca_hai_cap()
    {
        Assert.Throws<ArgumentException>(() => new CarrierAddress(new string('a', ShippingHubConsts.RecipientNameMaxLength + 1), "1", "dc", null, null, null, null, null, null));
        Assert.Throws<ArgumentException>(() => new CarrierAddress("n", new string('1', ShippingHubConsts.RecipientPhoneMaxLength + 1), "dc", null, null, null, null, null, null));

        var haiCap = new CarrierAddress("n", "1", "dc", "P", null, null, null, "W", null);
        Assert.Null(haiCap.DistrictCode);
        Assert.Equal("W", haiCap.WardCode);
        var baCap = Dia();
        Assert.Equal("D1", baCap.DistrictCode);
    }

    // ═════════════════════════ CarrierShipmentItem ═════════════════════════

    [Theory]
    [InlineData("SKU", 0, 0)]
    [InlineData("SKU", -1, 0)]
    [InlineData("SKU", 1, -1)]
    public void D129_ShipmentItem_quantity_khong_duong_hoac_can_am_NEM_ArgumentOutOfRange(string sku, double q, int g)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new CarrierShipmentItem(sku, (decimal)q, g));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void D129_ShipmentItem_sku_rong_NEM_ArgumentException(string? sku)
        => Assert.Throws<ArgumentException>(() => new CarrierShipmentItem(sku!, 1m, 0));

    [Fact]
    public void D129_ShipmentItem_dung_ok__can_0g_hop_le_va_quantity_nho_0_001()
    {
        var i = new CarrierShipmentItem("SKU", 0.001m, 0);
        Assert.Equal(0.001m, i.Quantity);
        Assert.Equal(0, i.WeightGrams);
    }

    // ═════════════════════════ CarrierCreateShipmentRequest ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void D129_CreateRequest_ClientOrderCode_rong_NEM(string? code)
        => Assert.Throws<ArgumentException>(() => Req(code!));

    [Fact]
    public void D129_CreateRequest_ClientOrderCode_bien_64_ok_65_NEM_khong_cat()
    {
        var ok = Req(new string('a', ShippingHubConsts.ClientOrderCodeMaxLength));
        Assert.Equal(ShippingHubConsts.ClientOrderCodeMaxLength, ok.ClientOrderCode.Length);
        Assert.Throws<ArgumentException>(() => Req(new string('a', ShippingHubConsts.ClientOrderCodeMaxLength + 1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void D129_CreateRequest_TotalWeightGrams_khong_duong_NEM(int gram)
        => Assert.Throws<ArgumentOutOfRangeException>(() => Req(gram: gram));

    [Fact]
    public void D129_CreateRequest_Cod_am_NEM_0_ok_va_long_lon_ok()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Req(cod: -1));
        Assert.Equal(0, Req(cod: 0).CodAmountMinorUnits);
        Assert.Equal(long.MaxValue, Req(cod: long.MaxValue).CodAmountMinorUnits);
    }

    [Theory]
    [InlineData("vnd")]
    [InlineData("VN")]
    [InlineData("VNDX")]
    [InlineData("")]
    [InlineData(null)]
    public void D129_CreateRequest_CurrencyCode_sai_NEM(string? ccy)
        => Assert.Throws<ArgumentException>(() => Req(ccy: ccy!));

    [Fact]
    public void D129_CreateRequest_null_ToAddress_FromAddress_Items_va_phan_tu_null_NEM()
    {
        var items = new[] { new CarrierShipmentItem("S", 1m, 1) };
        Assert.Throws<ArgumentNullException>(() => new CarrierCreateShipmentRequest("c", null!, Dia(), 1, 0, "VND", null, null, items, "k"));
        Assert.Throws<ArgumentNullException>(() => new CarrierCreateShipmentRequest("c", Dia(), null!, 1, 0, "VND", null, null, items, "k"));
        Assert.Throws<ArgumentNullException>(() => new CarrierCreateShipmentRequest("c", Dia(), Dia(), 1, 0, "VND", null, null, null!, "k"));
        Assert.Throws<ArgumentException>(() => new CarrierCreateShipmentRequest("c", Dia(), Dia(), 1, 0, "VND", null, null, new CarrierShipmentItem?[] { null }!, "k"));
        Assert.Throws<ArgumentException>(() => new CarrierCreateShipmentRequest("c", Dia(), Dia(), 1, 0, "VND", null, null, items, " "));
    }

    [Fact]
    public void D129_CreateRequest_Items_la_ban_sao__sua_danh_sach_goc_khong_doi_request()
    {
        var goc = new List<CarrierShipmentItem> { new("S1", 1m, 1) };
        var r = Req(items: goc);
        goc.Add(new CarrierShipmentItem("S2", 1m, 1));
        Assert.Single(r.Items);
    }

    // ═════════════════════════ CarrierCancelRequest ═════════════════════════

    [Theory]
    [InlineData(null, "c", "r", "k")]
    [InlineData("", "c", "r", "k")]
    [InlineData("t", "", "r", "k")]
    [InlineData("t", "c", " ", "k")]
    [InlineData("t", "c", "r", null)]
    public void D129_CancelRequest_truong_rong_NEM(string? track, string? client, string? reason, string? corr)
        => Assert.Throws<ArgumentException>(() => new CarrierCancelRequest(track!, client!, reason!, corr!));

    [Fact]
    public void D129_CancelRequest_dung_ok()
    {
        var r = new CarrierCancelRequest("t", "c", "r", "k");
        Assert.Equal("t", r.ProviderTrackingCode);
        Assert.Equal("k", r.CorrelationId);
    }

    // ═════════════════════════ CarrierCancelResult ═════════════════════════

    [Fact]
    public void D129_CancelResult_Ok_hop_le_va_Failure_3_loai_hop_le()
    {
        var ok = CarrierCancelResult.Ok();
        Assert.True(ok.Success);
        Assert.Equal(CarrierFailureKind.None, ok.FailureKind);
        Assert.Null(ok.FailureCode);

        foreach (var k in new[] { CarrierFailureKind.Business, CarrierFailureKind.Transient, CarrierFailureKind.Configuration })
        {
            var f = CarrierCancelResult.Failure(k, "eCommerce:Shipping:0103", "msg");
            Assert.False(f.Success);
            Assert.Equal(k, f.FailureKind);
        }
    }

    [Theory]
    [InlineData(true, "x", CarrierFailureKind.None)]      // thành công mà có mã lỗi
    [InlineData(true, null, CarrierFailureKind.Business)] // thành công mà có loại lỗi
    [InlineData(false, null, CarrierFailureKind.Business)]
    [InlineData(false, "", CarrierFailureKind.Transient)]
    [InlineData(false, "  ", CarrierFailureKind.Configuration)]
    [InlineData(false, "c", CarrierFailureKind.None)]
    public void D129_CancelResult_to_hop_sai_NEM_ArgumentException(bool ok, string? code, CarrierFailureKind kind)
        => Assert.Throws<ArgumentException>(() => new CarrierCancelResult(ok, code, kind, null));

    [Fact]
    public void D129_CancelResult_enum_ngoai_tap_NEM()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new CarrierCancelResult(false, "c", (CarrierFailureKind)99, null));

    // ═════════════════════════ CarrierFeeResult ═════════════════════════

    [Fact]
    public void D129_FeeResult_Ok_phi_0_hop_le__Failure_khong_mang_phi()
    {
        var ok = CarrierFeeResult.Ok(0m, "VND");
        Assert.True(ok.Success);
        Assert.Equal(0m, ok.Fee);
        Assert.Null(ok.FailureCode);

        var f = CarrierFeeResult.Failure(CarrierFailureKind.Transient, "eCommerce:Shipping:0113", "m");
        Assert.False(f.Success);
        Assert.Null(f.Fee);
        Assert.Null(f.CurrencyCode);
    }

    [Fact]
    public void D129_FeeResult_Success_to_hop_sai_NEM()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierFeeResult.Ok(-0.01m, "VND"));                              // phí âm
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(true, null, "VND", null, CarrierFailureKind.None, null)); // thiếu phí
        Assert.Throws<ArgumentException>(() => CarrierFeeResult.Ok(1m, ""));                                                // thiếu tiền tệ
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(true, 1m, "VND", "c", CarrierFailureKind.None, null));   // có mã lỗi
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(true, 1m, "VND", null, CarrierFailureKind.Business, null)); // có loại lỗi
    }

    [Fact]
    public void D129_FeeResult_Failure_to_hop_sai_NEM__khong_co_phi_mot_nua()
    {
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(false, 5m, null, "c", CarrierFailureKind.Business, null)); // có phí
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(false, null, null, "c", CarrierFailureKind.None, null));
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(false, null, null, null, CarrierFailureKind.Business, null));
        Assert.Throws<ArgumentException>(() => new CarrierFeeResult(false, null, null, " ", CarrierFailureKind.Business, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CarrierFeeResult(false, null, null, "c", (CarrierFailureKind)7, null));
    }

    // ═════════════════════════ CarrierLookupResult ═════════════════════════

    [Fact]
    public void D129_LookupResult_NotFound_Existing_Failure_hop_le()
    {
        var nf = CarrierLookupResult.NotFound();
        Assert.True(nf.Success);
        Assert.False(nf.Found);

        var ex = CarrierLookupResult.Existing("T1", 100m, "VND");
        Assert.True(ex.Found);
        Assert.Equal("T1", ex.ProviderTrackingCode);

        var f = CarrierLookupResult.Failure(CarrierFailureKind.Transient, "c", "m");
        Assert.False(f.Success);
        Assert.False(f.Found);
    }

    [Fact]
    public void D129_LookupResult_to_hop_sai_NEM()
    {
        Assert.Throws<ArgumentException>(() => CarrierLookupResult.Existing("", null, null));                                               // Found mà không mã
        Assert.Throws<ArgumentException>(() => new CarrierLookupResult(false, true, "T", null, null, "c", CarrierFailureKind.Business, null)); // lỗi mà Found
        Assert.Throws<ArgumentException>(() => new CarrierLookupResult(true, false, null, null, null, "c", CarrierFailureKind.None, null));    // ok mà có mã lỗi
        Assert.Throws<ArgumentException>(() => new CarrierLookupResult(true, false, null, null, null, null, CarrierFailureKind.Business, null));
        Assert.Throws<ArgumentException>(() => new CarrierLookupResult(false, false, null, null, null, null, CarrierFailureKind.Business, null));
        Assert.Throws<ArgumentException>(() => new CarrierLookupResult(false, false, null, null, null, "c", CarrierFailureKind.None, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierLookupResult.Existing("T", -1m, "VND"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CarrierLookupResult(false, false, null, null, null, "c", (CarrierFailureKind)42, null));
    }

    // ═════════════════════════ `with` không bỏ qua bất biến ═════════════════════════

    [Theory]
    [InlineData(typeof(CarrierAddress))]
    [InlineData(typeof(CarrierShipmentItem))]
    [InlineData(typeof(CarrierFeeResult))]
    [InlineData(typeof(CarrierCreateShipmentRequest))]
    [InlineData(typeof(CarrierCancelRequest))]
    [InlineData(typeof(CarrierCancelResult))]
    [InlineData(typeof(CarrierLookupResult))]
    public void D129_record_chi_doc__khong_co_setter_hay_init_nen_with_khong_the_doi_gia_tri(Type kieu)
    {
        var thuocTinh = kieu.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "EqualityContract").ToList();
        Assert.NotEmpty(thuocTinh);
        foreach (var p in thuocTinh)
            Assert.True(p.SetMethod is null, $"{kieu.Name}.{p.Name} có setter/init ⇒ `with` có thể bỏ qua bất biến D-129.");
    }
}

using eCommerce.ShippingHub.Carriers;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2e` — <c>ShippingCarrierProviderFactory</c> (`SHP-001-arch` §3.4): so mã KHÔNG phân biệt hoa/thường, mã lạ ⇒ <c>0101</c> (fail-closed),
/// trùng mã ⇒ NÉM lúc dựng, <c>TryGetLookup</c> (S6). Dùng <c>ServiceProvider</c> thật + provider giả (không stub "allow all").
/// </summary>
public class ShippingCarrierProviderFactoryTests
{
    private sealed class FakeProviderBase : IShippingCarrierProvider
    {
        public FakeProviderBase(string code) => ProviderCode = code;
        public string ProviderCode { get; }
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.TwoLevel;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeProviderA : IShippingCarrierProvider
    {
        public string ProviderCode => "ghn";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.TwoLevel;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeProviderWithLookup : IShippingCarrierProvider, IShippingCarrierLookup
    {
        public string ProviderCode => "ghtk";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.ThreeLevel;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierLookupResult> LookupByClientOrderCodeAsync(string clientOrderCode, CancellationToken ct = default) => Task.FromResult(CarrierLookupResult.NotFound());
    }

    /// <summary>Khai báo mã SAI khác mã đăng ký (lỗi cấu hình).</summary>
    private sealed class FakeProviderSaiMa : IShippingCarrierProvider
    {
        public string ProviderCode => "khac";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.TwoLevel;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static ShippingCarrierProviderFactory Dung(params ShippingCarrierProviderRegistration[] dk)
    {
        var sc = new ServiceCollection();
        sc.AddSingleton<FakeProviderA>();
        sc.AddSingleton<FakeProviderWithLookup>();
        sc.AddSingleton<FakeProviderSaiMa>();
        return new ShippingCarrierProviderFactory(sc.BuildServiceProvider(), dk);
    }

    private static ShippingCarrierProviderRegistration DkGhn => new("ghn", typeof(FakeProviderA));
    private static ShippingCarrierProviderRegistration DkGhtk => new("ghtk", typeof(FakeProviderWithLookup));

    [Theory]
    [InlineData("ghn")]
    [InlineData("GHN")]
    [InlineData("Ghn")]
    [InlineData("gHn")]
    public void Factory_Get_khong_phan_biet_hoa_thuong_cung_mot_provider(string ma)
    {
        var f = Dung(DkGhn);
        Assert.Same(f.Get("ghn"), f.Get(ma));
        Assert.True(f.IsSupported(ma));
    }

    [Theory]
    [InlineData("xyz")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ghn ")]
    public void Factory_Get_ma_la_NEM_BusinessException_0101_fail_closed(string ma)
    {
        var f = Dung(DkGhn);
        var ex = Assert.Throws<BusinessException>(() => f.Get(ma));
        Assert.Equal("eCommerce:Shipping:0101", ex.Code);
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.False(f.IsSupported(ma));
    }

    [Fact]
    public void Factory_Get_null_NEM_ArgumentNull_IsSupported_null_false()
    {
        var f = Dung(DkGhn);
        Assert.Throws<ArgumentNullException>(() => f.Get(null!));
        Assert.False(f.IsSupported(null!));
    }

    [Theory]
    [InlineData("ghn", "ghn")]
    [InlineData("ghn", "GHN")]
    [InlineData("Ghn", "gHN")]
    public void Factory_trung_ProviderCode_ke_ca_khac_hoa_thuong_NEM_luc_dung(string a, string b)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Dung(new ShippingCarrierProviderRegistration(a, typeof(FakeProviderA)), new ShippingCarrierProviderRegistration(b, typeof(FakeProviderWithLookup))));
        Assert.Contains("Trùng", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Factory_dang_ky_sai_NEM_luc_dung__ma_rong_kieu_khong_phai_provider()
    {
        Assert.Throws<InvalidOperationException>(() => Dung(new ShippingCarrierProviderRegistration(" ", typeof(FakeProviderA))));
        Assert.Throws<InvalidOperationException>(() => Dung(new ShippingCarrierProviderRegistration("x", typeof(string))));
        Assert.Throws<InvalidOperationException>(() => Dung(new ShippingCarrierProviderRegistration("x", null!)));
    }

    [Fact]
    public void Factory_provider_khai_ma_khac_ma_dang_ky_NEM_InvalidOperation()
    {
        var f = Dung(new ShippingCarrierProviderRegistration("ghn", typeof(FakeProviderSaiMa)));
        Assert.Throws<InvalidOperationException>(() => f.Get("ghn"));
    }

    [Fact]
    public void Factory_TryGetLookup_provider_khong_cai_lookup_la_null__GHN_hom_nay()
    {
        var f = Dung(DkGhn, DkGhtk);
        Assert.Null(f.TryGetLookup("ghn"));
        Assert.Null(f.TryGetLookup("GHN"));
    }

    [Fact]
    public void Factory_TryGetLookup_ma_la_la_null_khong_NEM()
    {
        var f = Dung(DkGhn);
        Assert.Null(f.TryGetLookup("xyz"));
        Assert.Null(f.TryGetLookup(""));
        Assert.Null(f.TryGetLookup(null!));
    }

    [Fact]
    public void Factory_TryGetLookup_provider_co_cai_lookup_tra_dung_instance_khong_phan_biet_hoa_thuong()
    {
        var f = Dung(DkGhn, DkGhtk);
        var lookup = f.TryGetLookup("GHTK");
        Assert.NotNull(lookup);
        Assert.Same(f.Get("ghtk"), lookup);
        Assert.Equal("ghtk", lookup.ProviderCode);
    }

    [Fact]
    public void Factory_nhieu_hang_Get_tra_dung_hang()
    {
        var f = Dung(DkGhn, DkGhtk);
        Assert.IsType<FakeProviderA>(f.Get("ghn"));
        Assert.IsType<FakeProviderWithLookup>(f.Get("ghtk"));
        Assert.Equal(CarrierAddressModel.ThreeLevel, f.Get("ghtk").SupportedAddressModel);
    }

    [Fact]
    public void Factory_ctor_null_NEM()
    {
        var sp = new ServiceCollection().BuildServiceProvider();
        Assert.Throws<ArgumentNullException>(() => new ShippingCarrierProviderFactory(null!, Array.Empty<ShippingCarrierProviderRegistration>()));
        Assert.Throws<ArgumentNullException>(() => new ShippingCarrierProviderFactory(sp, null!));
    }

    // dùng để tránh cảnh báo "không dùng" cho lớp cơ sở dùng ở file khác trong tương lai
    [Fact]
    public void Factory_provider_co_dinh_ProviderCode_theo_ctor()
        => Assert.Equal("zz", new FakeProviderBase("zz").ProviderCode);
}

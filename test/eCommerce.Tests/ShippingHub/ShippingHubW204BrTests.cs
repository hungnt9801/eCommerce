using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Address.Carrier;
using eCommerce.HttpApi.Controllers;
using eCommerce.Kernel.Money;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` `W20-4` (phiên `N244`, vai `qa`, bước F4) — phủ 3 BR chưa gắn mã trong testplan: <b>BR-SHP-001-001</b> (`TC-33`),
/// <b>BR-SHP-001-007</b> (`TC-16`), <b>BR-SHP-001-020</b> (`TC-34`, `TC-46`…`TC-48`). Test hành vi dùng `ShipmentRequestBuilder` THẬT + cửa mã giả
/// (khuôn `TC72` ở <c>ShippingHubLat2f2Tests</c>); test quét đọc nguồn thật của repo (`eCommerce.slnx` làm mốc).
/// </summary>
public class ShippingHubW204BrTests
{
    private static readonly DateTime Moc = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);

    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
            d = d.Parent;
        }

        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép quét VÔ NGHĨA.");
    }

    private static IEnumerable<string> TepCs(string thuMuc, string mau = "*.cs")
        => Directory.GetFiles(thuMuc, mau, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>Mọi tệp mã sản phẩm của ShippingHub (5 project) + controller vận chuyển ở HttpApi.</summary>
    private static List<string> TepSanPham()
    {
        var ds = TepCs(Path.Combine(GocRepo(), "modules", "ShippingHub")).ToList();
        ds.AddRange(TepCs(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi"), "Shipment*.cs"));
        ds.AddRange(TepCs(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi"), "Shipping*.cs"));
        Assert.True(ds.Count > 30, $"quét chỉ thấy {ds.Count} tệp ShippingHub ⇒ phép quét VÔ NGHĨA.");
        return ds.Distinct().ToList();
    }

    /// <summary>Dòng mã: bỏ dòng chú thích và phần `//` cuối dòng.</summary>
    private static IEnumerable<(string Tep, int Dong, string Ma)> DongMa(IEnumerable<string> tep)
    {
        foreach (var f in tep)
        {
            var dong = File.ReadAllLines(f);
            for (var i = 0; i < dong.Length; i++)
            {
                var t = dong[i].TrimStart();
                if (t.StartsWith("//", StringComparison.Ordinal) || t.StartsWith('*') || t.StartsWith("/*", StringComparison.Ordinal))
                    continue;
                var cat = dong[i].IndexOf("//", StringComparison.Ordinal);
                yield return (Path.GetRelativePath(GocRepo(), f).Replace('\\', '/'), i + 1, cat >= 0 ? dong[i][..cat] : dong[i]);
            }
        }
    }

    // ═════════════════════════ BR-SHP-001-001 — mọi lời gọi hãng qua IShippingCarrierProvider (TC-33) ═════════════════════════

    private static readonly Regex Http = new(@"\b(HttpClient|IHttpClientFactory|HttpMessageHandler|HttpRequestMessage|WebRequest|RestClient)\b", RegexOptions.Compiled);

    [Fact]
    public void TC33_BR001_0_HttpClient_trong_ShippingHub_ngoai_GhnCarrierProvider_va_dang_ky_module()
    {
        var cho = new[] { "modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs", "modules/ShippingHub/eCommerce.ShippingHub.Application/ShippingHubApplicationModule.cs" };
        var vp = DongMa(TepSanPham()).Where(x => Http.IsMatch(x.Ma) && !cho.Contains(x.Tep)).Select(x => $"{x.Tep}:{x.Dong}: {x.Ma.Trim()}").ToList();
        Assert.True(vp.Count == 0, "BR-SHP-001-001: gọi HTTP trực tiếp ngoài provider:\n  " + string.Join("\n  ", vp));

        // đối chứng: phép quét NHÌN THẤY HttpClient ở nơi được phép (không mù)
        Assert.Contains(DongMa(TepSanPham()), x => x.Tep == cho[0] && Http.IsMatch(x.Ma));
    }

    [Fact]
    public void TC33_BR001_app_service_job_controller_khong_nhan_HttpClient_qua_constructor()
    {
        var kieu = new[] { typeof(ShipmentAppService), typeof(ShipmentSubmitRetryJob), typeof(ShipmentController), typeof(ShipmentFeeEstimator), typeof(ShipmentRequestBuilder) };
        foreach (var t in kieu)
        {
            foreach (var c in t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                foreach (var p in c.GetParameters())
                    Assert.False(p.ParameterType.Name is "HttpClient" or "IHttpClientFactory", $"{t.Name} nhận {p.ParameterType.Name} — phải đi qua IShippingCarrierProvider (BR-001).");
            }
        }
    }

    // ═════════════════════════ BR-SHP-001-007 — tiền decimal + Money, không == trên decimal trần (TC-16) ═════════════════════════

    [Fact]
    public void TC16_BR007_Money_cung_loai_bang_nhau_khac_scale_va_khac_loai_NEM()
    {
        Assert.True(Money.Vnd(38500.0m) == Money.Vnd(38500.00m));
        Assert.Equal(0, Money.Vnd(38500.0m).CompareTo(Money.Vnd(38500.00m)));
        Assert.False(Money.Vnd(38500m).Equals(Money.Usd(38500m)));          // cùng số khác loại tiền ⇒ KHÔNG bằng
        Assert.ThrowsAny<Exception>(() => Money.Vnd(38500m).CompareTo(Money.Usd(38500m))); // so sánh chéo loại tiền ⇒ NÉM
    }

    [Fact]
    public void TC16_BR007_BR008_0_double_float_trong_ma_ShippingHub()
    {
        var vp = DongMa(TepSanPham()).Where(x => Regex.IsMatch(x.Ma, @"\b(double|float)\b")).Select(x => $"{x.Tep}:{x.Dong}: {x.Ma.Trim()}").ToList();
        Assert.True(vp.Count == 0, "BR-SHP-001-007/008: double/float trong ShippingHub:\n  " + string.Join("\n  ", vp));
    }

    [Fact]
    public void TC16_BR007_moi_thuoc_tinh_tien_o_entity_va_DTO_la_decimal()
    {
        var assemblies = new[] { typeof(Shipment).Assembly, typeof(IShipmentAppService).Assembly, typeof(ShipmentAppService).Assembly };
        var tien = new Regex(@"(Fee|Amount|Cod)$", RegexOptions.Compiled);
        var thay = 0;
        var daQuet = new List<string>();
        foreach (var a in assemblies)
        {
            foreach (var t in a.GetTypes().Where(t => t.IsPublic))
            {
                foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(p => tien.IsMatch(p.Name) && !p.Name.EndsWith("MinorUnits", StringComparison.Ordinal)))
                {
                    var loai = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                    if (loai == typeof(string) || loai == typeof(bool)) continue;
                    // ĐÚNG MỘT ngoại lệ: `ShippingHubProviderOptions.Cod` là MỤC cấu hình `Providers:{code}:Cod`, không phải số tiền (SHP-003 §6.3).
                    if (t == typeof(ShippingHubProviderOptions) && p.Name == nameof(ShippingHubProviderOptions.Cod) && loai == typeof(ShippingHubCodProviderOptions)) continue;
                    thay++;
                    daQuet.Add($"{t.Name}.{p.Name}");
                    Assert.True(loai == typeof(decimal), $"{t.Name}.{p.Name} là {loai.Name} — tiền phải là decimal (BR-007).");
                }
            }
        }

        Assert.True(thay >= 6, $"phép quét chỉ thấy {thay} thuộc tính tiền ⇒ VÔ NGHĨA.");
        Assert.Contains("ShippingHubCodProviderOptions.MaxCodAmount", daQuet); // trường tiền bên trong mục vừa bỏ qua vẫn bị quét
    }

    /// <summary>
    /// BR-007 cấm `==`/`!=` trên decimal tiền trần. Hiện có ĐÚNG hai chỗ so lệch phí ước tính vs phí hãng (`ShipmentAppService`, `ShipmentSubmitRetryJob`) dùng `!=` —
    /// ghi nhận ở testplan là NỢ (`defect` của be, ảnh hưởng chỉ metric/log, không đổi số tiền chốt BR-009). Test khoá: không phát sinh THÊM chỗ nào.
    /// </summary>
    [Fact]
    public void TC16_BR007_khong_them_cho_nao_so_decimal_tien_bang_bang_hoac_khac__tru_2_cho_no_da_ghi()
    {
        var mauSo = new Regex(@"\b(CodAmount|ShippingFee|EstimatedShippingFee|ActualShippingFee|BaseFee|ExtraFeePerKg|uocTinh|phiThat|TotalFee)\b\s*(==|!=)|(==|!=)\s*\b(CodAmount|ShippingFee|EstimatedShippingFee|ActualShippingFee|BaseFee|ExtraFeePerKg|uocTinh|phiThat|TotalFee)\b", RegexOptions.Compiled);
        var thay = DongMa(TepSanPham()).Where(x => mauSo.IsMatch(x.Ma)).Select(x => x.Tep).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Assert.Equal(
            new[]
            {
                "modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentAppService.cs",
                "modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentSubmitRetryJob.cs",
            },
            thay);
    }

    // ═════════════════════════ BR-SHP-001-020 — mã địa chỉ hãng chỉ qua cửa mã (TC-34, TC-46…TC-48) ═════════════════════════

    [Fact]
    public void TC34a_BR020_0_truy_van_AddrCarrierMappings_hay_repository_anh_xa_trong_ShippingHub()
    {
        var mau = new Regex(@"AddrCarrierMapping|IRepository<\s*(Addr\w*|CarrierAddressMapping\w*)|ICarrierAddressMappingRepository|\.CarrierAddressMappings\b", RegexOptions.Compiled);
        var vp = DongMa(TepSanPham()).Where(x => mau.IsMatch(x.Ma)).Select(x => $"{x.Tep}:{x.Dong}: {x.Ma.Trim()}").ToList();
        Assert.True(vp.Count == 0, "BR-SHP-001-020: ShippingHub tự truy vấn bảng ánh xạ địa chỉ hãng:\n  " + string.Join("\n  ", vp));
    }

    [Fact]
    public void TC46_BR020_duong_theo_don_khong_tra_theo_AddressId_IAddressDirectory_chi_con_o_uoc_tinh_gio_hang()
    {
        var tep = TepSanPham();
        var mau = new Regex(@"\bIAddressDirectory\b|\bTimTheoIdAsync\b", RegexOptions.Compiled);
        var cho = "modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentFeeEstimator.cs"; // ngoại lệ D-108 (3): ước tính CHO GIỎ
        var vp = DongMa(tep).Where(x => mau.IsMatch(x.Ma) && x.Tep != cho).Select(x => $"{x.Tep}:{x.Dong}: {x.Ma.Trim()}").ToList();
        Assert.True(vp.Count == 0, "BR-SHP-001-020 (D-110 (4)): đường theo đơn tra theo AddressId:\n  " + string.Join("\n  ", vp));

        // trong ShipmentFeeEstimator, chỉ đường GIỎ được dùng IAddressDirectory: không xuất hiện trong phương thức theo đơn
        var estimator = File.ReadAllText(Path.Combine(GocRepo(), cho));
        var iTheoDon = estimator.IndexOf("EstimateOrderAsync", StringComparison.Ordinal);
        var iGio = estimator.IndexOf("EstimateCartAsync", StringComparison.Ordinal);
        Assert.True(iTheoDon >= 0 && iGio >= 0, "đổi tên phương thức estimator ⇒ cập nhật test");
        var (a, b) = iTheoDon < iGio ? (iTheoDon, iGio) : (iGio, estimator.Length);
        if (iTheoDon < iGio)
            Assert.DoesNotContain("_addresses.", estimator[a..b]);
    }

    [Fact]
    public void TC46_BR020_ShippingHub_chi_tham_chieu_Address_Application_Contracts_khong_Address_Application_hay_Domain()
    {
        var csproj = TepCs(Path.Combine(GocRepo(), "modules", "ShippingHub"), "*.csproj").ToList();
        Assert.True(csproj.Count >= 5, "phải thấy 5 csproj ShippingHub");
        foreach (var f in csproj)
        {
            foreach (var m in Regex.Matches(File.ReadAllText(f), @"ProjectReference\s+Include=""[^""]*eCommerce\.Address\.([A-Za-z.]+)\.csproj""").Cast<Match>())
                Assert.Equal("Application.Contracts", m.Groups[1].Value);
        }

        var assm = typeof(ShipmentAppService).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
        Assert.DoesNotContain("eCommerce.Address.Application", assm);
        Assert.DoesNotContain("eCommerce.Address.Domain", assm);
    }

    private sealed class CuaMaGia(Func<ResolveCarrierAddressCodeByCodeRequest, Exception?> nem) : ICarrierAddressCodeDirectory
    {
        public List<ResolveCarrierAddressCodeByCodeRequest> DaGoi { get; } = new();

        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
            DaGoi.Add(request);
            if (nem(request) is { } loi) throw loi;
            var mapping = new CarrierAddressMappingContractDto(
                Guid.NewGuid(), request.CarrierCode, request.Level.ToString(), $"H{request.Level}-{request.Code}", $"Ten-{request.Code}", Guid.NewGuid(), 1, 1, Moc);
            var unit = new AdministrativeUnitContractDto(mapping.OurAdministrativeUnitId, request.SchemaVersion, request.Level, request.Code, $"Ten-{request.Code}", null, true);
            return Task.FromResult(new CarrierAddressCodeResultDto(mapping, unit));
        }
    }

    private static ShippingHubProviderOptions Opts(int schema) => new()
    {
        Enabled = true,
        FromAddress = new ShippingHubFromAddressOptions { Name = "Kho", Phone = "0900000000", AddressLine = "1 Kho", SchemaVersion = schema, ProvinceCode = "KP", WardCode = "KX" },
    };

    private static Shipment ShipmentV(int schemaSnapshot)
    {
        var orderId = Guid.NewGuid();
        var snap = new ShipmentDeliverySnapshot("Nguyen Van A", "0911111111", schemaSnapshot, "T01", null, "X01", "Tinh", null, "Xa", "5 Duong", "5 Duong, Xa, Tinh");
        return new Shipment(Guid.NewGuid(), null, orderId, "DH-48", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1), 0m, "VND", Moc, 1000, null, snap);
    }

    private static readonly List<OrderShippingLineDto> Lines = new() { new("SKU-A", 1m, 1000) };

    [Theory]
    [InlineData("eCommerce:Address:0001")]
    [InlineData("eCommerce:Address:0005")]
    [InlineData("eCommerce:Address:0501")]
    [InlineData("eCommerce:Address:0504")]
    [InlineData("eCommerce:Address:0510")]
    public async Task TC47_BR020_cua_ma_NEM_thi_0102_kem_InnerErrorCode_khong_chon_ma_nao(string maLoi)
    {
        var cua = new CuaMaGia(_ => new BusinessException(maLoi));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => new ShipmentRequestBuilder(cua).BuildAsync(ShipmentV(2), Opts(2), CarrierAddressModel.TwoLevel, Lines, null, "c"));

        Assert.Equal(ShippingHubErrorCodes.InvalidAddressForCarrier, ex.Code);
        Assert.Equal(maLoi, ex.Data[ShipmentRequestBuilder.InnerErrorCodeKey]);
        Assert.Single(cua.DaGoi); // dừng ở lần ném đầu: không thử mã khác / không đi tiếp
    }

    [Fact]
    public async Task TC48_BR020_tra_dung_SchemaVersion_cua_snapshot_moi_cap_mot_loi_goi_va_khong_thu_phien_ban_kia_khi_ném()
    {
        var thanhCong = new CuaMaGia(_ => null);
        await new ShipmentRequestBuilder(thanhCong).BuildAsync(ShipmentV(2), Opts(2), CarrierAddressModel.TwoLevel, Lines, null, "c");
        Assert.Equal(4, thanhCong.DaGoi.Count);                       // to: tỉnh + xã; from: tỉnh + xã — mỗi cấp đúng 1 lời gọi
        Assert.All(thanhCong.DaGoi, c => Assert.Equal(2, c.SchemaVersion));
        Assert.Equal(new[] { "T01", "X01" }, thanhCong.DaGoi.Take(2).Select(c => c.Code));

        // lời gọi V2 ném (mã xã chỉ có ở V1 chẳng hạn) ⇒ KHÔNG được thử SchemaVersion = 1
        var nem = new CuaMaGia(r => r.SchemaVersion == 2 ? new BusinessException("eCommerce:Address:0501") : null);
        await Assert.ThrowsAsync<BusinessException>(() => new ShipmentRequestBuilder(nem).BuildAsync(ShipmentV(2), Opts(2), CarrierAddressModel.TwoLevel, Lines, null, "c"));
        Assert.DoesNotContain(nem.DaGoi, c => c.SchemaVersion == 1);
    }
}

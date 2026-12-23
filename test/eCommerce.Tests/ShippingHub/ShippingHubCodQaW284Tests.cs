using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Shipments;
using Xunit;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// <c>SHP-003</c> · <c>W28-4</c> — hai điều cấm chưa có ca nào đỏ được khi bị phá: BR-01 (không đường nào đổi <c>CodAmount</c> cục bộ, <c>shp-003</c> D9)
/// và <c>D-608</c> ⑥ (<c>CodCollected</c> không là căn cứ doanh thu/tiền đã về). Quét mã nguồn sản phẩm.
/// </summary>
public class ShippingHubCodQaW284Tests
{
    private static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }

    /// <summary>(đường dẫn tương đối, mã đã bỏ dòng chú thích) của mọi <c>.cs</c> dưới các thư mục, bỏ <c>bin</c>/<c>obj</c>/<c>Migrations</c>.</summary>
    private static List<(string Tep, string Ma)> MaNguon(params string[] thuMuc)
    {
        var goc = GocRepo();
        return thuMuc.SelectMany(t => Directory.GetFiles(Path.Combine(goc, t), "*.cs", SearchOption.AllDirectories))
            .Select(f => (Day: f, Tep: Path.GetRelativePath(goc, f).Replace('\\', '/')))
            .Where(f => !f.Tep.Contains("/obj/", StringComparison.Ordinal) && !f.Tep.Contains("/bin/", StringComparison.Ordinal)
                        && !f.Tep.Contains("/Migrations/", StringComparison.Ordinal))
            .Select(f => (f.Tep, string.Join('\n', File.ReadAllLines(f.Day).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)))))
            .ToList();
    }

    /// <summary>BR-01: sau khi tạo vận đơn, <c>CodAmount</c> chỉ đổi qua so-và-đặt của bước đã đọc lại từ hãng.</summary>
    [Fact]
    public void BR01_CodAmount_cua_van_don_chi_doi_qua_mot_cua_sau_khi_hang_xac_nhan()
    {
        Assert.False(typeof(Shipment).GetProperty(nameof(Shipment.CodAmount))!.SetMethod!.IsPublic);

        var module = MaNguon("modules/ShippingHub");
        Assert.True(module.Count > 50, "quét rỗng");

        // Trong entity: đúng một phép gán, ở hàm dựng.
        var shipment = Assert.Single(module, x => x.Tep.EndsWith("/Shipments/Shipment.cs", StringComparison.Ordinal));
        Assert.Single(Regex.Matches(shipment.Ma, @"(?<![\w.])CodAmount\s*=(?![=>])"));

        // Ghi thẳng cột (bỏ qua entity): đúng một nơi.
        Assert.Equal(
            ["modules/ShippingHub/eCommerce.ShippingHub.EntityFrameworkCore/ShipmentCodLedgerRepository.cs"],
            module.Where(x => Regex.IsMatch(x.Ma, @"SetProperty\(\s*\w+\s*=>\s*\w+\.CodAmount\b|UPDATE[^;]*""CodAmount""")).Select(x => x.Tep));

        // Và chỉ bước xác nhận (sau khi đọc lại) gọi cửa đó.
        Assert.Equal(
            ["modules/ShippingHub/eCommerce.ShippingHub.Application/Shipments/ShipmentCodProviderStep.cs"],
            module.Where(x => Regex.IsMatch(x.Ma, @"\.TrySetCodAmountAsync\(")).Select(x => x.Tep));
    }

    /// <summary><c>D-608</c> ⑥: "đã thu" không sinh fact doanh thu hay dòng tiền về — tiền về chỉ khi đối soát <c>REC-003</c>.</summary>
    [Fact]
    public void D608_CodCollected_khong_module_nao_tieu_thu_va_khong_duong_nao_ghi_tien_da_ve()
    {
        var sanPham = MaNguon("modules", "src", "shared");
        Assert.True(sanPham.Count > 500, "quét rỗng");

        var dung = sanPham.Where(x => x.Ma.Contains("CodCollected", StringComparison.Ordinal)).Select(x => x.Tep).ToList();
        Assert.Contains(dung, t => t.EndsWith("/Events/CodAdjustmentEtos.cs", StringComparison.Ordinal)); // điểm đo có thật
        Assert.DoesNotContain(dung, t => !t.StartsWith("modules/ShippingHub/", StringComparison.Ordinal)
                                         && !t.StartsWith("shared/eCommerce.Kernel/Observability/", StringComparison.Ordinal));
        Assert.Empty(sanPham.Where(x => Regex.IsMatch(x.Ma, @"EventHandler<[\w.]*CodCollectedEto>")).Select(x => x.Tep));

        // Hai trạng thái "tiền đã đi/đã về" của sổ COD chưa có đường ghi nào ở WP-28.
        Assert.Empty(sanPham.Where(x => Regex.IsMatch(x.Ma, @"Status\s*=\s*ShipmentCodRecordStatus\.(Remitted|Reconciled)\b")).Select(x => x.Tep));
    }
}

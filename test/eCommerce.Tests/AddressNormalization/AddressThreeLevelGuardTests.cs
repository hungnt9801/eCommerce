using Xunit;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` **TC-09** (BR-04, NFR-04, `D-96` (6)) — quét mã nguồn luồng 2 cấp → 3 cấp: không có đường nào suy
/// ra huyện từ danh mục hay ánh xạ. Vế hành vi (`0305`) ở `eCommerce.IntegrationTests/AddressRenormalizeTests.cs`.
/// </summary>
public class AddressThreeLevelGuardTests
{
    [Theory]
    [InlineData("QuanHuyen")]            // không truy vấn / lọc theo cấp huyện
    [InlineData("AdministrativeUnit")]   // không đọc danh mục đơn vị hành chính
    [InlineData("_donVi")]
    [InlineData("UnitMapping")]          // không đi ngược ánh xạ để đoán đơn vị cũ
    [InlineData("_anhXa")]
    [InlineData("AddressMappingGroups")]
    [InlineData("ParentCode")]           // không suy huyện cha của xã
    [InlineData("FromProvinceCode")]     // dòng soát lại mang mã 2 cấp ở `From*`
    [InlineData("FromDistrictCode")]
    [InlineData("FromWardCode")]
    public void TC09_BR004_ToThreeLevel_khong_co_duong_suy_huyen(string cam)
    {
        Assert.DoesNotContain(cam, MaNguon(), StringComparison.Ordinal);
    }

    [Fact]
    public void TC09_BR004_phep_quet_doc_dung_luong_va_luong_van_NEM_0305_khi_khong_dung_mot_bo()
    {
        var ma = MaNguon();

        Assert.Contains("Task<DiaChiSnapshotDto> ToThreeLevelAsync(", ma, StringComparison.Ordinal);
        Assert.Contains("InputSnapshot", ma, StringComparison.Ordinal);
        Assert.Contains("bo.Count != 1", ma, StringComparison.Ordinal);
        Assert.Contains("AddressErrorCodes.KhongCoSnapshotBaCap", ma, StringComparison.Ordinal);
    }

    /// <summary>Mã của `AddressNormalizer.ThreeLevel.cs`, bỏ dòng chú thích.</summary>
    private static string MaNguon()
    {
        var tep = Path.Combine(
            GocRepo(), "modules", "Address", "eCommerce.Address.Application", "AddressNormalizer.ThreeLevel.cs");

        return string.Join(
            '\n', File.ReadAllLines(tep).Where(x => !x.TrimStart().StartsWith("//", StringComparison.Ordinal)));
    }

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);

        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
            {
                return thuMuc.FullName;
            }

            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }
}

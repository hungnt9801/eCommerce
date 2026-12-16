using System.Reflection;
using eCommerce.EntityFrameworkCore;
using eCommerce.Loyalty.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát 2a-2 — hợp đồng hằng số + mô hình EF (D-497, D-498). Không cần DB: mô hình EF dựng từ `eCommerceDbContext`
/// với chuỗi kết nối giả (khuôn `OrderRowVersionModelTests`).
/// </summary>
public class LoyaltyModelContractTests
{
    private static eCommerceDbContext Db()
        => new(new DbContextOptionsBuilder<eCommerceDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=khong_dung;Username=khong_dung;Password=khong_dung")
            .Options);

    private static readonly Type[] CacThucThe =
    {
        typeof(LoyaltyAccount), typeof(LoyaltyPointLedgerEntry), typeof(LoyaltyPointCreditLot), typeof(LoyaltyRedemption),
        typeof(LoyaltyPointConsumption), typeof(LoyaltyProgramRule), typeof(LoyaltyAdjustmentRequest)
    };

    /// <summary>D-497 (BR-004/BR-008 lớp 2): `ReferenceTypes` đúng 8 hằng chuỗi, không hơn không kém — thêm/đổi tên làm unique ledger vỡ.</summary>
    [Fact]
    public void D497_ReferenceTypes_dung_8_hang_chuoi()
    {
        var hang = typeof(LoyaltyConsts.ReferenceTypes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        var mong = new[] { "Order", "RetailBill", "RetailBillVoid", "OrderReturn", "RetailReturn", "Redemption", "CreditLot", "Adjustment" }
            .OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(mong, hang);
        // Mỗi tên hằng == giá trị (không lệch tên/giá trị).
        foreach (var f in typeof(LoyaltyConsts.ReferenceTypes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral))
            Assert.Equal(f.Name, (string)f.GetRawConstantValue()!);
    }

    /// <summary>D-497: `IdOf(Guid)` = `ToString("D")` — 36 ký tự có gạch, chữ thường; không bao giờ `N`.</summary>
    [Fact]
    public void D497_IdOf_dinh_dang_D()
    {
        var id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        Assert.Equal("0f8fad5b-d9cb-469f-a165-70867728950e", LoyaltyConsts.ReferenceTypes.IdOf(id));
        Assert.Equal(id.ToString("D"), LoyaltyConsts.ReferenceTypes.IdOf(id));
        Assert.Equal(36, LoyaltyConsts.ReferenceTypes.IdOf(Guid.NewGuid()).Length);
        Assert.NotEqual(id.ToString("N"), LoyaltyConsts.ReferenceTypes.IdOf(id));
    }

    /// <summary>D-497 Q2: thời điểm tạo yêu cầu điều chỉnh = `CreationTime` (ABP); KHÔNG còn `RequestedAtUtc`.</summary>
    [Fact]
    public void D497_AdjustmentRequest_khong_co_RequestedAtUtc_va_co_CreationTime()
    {
        var props = typeof(LoyaltyAdjustmentRequest).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToArray();

        Assert.DoesNotContain("RequestedAtUtc", props);
        Assert.Contains("CreationTime", props);
    }

    /// <summary>D-498: 3 aggregate KHÔNG có thuộc tính `RowVersion` (token đồng thời = `ConcurrencyStamp` của ABP).</summary>
    [Theory]
    [InlineData(typeof(LoyaltyAccount))]
    [InlineData(typeof(LoyaltyRedemption))]
    [InlineData(typeof(LoyaltyAdjustmentRequest))]
    public void D498_aggregate_khong_co_thuoc_tinh_RowVersion(Type kieu)
    {
        var props = kieu.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Select(p => p.Name).ToArray();

        Assert.DoesNotContain("RowVersion", props);
        Assert.Contains("ConcurrencyStamp", props);
    }

    /// <summary>D-498: KHÔNG entity Loyalty nào có token đồng thời kiểu `byte[]` (không có `RowVersion`/`[Timestamp]` kiểu cũ).</summary>
    [Fact]
    public void D498_khong_entity_Loyalty_nao_co_token_dong_thoi_byte_mang()
    {
        using var db = Db();

        foreach (var kieu in CacThucThe)
        {
            var e = db.Model.FindEntityType(kieu);
            Assert.NotNull(e);
            var byteTokens = e!.GetProperties().Where(p => p.IsConcurrencyToken && p.ClrType == typeof(byte[])).Select(p => p.Name).ToArray();
            Assert.Empty(byteTokens);
        }
    }

    /// <summary>D-498: 3 aggregate dùng `ConcurrencyStamp` làm token đồng thời (thiếu ⇒ lost update im lặng, BR-014).</summary>
    [Theory]
    [InlineData(typeof(LoyaltyAccount))]
    [InlineData(typeof(LoyaltyRedemption))]
    [InlineData(typeof(LoyaltyAdjustmentRequest))]
    public void D498_aggregate_co_ConcurrencyStamp_la_token_dong_thoi(Type kieu)
    {
        using var db = Db();

        var p = db.Model.FindEntityType(kieu)!.FindProperty("ConcurrencyStamp");

        Assert.NotNull(p);
        Assert.True(p!.IsConcurrencyToken, $"{kieu.Name}.ConcurrencyStamp không phải token đồng thời.");
    }

    /// <summary>D-498: `LoyaltyPointCreditLot` (Entity, không ConcurrencyStamp) dùng cột bóng `xmin` làm token đồng thời.</summary>
    [Fact]
    public void D498_CreditLot_co_xmin_la_token_dong_thoi()
    {
        using var db = Db();

        var e = db.Model.FindEntityType(typeof(LoyaltyPointCreditLot))!;
        var xmin = e.FindProperty("xmin");

        Assert.NotNull(xmin);
        Assert.True(xmin!.IsConcurrencyToken);
        Assert.True(xmin.IsShadowProperty());
        Assert.Equal(typeof(uint), xmin.ClrType);
    }

    /// <summary>Đủ 7 bảng Loy* được đăng ký trong `eCommerceDbContext` với đúng tên bảng.</summary>
    [Fact]
    public void Model_co_du_7_bang_Loy()
    {
        using var db = Db();

        var ten = CacThucThe.Select(t => db.Model.FindEntityType(t)!.GetTableName()).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(
            new[] { "LoyAccounts", "LoyAdjustmentRequests", "LoyConsumptions", "LoyCreditLots", "LoyLedgerEntries", "LoyProgramRules", "LoyRedemptions" },
            ten);
        Assert.Equal(LoyaltyDbContextModelCreatingExtensions.BangAccount, db.Model.FindEntityType(typeof(LoyaltyAccount))!.GetTableName());
    }
}

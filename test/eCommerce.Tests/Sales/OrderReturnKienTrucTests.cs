using System.Reflection;
using eCommerce.Sales.Dtos;
using eCommerce.Orders;

namespace eCommerce.Tests.Sales;

/// <summary>`SAL-006` `W30-4`: TC-30 (BR-SAL-006-008, NFR-010) và vế kiểu của BR-SAL-006-002.</summary>
public class OrderReturnKienTrucTests
{
    [Fact]
    public void TC30_entity_DTO_ETO_cua_Sales_khong_co_double_float()
    {
        var kieu = new[] { typeof(Order).Assembly, typeof(OrderReturnDto).Assembly }
            .SelectMany(x => x.GetTypes())
            .ToList();
        Assert.Contains(typeof(OrderReturn), kieu);
        Assert.Contains(kieu, x => x.Name == "RefundIssuedEto");

        var sai = kieu
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(p => LaSoThuc(p.PropertyType))
            .Select(p => $"{p.DeclaringType!.FullName}.{p.Name}")
            .ToList();

        Assert.Empty(sai);
    }

    private static bool LaSoThuc(Type t)
        => t == typeof(double) || t == typeof(float)
           || (t.IsArray && LaSoThuc(t.GetElementType()!))
           || (t.IsGenericType && t.GetGenericArguments().Any(LaSoThuc));

    [Theory]
    [InlineData(nameof(Order.Status))]
    [InlineData(nameof(Order.FulfillmentStatus))]
    [InlineData(nameof(Order.ReturnStatus))]
    [InlineData(nameof(Order.PaymentStatus))]
    public void BR002_truc_trang_thai_cua_don_khong_co_setter_cong_khai(string ten)
        => Assert.Null(typeof(Order).GetProperty(ten)!.GetSetMethod(nonPublic: false));
}

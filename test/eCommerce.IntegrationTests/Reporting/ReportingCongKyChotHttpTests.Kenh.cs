using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003` lát `9b` qua HTTP thật: quyền của sáu route (TC-44, `D-760` ⑥ (i)(ii)), chỉ `GET`, đầu vào sai, hình JSON.</summary>
public partial class ReportingCongKyChotHttpTests
{
    private const string GocKenh = "/api/v1/reports/channel-performance";

    /// <summary>Mọi tên thuộc tính lãi gộp ở mọi độ sâu của JSON; cờ `readModelBeforeGrossMargin` không phải số lãi gộp.</summary>
    private static IEnumerable<string> TruongLaiGop(JsonElement x)
    {
        if (x.ValueKind == JsonValueKind.Array)
        {
            return x.EnumerateArray().SelectMany(TruongLaiGop);
        }

        return x.ValueKind != JsonValueKind.Object
            ? []
            : x.EnumerateObject().SelectMany(p => p.Name.StartsWith("grossMargin", StringComparison.OrdinalIgnoreCase)
                ? [p.Name]
                : TruongLaiGop(p.Value));
    }

    [Fact]
    public async Task TC44_D760_kenh_qua_HTTP__401_403_200_ca_sau_route__ban_chi_xem_vang_lai_gop__chi_GET__400()
    {
        const string khoang = "?tuNgay=2025-07-10&denNgay=2025-07-10";
        string[] khongLai = [GocKenh + khoang, GocKenh + "/summary" + khoang, GocKenh + "/trend" + khoang];
        string[] coLai = [GocKenh + "/margin" + khoang, GocKenh + "/summary/margin" + khoang, GocKenh + "/trend/margin" + khoang];
        const string xem = "eCommerce.Reports";
        const string kenh = "eCommerce.Reports.ChannelPerformance";
        const string lai = "eCommerce.Reports.GrossMargin";

        // `RevenueOrderCount = 0`: ô có đơn doanh thu mà không có ô `DonHang` thì làn của Host tính lại và xoá (`D-720` (3)).
        using (var scope = fx.Ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().InsertAsync(new RptChannelDailyPerformance(
                Guid.NewGuid(), null, new(2025, 7, 10),
                new SoOKenh("web", null, 3, 0, 0, 2m, 0, 220m, 20m, 8m, 0m, null, 200m, 0m, null, 90m, 70m, 0, 0, false, false, false, 1),
                DateTime.UtcNow, Guid.NewGuid()));
            await uow.CompleteAsync();
        }

        var chiXem = await fx.NguoiDungAsync(xem);
        var chiKenh = await fx.NguoiDungAsync(kenh);
        var thieuKenh = await fx.NguoiDungAsync(xem, lai);
        var thieuXem = await fx.NguoiDungAsync(kenh, lai);
        var thieuLai = await fx.NguoiDungAsync(xem, kenh);
        var du = await fx.NguoiDungAsync(xem, kenh, lai);
        var admin = await fx.AdminAsync();

        foreach (var duong in khongLai.Concat(coLai))
        {
            Assert.Equal((duong, HttpStatusCode.Unauthorized), (duong, (await fx.AnDanh().GetAsync(duong)).StatusCode));

            foreach (var client in new[] { chiXem, chiKenh, thieuKenh, thieuXem })
            {
                await ChanAsync(client, duong);
            }
        }

        foreach (var duong in khongLai)
        {
            foreach (var client in new[] { thieuLai, du, admin })
            {
                var json = await LayAsync(client, duong, HttpStatusCode.OK);
                Assert.Equal(200m, HangDau(json).GetProperty("netRevenueAmount").GetDecimal());
                Assert.Empty(TruongLaiGop(json));
            }
        }

        foreach (var duong in coLai)
        {
            await ChanAsync(thieuLai, duong);

            foreach (var client in new[] { du, admin })
            {
                var dong = HangDau(await LayAsync(client, duong, HttpStatusCode.OK));
                Assert.Equal(
                    (200m, 90m, 70m),
                    (dong.GetProperty("netRevenueAmount").GetDecimal(), dong.GetProperty("grossMargin1Amount").GetDecimal(),
                        dong.GetProperty("grossMargin2Amount").GetDecimal()));
            }
        }

        // Tổng kỳ: `total` và `channels` cùng số, cảnh báo thuế là có/không.
        var tong = await LayAsync(du, GocKenh + "/summary" + khoang, HttpStatusCode.OK);
        Assert.Equal(200m, tong.GetProperty("total").GetProperty("netRevenueAmount").GetDecimal());
        Assert.True(tong.GetProperty("total").GetProperty("hasUnclassifiedTaxSku").GetBoolean());

        // Phạm vi không có ô: `total` là `null`, không phải dòng toàn `0`.
        var rong = await LayAsync(du, GocKenh + "/summary/margin?tuNgay=2025-07-11&denNgay=2025-07-11", HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, rong.GetProperty("total").ValueKind);

        foreach (var duong in khongLai.Concat(coLai))
        {
            foreach (var cach in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            {
                using var yeuCau = new HttpRequestMessage(cach, duong) { Content = JsonContent.Create(new { }) };
                using var phanHoi = await admin.SendAsync(yeuCau);
                Assert.Equal((cach, duong, HttpStatusCode.MethodNotAllowed), (cach, duong, phanHoi.StatusCode));
            }
        }

        foreach (var duong in new[] { "", "/margin", "/summary", "/summary/margin", "/trend", "/trend/margin" })
        {
            var goc = GocKenh + duong;

            foreach (var (xau, ma) in new[]
                     {
                         ("?denNgay=2999-01-01", ReportingErrorCodes.KhoangKhongHopLe),
                         ("?tuNgay=2025-07-10&denNgay=2025-07-09", ReportingErrorCodes.KhoangKhongHopLe),
                         ("?tuNgay=2024-01-01&denNgay=2025-07-10", "eCommerce:Reports:0003")
                     })
            {
                Assert.Contains(ma, (await LayAsync(du, goc + xau, HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);
            }

            await LayAsync(du, goc + khoang + "&maxResultCount=501", HttpStatusCode.BadRequest);
            await LayAsync(du, goc + khoang + "&skipCount=-1", HttpStatusCode.BadRequest);
        }

        await LayAsync(du, GocKenh + "/trend" + khoang + "&donVi=99", HttpStatusCode.BadRequest);
        await LayAsync(du, GocKenh + "/trend/margin" + khoang + "&donVi=99", HttpStatusCode.BadRequest);
    }

    /// <summary>Hàng dữ liệu đầu tiên của ba hình trả về: trang ngày, tổng kỳ, danh sách điểm.</summary>
    private static JsonElement HangDau(JsonElement json)
        => json.ValueKind == JsonValueKind.Array ? Assert.Single(json.EnumerateArray())
            : json.TryGetProperty("items", out var items) ? Assert.Single(items.EnumerateArray())
            : Assert.Single(json.GetProperty("channels").EnumerateArray());
}

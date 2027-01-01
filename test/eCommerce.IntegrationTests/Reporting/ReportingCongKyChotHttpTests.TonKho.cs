using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003` lát `9a`, `9c` qua HTTP thật: quyền của sáu route (TC-44, `D-757` ⑥ (iv), TC-56 (ix)) và hình JSON.</summary>
public partial class ReportingCongKyChotHttpTests
{
    private const string Goc = "/api/v1/reports/inventory-turnover";

    private static readonly Regex TruongTien = new(
        "^(inventoryValueAmount|cogsAmount|openingValueAmount|closingValueAmount|grossMargin.*|currency)$", RegexOptions.IgnoreCase);

    [Fact]
    public async Task TC44_D757_ton_kho_qua_HTTP__401_403_200_ca_sau_route__ban_khong_tien_vang_thuoc_tinh_tien()
    {
        const string ky = "?loaiKy=Thang&ngay=2025-05-10";
        const string ngay = "?tuNgay=2025-05-10&denNgay=2025-05-10";
        string[] khongTien = [Goc + ky, Goc + "/daily-snapshots" + ngay, Goc + "/slow-moving" + ky];
        string[] coTien = [Goc + "/cost" + ky, Goc + "/slow-moving/cost" + ky];
        const string tuoiTon = Goc + "/aging?ngay=2025-05-10&sku=R3-HTTP";
        const string xem = "eCommerce.Reports";
        const string ton = "eCommerce.Reports.InventoryTurnover";
        const string lai = "eCommerce.Reports.GrossMargin";

        using (var scope = fx.Ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await sp.GetRequiredService<IRepository<RptInventoryTurnover, Guid>>().InsertAsync(new RptInventoryTurnover(
                Guid.NewGuid(), null, new KyVongQuay(LoaiKyVongQuay.Thang, new(2025, 5, 1), new(2025, 5, 31)),
                new DongVongQuay(Guid.NewGuid(), "R3-HTTP", 7m, 5m, 6m, 7m, 13m, 10m, 0.5m, 200, MovementClass.Slow, 31),
                Guid.NewGuid()));
            await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().InsertAsync(new RptInventoryDailySnapshot(
                Guid.NewGuid(), null, new(2025, 5, 10),
                new TonNgay(1m, 0m, 0m, 0m, 0m, 0m, 0m, new SoDuKho(Guid.NewGuid(), "R3-HTTP", 1m, 0m, 0m, 0m)),
                null, DateTime.UtcNow, Guid.NewGuid()));
            await uow.CompleteAsync();
        }

        var chiXem = await fx.NguoiDungAsync(xem);
        var chiTon = await fx.NguoiDungAsync(ton);
        var thieuLai = await fx.NguoiDungAsync(xem, ton);
        var thieuTon = await fx.NguoiDungAsync(xem, lai);
        var du = await fx.NguoiDungAsync(xem, ton, lai);

        foreach (var duong in khongTien.Concat(coTien).Append(tuoiTon))
        {
            Assert.Equal((duong, HttpStatusCode.Unauthorized), (duong, (await fx.AnDanh().GetAsync(duong)).StatusCode));
            await ChanAsync(chiXem, duong);
            await ChanAsync(chiTon, duong);
            await ChanAsync(thieuTon, duong);
        }

        foreach (var duong in khongTien)
        {
            foreach (var client in new[] { thieuLai, du, await fx.AdminAsync() })
            {
                var dong = Assert.Single((await LayAsync(client, duong, HttpStatusCode.OK)).GetProperty("items").EnumerateArray());
                Assert.Equal("R3-HTTP", dong.GetProperty("sku").GetString());
                Assert.DoesNotContain(dong.EnumerateObject(), x => TruongTien.IsMatch(x.Name));
            }
        }

        // Tuổi tồn: một dòng tổng bảy số, không danh sách, không tiền (`D-762` (2)).
        foreach (var client in new[] { thieuLai, du, await fx.AdminAsync() })
        {
            var json = await LayAsync(client, tuoiTon, HttpStatusCode.OK);
            var tong = json.GetProperty("total");

            Assert.Equal(
                ["denNgay", "hasOpenMismatch", "latestRunStatus", "periodNotEnded", "readModelBeforeChannelReport", "total", "tuNgay"],
                json.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
            Assert.Equal(
                ["age0To30Qty", "age31To60Qty", "age61To90Qty", "age91To180Qty", "ageOver180Qty", "closingOnHand", "unknownAgeQty"],
                tong.EnumerateObject().Select(x => x.Name).Order(StringComparer.Ordinal));
            Assert.Equal((1m, 1m), (tong.GetProperty("closingOnHand").GetDecimal(), tong.GetProperty("unknownAgeQty").GetDecimal()));
            Assert.Equal(("2025-05-10", false), (json.GetProperty("denNgay").GetString(), json.GetProperty("periodNotEnded").GetBoolean()));
        }

        foreach (var duong in coTien)
        {
            await ChanAsync(thieuLai, duong);

            foreach (var client in new[] { du, await fx.AdminAsync() })
            {
                var dong = Assert.Single((await LayAsync(client, duong, HttpStatusCode.OK)).GetProperty("items").EnumerateArray());
                Assert.Equal(
                    (7m, 13m, 10m, 10m, "VND"),
                    (dong.GetProperty("cogsAmount").GetDecimal(), dong.GetProperty("openingValueAmount").GetDecimal(),
                        dong.GetProperty("closingValueAmount").GetDecimal(), dong.GetProperty("inventoryValueAmount").GetDecimal(),
                        dong.GetProperty("currency").GetString()));
            }
        }

        // TC-20 / biên đầu vào qua HTTP: kỳ tương lai, phân trang và phân loại ngoài tập.
        foreach (var xau in new[] { "/cost?ngay=2999-01-01", "?maxResultCount=501", "?movementClass=99", "/daily-snapshots?tuNgay=2025-05-01&denNgay=2025-05-10", "/aging?ngay=2999-01-01" })
        {
            await LayAsync(du, Goc + xau, HttpStatusCode.BadRequest);
        }
    }

    private static async Task ChanAsync(HttpClient client, string duong)
        => Assert.Equal((duong, HttpStatusCode.Forbidden), (duong, (await client.GetAsync(duong)).StatusCode));
}

using System.Net;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003` lát `10`, TC-36 qua HTTP thật: quyền của `GET /api/v1/reports/drift` (`D-184`).</summary>
public partial class ReportingCongKyChotHttpTests
{
    [Fact]
    public async Task TC36_D184_drift_qua_HTTP__401__chi_co_Reconcile_Rebuild_thi_403__co_DriftInspect_thi_200()
    {
        const string duong = "/api/v1/reports/drift?tuNgay=2025-07-10&denNgay=2025-07-10&projection=0";
        const string xem = "eCommerce.Reports";
        const string drift = "eCommerce.Reports.DriftInspect";

        Assert.Equal(HttpStatusCode.Unauthorized, (await fx.AnDanh().GetAsync(duong)).StatusCode);

        string[][] thieu =
        [
            [xem],
            [xem, "eCommerce.Reports.Reconcile"],
            [xem, "eCommerce.Reports.Rebuild"],
            [xem, "eCommerce.Reports.Reconcile", "eCommerce.Reports.Rebuild"],
            [drift]
        ];

        foreach (var quyen in thieu)
        {
            await ChanAsync(await fx.NguoiDungAsync(quyen), duong);
        }

        foreach (var client in new[] { await fx.NguoiDungAsync(xem, drift), await fx.AdminAsync() })
        {
            var json = await LayAsync(client, duong, HttpStatusCode.OK);
            Assert.Equal(0, json.GetProperty("soDongLech").GetInt32());
        }
    }
}

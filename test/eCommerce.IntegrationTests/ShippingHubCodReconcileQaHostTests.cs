using System.Net;
using System.Net.Http.Json;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` `W28-2d2` — phản biện QA trên PostgreSQL/Redis thật: lời gọi hãng đang bay so với job treo, hai thể hiện job cùng kỳ, đối soát/đóng tay chéo tenant,
/// mốc "treo" tính từ lúc duyệt (SQL thật), ETO lệch đúng một lần.
/// </summary>
public partial class ShippingHubCodHostTests
{
    private async Task<int> JobTreoAsync()
    {
        using var scope = ha.Di.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<CodStaleRequestJob>().ChayAsync();
    }

    /// <summary>Yêu cầu quá hạn theo đồng hồ nhưng tiến trình đang giữ khoá và chờ hãng ⇒ job treo KHÔNG được đóng; hãng trả lời xong vẫn <c>Confirmed</c>.</summary>
    [Fact]
    public async Task Job_treo_khi_loi_goi_doi_COD_dang_bay__khoa_Redis_that__khong_dong()
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: Guid.NewGuid());
        var hang = new HangCodGia(v.Prov) { CanOtp = false, DocLai = CodProviderSnapshot.Read(300_000, "VND") };
        var vao = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tha = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        hang.GiuaChung = async ten =>
        {
            if (ten == "doi")
            {
                vao.TrySetResult();
                await tha.Task;
            }
        };
        var goi = Task.Run(() => ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: v.Tenant));
        try
        {
            await vao.Task.WaitAsync(TimeSpan.FromSeconds(60));
            await W212eGieo.ExecAsync(ha.Nguon, """update "ShpCodAdjustments" set "RequestedAtUtc" = now() - interval '1 hour' where "ShipmentId" = $1""", v.ShipmentId);

            Assert.Equal(0, await JobTreoAsync());

            Assert.Equal((int)CodAdjustmentStatus.Requested, await TrangThaiSoAsync(v.ShipmentId));
            Assert.Equal(0, await DemLechAsync(v.ShipmentId));
        }
        finally
        {
            tha.TrySetResult();
        }

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await goi).Status);
        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
    }

    /// <summary>NFR-011 / §5.5 trên SQL thật: <c>Requested</c> đã duyệt tính hạn từ lúc DUYỆT, không phải lúc tạo.</summary>
    [Fact]
    public async Task Job_treo_tinh_han_tu_luc_duyet__SQL_that()
    {
        var (v, _, id) = await GieoUnknownAsync(Guid.NewGuid());
        await W212eGieo.ExecAsync(ha.Nguon, """
            update "ShpCodAdjustments" set "Status" = 0, "FailureCode" = null, "FailureReason" = null,
                "RequestedAtUtc" = now() - interval '3 days', "ApprovedBy" = gen_random_uuid(), "ApprovedAtUtc" = now() - interval '5 minutes' where "Id" = $1
            """, id);

        Assert.Equal(0, await JobTreoAsync());
        Assert.Equal((int)CodAdjustmentStatus.Requested, await TrangThaiSoAsync(v.ShipmentId));

        await W212eGieo.ExecAsync(ha.Nguon, """update "ShpCodAdjustments" set "ApprovedAtUtc" = now() - interval '1 hour' where "Id" = $1""", id);
        Assert.Equal(0, await JobTreoAsync());
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await TrangThaiSoAsync(v.ShipmentId));
    }

    /// <summary>TC-23 (a) với 4 thể hiện job ĐỒNG THỜI cùng kỳ (khoá + guard thật): đọc hãng một lần, một dòng lệch, không thể hiện nào báo lỗi. Kỳ sau thêm 0 ETO (TC-20, TC-23 (b)).</summary>
    [Fact]
    public async Task TC23_4_the_hien_job_cung_ky__doc_hang_1_lan__ETO_lech_khong_nhan_doi()
    {
        var (v, hang, _) = await GieoUnknownAsync(Guid.NewGuid());
        hang.DocLai = CodProviderSnapshot.Read(270_000, "VND");
        var truocDoc = hang.LoiGoi.Count(x => x == "doc");
        var truocEto = await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentDiscrepancyFound", v.ShipmentId);
        var luc = DateTime.UtcNow;

        var kq = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => JobDoiSoatAsync(hang, luc))));

        Assert.All(kq, x => Assert.Equal(0, x));
        Assert.Equal(1, hang.LoiGoi.Count(x => x == "doc") - truocDoc);
        Assert.Equal(1, await DemLechTheoLoaiAsync(v, ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal(truocEto + 1, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentDiscrepancyFound", v.ShipmentId));

        Assert.Equal(0, await JobDoiSoatAsync(hang, luc.AddMinutes(15)));

        Assert.Equal(truocEto + 1, await W212eDb.DemOutboxAsync(ha.Nguon, "ShipmentDiscrepancyFound", v.ShipmentId));
    }

    /// <summary>NFR-012: tenant khác (kể cả host) không đối soát/đóng được yêu cầu của tenant A, 0 lời gọi hãng; đúng tenant thì đối soát tay qua khoá thật ra <c>Confirmed</c>.</summary>
    [Fact]
    public async Task Doi_soat_tay_va_dong_tay_cheo_tenant__bi_chan_0_loi_goi_hang()
    {
        var tenantA = Guid.NewGuid();
        var (v, hang, id) = await GieoUnknownAsync(tenantA);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");
        var truoc = hang.LoiGoi.Count;

        foreach (var khac in new Guid?[] { Guid.NewGuid(), null })
        {
            using var scope = ha.Di.CreateScope();
            using var _ = scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(khac);
            var doiSoat = TaoDoiSoat(scope.ServiceProvider, hang);
            Assert.Equal(ShippingHubErrorCodes.CodShipmentNotFound, await MaLoiAsync(() => doiSoat.ReconcileAsync(v.ShipmentId)));
            await Assert.ThrowsAnyAsync<EntityNotFoundException>(() => DongTayAsync(hang, id, khac));
        }

        Assert.Equal(truoc, hang.LoiGoi.Count);
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await TrangThaiSoAsync(v.ShipmentId));

        using (var scope = ha.Di.CreateScope())
        using (scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            var kq = await TaoDoiSoat(scope.ServiceProvider, hang).ReconcileAsync(v.ShipmentId);
            Assert.Equal((CodReconcileOutcome.Confirmed, CodAdjustmentStatus.Confirmed), (kq.Outcome, kq.Adjustment!.Status));
        }

        Assert.Equal(300_000, await CodAsync(v.ShipmentId));
    }
}

public partial class ShippingHubCodHttpTests
{
    /// <summary>TC-59 (d) / <c>D-562</c>: người có <c>.Discrepancies.Resolve</c> nhưng thiếu <c>.Cod.CloseUnknown</c> ⇒ <c>403</c>, yêu cầu giữ nguyên.</summary>
    [Fact]
    public async Task TC59_d_quyen_dong_lech_khong_dong_duoc_yeu_cau_Unknown__403()
    {
        using var chiDongLech = await ha.NguoiDungAsync(eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve);
        var id = await GieoYeuCauAsync(await VanDonGhnAsync(), CodAdjustmentStatus.Unknown);

        using var rp = await chiDongLech.PostAsJsonAsync($"{V1}/cod-adjustments/{id}/close-unknown", new { reason = "Ke toan dong yeu cau nay" });

        Assert.Equal(HttpStatusCode.Forbidden, rp.StatusCode);
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", id));
    }

    /// <summary>TC-59 (a): <c>ResolveDiscrepancyAsync</c> chỉ đóng dòng lệch, KHÔNG đổi trạng thái yêu cầu.</summary>
    [Fact]
    public async Task TC59_a_dong_dong_lech_khong_doi_trang_thai_yeu_cau()
    {
        var vanDon = await VanDonGhnAsync();
        var yeuCau = await GieoYeuCauAsync(vanDon, CodAdjustmentStatus.Unknown);
        var lech = Guid.NewGuid();
        await W212eGieo.ExecAsync(ha.Nguon, """
            insert into "ShpDiscrepancies"
              ("Id","TenantId","ShipmentId","RunId","Kind","ExpectedStatus","ActualStatus","ExpectedAmount","ActualAmount","Currency","ActualCurrency","DetectedAtUtc","LastSeenAtUtc","ResolvedAtUtc","ResolutionNote")
            values ($1,null,$2,$3,$4,1,null,250000,270000,'VND','VND',now(),now(),null,null)
            """, lech, vanDon, "qa-" + lech.ToString("N")[..8], (int)ShipmentDiscrepancyKind.AmountMismatch);

        var rs = await DocAsync(ha.Admin.PostAsJsonAsync($"{V1}/discrepancies/{lech}/resolve", new { resolutionNote = "Ke toan da xu ly" }));

        Assert.True(rs.Status == HttpStatusCode.OK, $"HTTP {(int)rs.Status} {rs.Body}");
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "Id" = $1""", yeuCau));
    }
}

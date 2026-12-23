using System.Net;
using System.Net.Http.Json;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2d2` — đối soát COD, hai job và đóng tay trên PostgreSQL/Redis/outbox thật. Đo những gì bản unit không chứng minh được: truy vấn qua bộ lọc tenant, rollback khi so-và-đặt lệch,
/// guard idempotency của job với tenant khác host, đăng ký DI.
/// </summary>
public partial class ShippingHubCodHostTests
{
    private const string LyDoDong = "Ke toan da goi hang xac nhan";

    private sealed class DongHoQa(DateTime utc) : IClock
    {
        public DateTime Now => utc;
        public DateTimeKind Kind => DateTimeKind.Utc;
        public bool SupportsMultipleTimezone => false;
        public DateTime Normalize(DateTime dateTime) => dateTime.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : dateTime.ToUniversalTime();
        public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
        public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
        public DateTime ConvertToUtc(DateTime dateTime) => dateTime.ToUniversalTime();
    }

    /// <summary>Bộ đối soát thật đọc đúng hãng giả.</summary>
    private static ShipmentCodReconciler TaoDoiSoat(IServiceProvider sp, HangCodGia hang)
    {
        var opt = new ShippingHubOptions();
        opt.Providers[hang.ProviderCode] = new ShippingHubProviderOptions
        {
            Enabled = true,
            Cod = new ShippingHubCodProviderOptions { Enabled = true, RequiresOtpToChangeCod = hang.CanOtp, MaxCodAmount = 5_000_000m, CodChangeApiPath = "/doi", CodReadApiPath = "/doc" },
        };
        var caiDat = new CaiDat("2000000");
        return ActivatorUtilities.CreateInstance<ShipmentCodReconciler>(sp, new CodProviderGate(new MotHang(hang), new TuyChon(opt), caiDat), caiDat);
    }

    /// <summary>Job thật với client hãng giả; <paramref name="luc"/> quyết định <c>runId</c> (mỗi phút một kỳ).</summary>
    private async Task<int> JobDoiSoatAsync(HangCodGia hang, DateTime luc)
    {
        using var scope = ha.Di.CreateScope();
        var job = ActivatorUtilities.CreateInstance<CodReconcileJob>(scope.ServiceProvider, TaoDoiSoat(scope.ServiceProvider, hang), new DongHoQa(luc));
        return await job.ChayAsync();
    }

    private async Task<CodAdjustmentDto> DongTayAsync(HangCodGia hang, Guid id, Guid? tenant = null)
    {
        using var scope = ha.Di.CreateScope();
        var doiSoat = TaoDoiSoat(scope.ServiceProvider, hang);
        return await ChayAsync(hang, s => s.CloseUnknownAsync(id, LyDoDong, doiSoat), tenant: tenant);
    }

    /// <summary>Yêu cầu <c>Unknown</c> thật (hãng không OTP, đọc lại không được): COD 250.000 → 300.000 trong <paramref name="tenant"/>.</summary>
    private async Task<(W212eGieo.VanDon V, HangCodGia Hang, Guid Id)> GieoUnknownAsync(Guid? tenant)
    {
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: tenant);
        var hang = new HangCodGia(v.Prov) { CanOtp = false };
        var dto = await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: tenant);
        Assert.Equal(CodAdjustmentStatus.Unknown, dto.Status);
        return (v, hang, dto.Id);
    }

    private Task<long> TrangThaiSoAsync(Guid shipmentId) => W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpCodAdjustments" where "ShipmentId" = $1""", shipmentId);

    private Task<long> DemLechTheoLoaiAsync(W212eGieo.VanDon v, ShipmentDiscrepancyKind kind)
        => W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2 and coalesce("TenantId"::text, '') = $3""", v.ShipmentId, (int)kind, v.Tenant?.ToString() ?? "");

    /// <summary>TC-32 + TC-10 (nhánh job), job lấy thẳng từ DI của Host, tenant khác host, chạy hai lần.</summary>
    [Fact]
    public async Task TC32_TC10_job_treo_tu_DI__tenant_khac_host()
    {
        var tenant = Guid.NewGuid();
        var ds = new List<(W212eGieo.VanDon V, HangCodGia Hang)>();
        for (var i = 0; i < 3; i++)
        {
            var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: tenant);
            var hang = new HangCodGia(v.Prov);
            Assert.Equal(CodAdjustmentStatus.OtpSent, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k", 300_000m)), tenant: tenant)).Status);
            ds.Add((v, hang));
        }

        await W212eGieo.ExecAsync(ha.Nguon, """
            update "ShpCodAdjustments" set "Status" = 0, "RequestedAtUtc" = now() - interval '1 hour', "OtpSentAtUtc" = null, "OtpExpiresAtUtc" = null where "ShipmentId" = $1
            """, ds[0].V.ShipmentId);
        await W212eGieo.ExecAsync(ha.Nguon, """update "ShpCodAdjustments" set "OtpExpiresAtUtc" = now() - interval '1 minute' where "ShipmentId" = $1""", ds[1].V.ShipmentId);
        await W212eGieo.ExecAsync(ha.Nguon, """update "ShpCodAdjustments" set "Status" = 1, "RequestedAtUtc" = now() - interval '30 days' where "ShipmentId" = $1""", ds[2].V.ShipmentId);

        for (var lan = 0; lan < 2; lan++)
        {
            using var scope = ha.Di.CreateScope();
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<CodStaleRequestJob>().ChayAsync());
        }

        Assert.Equal((int)CodAdjustmentStatus.Unknown, await TrangThaiSoAsync(ds[0].V.ShipmentId));
        Assert.Equal((int)CodAdjustmentStatus.OtpExpired, await TrangThaiSoAsync(ds[1].V.ShipmentId));
        Assert.Equal((int)CodAdjustmentStatus.PendingApproval, await TrangThaiSoAsync(ds[2].V.ShipmentId));
        Assert.Equal(1, await DemLechTheoLoaiAsync(ds[0].V, ShipmentDiscrepancyKind.CodAdjustUnknown));
        Assert.Equal(0, await DemLechAsync(ds[1].V.ShipmentId));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", ds[1].V.ShipmentId));
        Assert.All(ds, x => Assert.Equal(["otp"], x.Hang.LoiGoi));
    }

    /// <summary>TC-20, TC-55, TC-23: tenant khác host; cùng kỳ chạy hai lần không ném/không đọc lại; kỳ sau vẫn một dòng lệch, chỉ đổi <c>LastSeenAtUtc</c>.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC20_TC55_TC23_job_doi_soat_so_thu_ba__1_dong_lech_COD_giu_nguyen(bool coTenant)
    {
        var tenant = coTenant ? Guid.NewGuid() : (Guid?)null;
        var (v, hang, _) = await GieoUnknownAsync(tenant);
        hang.DocLai = CodProviderSnapshot.Read(270_000, "VND");
        var luc = DateTime.UtcNow;

        Assert.Equal(0, await JobDoiSoatAsync(hang, luc));
        Assert.Equal(0, await JobDoiSoatAsync(hang, luc));
        Assert.Equal(["doi", "doc", "doc"], hang.LoiGoi);
        Assert.Equal(1, await DemLechTheoLoaiAsync(v, ShipmentDiscrepancyKind.AmountMismatch));

        Assert.Equal(0, await JobDoiSoatAsync(hang, luc.AddMinutes(15)));

        Assert.Equal(["doi", "doc", "doc", "doc"], hang.LoiGoi);
        Assert.Equal(1, await DemLechTheoLoaiAsync(v, ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2 and "LastSeenAtUtc" > "DetectedAtUtc" """, v.ShipmentId, (int)ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal((int)CodAdjustmentStatus.Unknown, await TrangThaiSoAsync(v.ShipmentId));
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
    }

    [Theory]
    [InlineData(300_000, CodAdjustmentStatus.Confirmed, 300_000, "CodAdjustmentConfirmed")]
    [InlineData(250_000, CodAdjustmentStatus.Failed, 250_000, "CodAdjustmentFailed")]
    public async Task Job_doi_soat_ket_luan_duoc__tenant_khac_host(long hangGiu, CodAdjustmentStatus mong, long codMong, string eto)
    {
        var tenant = Guid.NewGuid();
        var (v, hang, _) = await GieoUnknownAsync(tenant);
        hang.DocLai = CodProviderSnapshot.Read(hangGiu, "VND");

        Assert.Equal(0, await JobDoiSoatAsync(hang, DateTime.UtcNow));

        Assert.Equal((int)mong, await TrangThaiSoAsync(v.ShipmentId));
        Assert.Equal(codMong, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, eto, v.ShipmentId));
        await KiemMotDongAsync(v, codMong, ShipmentCodRecordStatus.Pending);
    }

    /// <summary>TC-59 (b): đóng tay trong tenant khác host; giải phóng chỗ cho yêu cầu mới; đóng lần hai ⇒ <c>0302</c>.</summary>
    [Fact]
    public async Task TC59_b_dong_tay__Failed_co_nguoi_dong_COD_giu_nguyen()
    {
        var tenant = Guid.NewGuid();
        var (v, hang, id) = await GieoUnknownAsync(tenant);
        hang.DocLai = CodProviderSnapshot.Read(270_000, "VND");

        var dto = await DongTayAsync(hang, id, tenant);

        Assert.Equal(CodAdjustmentStatus.Failed, dto.Status);
        Assert.NotNull(dto.ClosedBy);
        Assert.Equal(250_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentFailed", v.ShipmentId));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2 and "ResolvedAtUtc" is null""", v.ShipmentId, (int)ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal(ShippingHubErrorCodes.CodChangeNotPermitted, await MaLoiAsync(() => DongTayAsync(hang, id, tenant)));
        Assert.Equal(2, (await ChayAsync(hang, s => s.RequestAsync(v.ShipmentId, YeuCau("k2", 320_000m)), tenant: tenant)).AttemptNo);
    }

    /// <summary>TC-59 (e): so-và-đặt lệch trên DB thật ⇒ cả UoW xác nhận bị huỷ (không còn <c>ConfirmedAtUtc</c>), rồi đóng tay.</summary>
    [Fact]
    public async Task TC59_e_so_va_dat_lech_roi_dong_tay__rollback_that()
    {
        var (v, hang, id) = await GieoUnknownAsync(null);
        await W212eGieo.ExecAsync(ha.Nguon, """update "ShpShipments" set "CodAmount" = 260000 where "Id" = $1""", v.ShipmentId);
        hang.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        var dto = await DongTayAsync(hang, id);

        Assert.Equal((CodAdjustmentStatus.Failed, (DateTime?)null), (dto.Status, dto.ConfirmedAtUtc));
        Assert.Equal(260_000, await CodAsync(v.ShipmentId));
        Assert.Equal(1, await DemLechTheoLoaiAsync(v, ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal(0, await W212eDb.DemOutboxAsync(ha.Nguon, "CodAdjustmentConfirmed", v.ShipmentId));
    }

    /// <summary>TC-60 (f1)/(f2): quét bù theo tenant qua cùng cửa tạo dòng; tenant khác không bị chạm; job bù đúng dòng cho từng tenant.</summary>
    [Fact]
    public async Task TC60_f_quet_bu_dong_thieu_theo_tenant()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var vA = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: a);
        var huyA = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Cancelled, tenant: a, prov: vA.Prov);
        var vB = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, tenant: b, prov: vA.Prov);
        var vHost = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Created, prov: vA.Prov);
        var chuaCoMa = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Draft, tenant: a, prov: vA.Prov, tracking: null);

        using (var scope = ha.Di.CreateScope())
        using (scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(a))
        {
            var job = scope.ServiceProvider.GetRequiredService<CodReconcileJob>();
            Assert.Equal(2, await job.QuetBuAsync(vA.Prov));
            Assert.Equal(0, await job.QuetBuAsync(vA.Prov));
        }

        await KiemMotDongAsync(vA, 250_000, ShipmentCodRecordStatus.Pending);
        await KiemMotDongAsync(huyA, 250_000, ShipmentCodRecordStatus.Cancelled);
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", vB.ShipmentId));

        using (var scope = ha.Di.CreateScope())
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<CodReconcileJob>().ChayAsync());

        await KiemMotDongAsync(vB, 250_000, ShipmentCodRecordStatus.Pending);
        await KiemMotDongAsync(vHost, 250_000, ShipmentCodRecordStatus.Pending);
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCodRecords" where "ShipmentId" = $1""", chuaCoMa.ShipmentId));
    }

    /// <summary>TC-63 (e) + quét bù (c), tenant khác host.</summary>
    [Fact]
    public async Task TC63_e_quet_bu_Collected_va_Cancelled__tenant_khac_host()
    {
        var tenant = Guid.NewGuid();
        var giao = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Delivered, tenant: tenant);
        var huy = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.Cancelled, tenant: tenant);
        await GieoDongAsync(giao, Guid.NewGuid());
        await GieoDongAsync(huy);

        for (var lan = 0; lan < 2; lan++)
        {
            using var scope = ha.Di.CreateScope();
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<CodReconcileJob>().ChayAsync());
        }

        await PhatDaGiaoAsync(giao);
        await KiemMotDongAsync(giao, 250_000, ShipmentCodRecordStatus.Collected);
        await KiemMotDongAsync(huy, 250_000, ShipmentCodRecordStatus.Cancelled);
        Assert.Equal(1, await W212eDb.DemOutboxAsync(ha.Nguon, "CodCollected", giao.ShipmentId));
    }
}

public partial class ShippingHubCodHttpTests
{
    /// <summary>Mã lỗi qua HTTP của 2 route `W28-2d2`: đóng tay ngoài <c>Unknown</c> ⇒ <c>0302</c>; lý do ngắn ⇒ <c>0312</c>; đối soát vận đơn lạ ⇒ <c>0301</c>; không có gì để đối soát ⇒ <c>200</c>.</summary>
    [Fact]
    public async Task Close_unknown_va_cod_reconcile__ma_loi_qua_HTTP()
    {
        var id = await VanDonGhnAsync();
        var choDuyet = await GieoYeuCauAsync(id, CodAdjustmentStatus.PendingApproval);
        var url = $"{V1}/cod-adjustments/{choDuyet}/close-unknown";

        var sai = await DocAsync(ha.Admin.PostAsJsonAsync(url, new { reason = "Ke toan dong yeu cau nay" }));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodChangeNotPermitted), (sai.Status, sai.Code));
        var ngan = await DocAsync(ha.Admin.PostAsJsonAsync(url, new { reason = "abc" }));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodReasonTooShort), (ngan.Status, ngan.Code));
        var la = await DocAsync(ha.Admin.PostAsync($"{V1}/shipments/{Guid.NewGuid()}/cod-reconcile", null));
        Assert.Equal((HttpStatusCode.BadRequest, ShippingHubErrorCodes.CodShipmentNotFound), (la.Status, la.Code));

        var rong = await DocAsync(ha.Admin.PostAsync($"{V1}/shipments/{id}/cod-reconcile", null));
        Assert.True(rong.Status == HttpStatusCode.OK, $"HTTP {(int)rong.Status} {rong.Body}");
        Assert.Equal((int)CodReconcileOutcome.NothingToReconcile, rong.Body.GetProperty("outcome").GetInt32());
    }
}

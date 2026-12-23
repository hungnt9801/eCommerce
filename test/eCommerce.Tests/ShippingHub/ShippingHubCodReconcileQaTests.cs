using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Logging;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` `W28-2d2` — phản biện QA: một phần tử lỗi không chặn phần còn lại của nhịp (quét phải đỏ khi bỏ <c>try/catch</c> theo phần tử),
/// gộp dòng lệch qua hai yêu cầu (TC-23), log của nhịp (TC-22, TC-60 (f)).
/// </summary>
public partial class ShippingHubCodAdjusterTests
{
    private static ShipmentCodAdjustment ThemUnknown(Rig r, DateTime luc)
    {
        var a = ThemTreo(r, luc);
        a.MarkUnknown(Ma0309, "Chua biet hang da ap hay chua.");
        return a;
    }

    /// <summary>Đối soát: yêu cầu xử lý TRƯỚC (mới nhất) ném khi ghi ⇒ yêu cầu sau vẫn được đối soát, nhóm không bị tính lỗi.</summary>
    [Fact]
    public async Task Job_doi_soat_mot_yeu_cau_nem__yeu_cau_con_lai_van_duoc_doi_soat()
    {
        var r = new Rig();
        var sau = ThemUnknown(r, T0.AddMinutes(-20));
        var loi = ThemUnknown(r, T0.AddMinutes(-10)); // job lấy yêu cầu mới trước
        r.Client.DocLai = CodProviderSnapshot.Read(300_000, "VND");
        r.AdjustmentsMoc.TruocSua = a =>
        {
            if (a.Id == loi.Id)
                throw new TimeoutException("db");
        };

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.Equal(CodAdjustmentStatus.Failed, sau.Status);
        Assert.Single(r.LogJob.At(LogLevel.Error), l => l.Contains(loi.ShipmentId.ToString(), StringComparison.Ordinal));
    }

    /// <summary>Job treo: yêu cầu cũ nhất (xử lý trước) ném ⇒ yêu cầu sau vẫn được đóng trong CÙNG nhịp (NFR-011).</summary>
    [Fact]
    public async Task Job_treo_mot_yeu_cau_nem__yeu_cau_con_lai_van_dong()
    {
        var r = new Rig();
        var loi = ThemTreo(r, T0.AddMinutes(-60));
        var sau = ThemTreo(r, T0.AddMinutes(-30));
        r.AdjustmentsMoc.TruocSua = a =>
        {
            if (a.Id == loi.Id)
                throw new TimeoutException("db");
        };

        Assert.Equal(0, await r.JobTreo.ChayAsync());

        Assert.Equal(CodAdjustmentStatus.Unknown, sau.Status);
        Assert.Contains(r.Discrepancies.TatCa, d => d.ShipmentId == sau.ShipmentId && d.Kind == ShipmentDiscrepancyKind.CodAdjustUnknown);
    }

    /// <summary>Quét bù (b): một vận đơn chèn lỗi ⇒ vận đơn còn lại vẫn được bù.</summary>
    [Fact]
    public async Task Quet_bu_mot_van_don_nem__van_don_con_lai_van_duoc_bu()
    {
        var r = new Rig();
        r.ThemVanDon(100_000m, maHang: "TRK-2");
        Guid? loi = null;
        r.CodRecordsMoc.TruocChen = d =>
        {
            loi ??= d.ShipmentId;
            if (d.ShipmentId == loi)
                throw new TimeoutException("db");
        };

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.NotNull(loi);
        Assert.Equal(r.Shipments.TatCa.Single(s => s.Id != loi).Id, Assert.Single(r.CodRecords.TatCa).ShipmentId);
    }

    /// <summary>TC-23 cho <c>CodAdjustUnknown</c>: đóng tay không đóng dòng lệch ⇒ yêu cầu sau treo tiếp KHÔNG sinh dòng thứ hai, không phát ETO lần hai.</summary>
    [Fact]
    public async Task TC23_CodAdjustUnknown_dang_mo__yeu_cau_sau_treo_chi_cap_nhat_LastSeen()
    {
        var r = new Rig();
        var dau = ThemTreo(r, T0.AddMinutes(-16));
        await r.JobTreo.ChayAsync();
        dau.CloseUnknown(NguoiDuyet, LyDoDong, T0);

        var sau = new ShipmentCodAdjustment(Guid.NewGuid(), null, dau.ShipmentId, 2, 300_000m, 320_000m, "VND", LyDo, requiresApproval: false, requiresOtp: false,
            "CodAdjust:treo:sau", new string('b', 64), NguoiYeuCau, T0);
        r.Adjustments.Them(sau);
        r.Clock.Utc = T0.AddMinutes(16);
        await r.JobTreo.ChayAsync();

        Assert.Equal(CodAdjustmentStatus.Unknown, sau.Status);
        Assert.Equal(T0.AddMinutes(16), Assert.Single(Lech(r, ShipmentDiscrepancyKind.CodAdjustUnknown)).LastSeenAtUtc);
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>());
    }

    /// <summary><c>D-639</c> (3): yêu cầu cũ 3 ngày VỪA duyệt không bị đóng; quá 15 phút (mặc định <c>StaleRequestMinutes</c>) kể từ lúc DUYỆT ⇒ <c>Unknown</c> + đúng một dòng lệch.</summary>
    [Fact]
    public async Task D639_3_yeu_cau_cu_vua_duyet_khong_dong__duyet_qua_15_phut_thi_Unknown()
    {
        var r = new Rig();
        var a = ThemTreo(r, T0.AddDays(-3), duyetLuc: T0);

        await r.JobTreo.ChayAsync();
        r.Clock.Utc = T0.AddMinutes(15); // đúng hạn, chưa "quá"
        await r.JobTreo.ChayAsync();

        Assert.Equal(CodAdjustmentStatus.Requested, a.Status);
        Assert.Empty(r.Discrepancies.TatCa);

        r.Clock.Utc = T0.AddMinutes(15).AddSeconds(1);
        Assert.Equal(0, await r.JobTreo.ChayAsync());

        Assert.Equal((CodAdjustmentStatus.Unknown, Ma0309), (a.Status, a.FailureCode));
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Empty(r.Client.LoiGoi);
    }

    /// <summary><c>D-639</c> (5) / §3.2 #17 (b): hãng không đọc được qua 2 nhịp job ⇒ vẫn <c>Unknown</c>, không thêm/không "thấy lại" dòng lệch, không ETO mới, COD nguyên.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task D639_5_khong_doc_duoc_qua_2_nhip__van_Unknown__so_dong_lech_khong_tang(bool clientNem)
    {
        var (r, a) = await ChoDoiSoatAsync();
        if (clientNem)
            r.Client.Nem = new TimeoutException();
        var lechDau = Assert.Single(r.Discrepancies.TatCa);
        var seenDau = lechDau.LastSeenAtUtc;
        var etoLech = r.Eto<ShipmentDiscrepancyFoundEto>().Count();

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());
        r.Clock.Utc = T0.AddMinutes(15);
        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.Equal(["doc", "doc"], r.Client.LoiGoi); // nhịp hai thật sự đọc lại, không bị guard nhịp một chặn
        Assert.Equal(CodAdjustmentStatus.Unknown, a.Status);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(seenDau, Assert.Single(r.Discrepancies.TatCa).LastSeenAtUtc);
        Assert.Equal(etoLech, r.Eto<ShipmentDiscrepancyFoundEto>().Count());
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
        Assert.Equal(2, r.Metric.SumAll(eCommerceMetricNames.ShippingReconcileFailedTotal));
    }

    /// <summary>TC-22: bỏ nhịp phải có dấu vết log, không chỉ metric.</summary>
    [Fact]
    public async Task TC22_bo_nhip_co_log_canh_bao()
    {
        var (r, _) = await ChoDoiSoatAsync();
        r.Lock.Busy.Add($"shipping:cod-reconcile:{Rig.Hang}:host");

        await r.JobDoiSoat.ChayAsync();

        Assert.Single(r.LogJob.At(LogLevel.Warning), l => l.Contains("[SHP-COD-RECON-SKIP]", StringComparison.Ordinal));
    }

    /// <summary>TC-60 (f) / NFR-009: bù nhiều dòng ⇒ đúng MỘT dòng <c>Information</c> tổng; nhịp kế không bù gì ⇒ 0 dòng <c>Information</c>.</summary>
    [Fact]
    public async Task TC60_f_mot_dong_Information_tong_moi_nhip()
    {
        var r = new Rig();
        r.ThemVanDon(100_000m, maHang: "TRK-2");
        r.ThemVanDon(70_000m, maHang: "TRK-3");

        await r.JobDoiSoat.ChayAsync();

        Assert.Contains("dòng bù 3", Assert.Single(r.LogJob.At(LogLevel.Information)), StringComparison.Ordinal);

        r.Clock.Utc = T0.AddMinutes(15);
        await r.JobDoiSoat.ChayAsync();

        Assert.Single(r.LogJob.At(LogLevel.Information));
        Assert.Equal(0, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal));
    }
}

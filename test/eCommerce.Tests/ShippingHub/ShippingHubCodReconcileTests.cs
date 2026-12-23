using System.Diagnostics.Metrics;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Logging;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` lát `W28-2d2` — <see cref="ShipmentCodReconciler"/>, <see cref="CodReconcileJob"/>, <see cref="CodStaleRequestJob"/>, đóng tay <c>Unknown</c> (repo/UoW giả).
/// SQL thật, lọc tenant, guard theo tenant và đăng ký DI đo ở `ShippingHubCodReconcileHostTests`.
/// </summary>
public partial class ShippingHubCodAdjusterTests
{
    private const string Ma0303Job = "eCommerce:Shipping:0303";
    private const string MaKhoaBan = "eCommerce:Lock:0001";
    private const string LyDoDong = "Ke toan da goi hang xac nhan";

    /// <summary>Yêu cầu <c>Unknown</c> thật (hãng không cần OTP, đọc lại không được) 300.000 → 350.000, có dòng sổ và 1 dòng lệch <c>CodAdjustNotApplied</c>.</summary>
    private static async Task<(Rig R, ShipmentCodAdjustment A)> ChoDoiSoatAsync()
    {
        var r = new Rig(otp: false);
        r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
        Assert.Equal(CodAdjustmentStatus.Unknown, (await r.YeuCau(350_000m)).Status);
        r.Client.LoiGoi.Clear();
        return (r, r.Adjustments.TatCa.Single());
    }

    /// <summary>So-và-đặt lệch ⇒ DB thật huỷ cả UoW; repo giả thì phải tự trả yêu cầu về <c>Unknown</c>.</summary>
    private static void SoLechGiaLapRollback(Rig r, ShipmentCodAdjustment a)
        => r.KhiSoLech = () =>
        {
            Dat(a, nameof(ShipmentCodAdjustment.Status), CodAdjustmentStatus.Unknown);
            Dat(a, nameof(ShipmentCodAdjustment.ConfirmedAtUtc), null);
        };

    private static ShipmentDiscrepancy[] Lech(Rig r, ShipmentDiscrepancyKind kind) => r.Discrepancies.TatCa.Where(d => d.Kind == kind).ToArray();

    private static long DocGaugeChuaThu(Rig r)
    {
        var meter = r.Metric.Metrics.ShippingCodAdjustConfirmed.Meter;
        long? gia = null;
        using var l = new MeterListener();
        l.InstrumentPublished = (inst, x) =>
        {
            if (ReferenceEquals(inst.Meter, meter) && inst.Name == eCommerceMetricNames.ShippingCodPendingAmount)
                x.EnableMeasurementEvents(inst);
        };
        l.SetMeasurementEventCallback<long>((_, v, _, _) => gia = v);
        l.Start();
        l.RecordObservableInstruments();
        return gia ?? -1;
    }

    // ═════════════════════════ Đối soát yêu cầu Unknown (§3.2 #12, #13, #17) ═════════════════════════

    [Fact]
    public async Task DoiSoat_hang_giu_so_moi__Confirmed_CodAmount_va_dong_so_theo_so_moi__khong_gui_lai_lenh_doi()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.Equal(CodAdjustmentStatus.Confirmed, a.Status);
        Assert.Equal(350_000m, r.VanDon.CodAmount);
        Assert.Equal(350_000m, r.CodRecords.TatCa.Single().Amount);
        Assert.Single(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.Equal(["doc"], r.Client.LoiGoi);
        Assert.Equal(1, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal));
    }

    [Fact]
    public async Task DoiSoat_hang_giu_so_cu__Failed_giu_ma_loi_goc_COD_khong_doi()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(300_000, "VND");

        await r.JobDoiSoat.ChayAsync();

        Assert.Equal((CodAdjustmentStatus.Failed, Ma0309), (a.Status, a.FailureCode));
        Assert.Null(a.ClosedBy);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Single(r.Eto<CodAdjustmentFailedEto>());
        Assert.Single(r.Discrepancies.TatCa); // chỉ dòng có từ lúc yêu cầu
        Assert.Equal(["doc"], r.Client.LoiGoi);
    }

    /// <summary>TC-20, TC-55, TC-59 (a), TC-23 (b): số thứ ba ⇒ giữ <c>Unknown</c> + 1 <c>AmountMismatch</c> (1 ETO); kỳ sau chỉ đổi <c>LastSeenAtUtc</c>.</summary>
    [Fact]
    public async Task TC20_TC55_TC59a_so_thu_ba__giu_Unknown_1_dong_lech_qua_2_ky()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(270_000, "VND");

        await r.JobDoiSoat.ChayAsync();

        var lech = Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal((300_000m, 270_000m, "VND", "202612230300"), (lech.ExpectedAmount, lech.ActualAmount, lech.ActualCurrency, lech.RunId));
        Assert.Equal((CodAdjustmentStatus.Unknown, 300_000m), (a.Status, r.VanDon.CodAmount));
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>(), e => e.Kind == ShipmentDiscrepancyKind.AmountMismatch);
        Assert.Equal(1, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAmountMismatchTotal));

        r.Clock.Utc = T0.AddMinutes(15);
        await r.JobDoiSoat.ChayAsync();

        Assert.Equal(T0.AddMinutes(15), Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch)).LastSeenAtUtc);
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>(), e => e.Kind == ShipmentDiscrepancyKind.AmountMismatch);
        Assert.Equal(["doc", "doc"], r.Client.LoiGoi);
    }

    /// <summary>TC-23 (a): cùng kỳ chạy hai lần ⇒ guard phát lại, hãng được đọc đúng một lần.</summary>
    [Fact]
    public async Task TC23_a_cung_ky_chay_2_lan__guard_khong_chay_lai()
    {
        var (r, _) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(270_000, "VND");

        await r.JobDoiSoat.ChayAsync();
        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.Equal(["doc"], r.Client.LoiGoi);
        Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch));
    }

    [Theory]
    [InlineData("khong-doc-duoc", 1)]
    [InlineData("client-nem", 1)]
    [InlineData("chua-cau-hinh", 0)]
    public async Task DoiSoat_khong_doc_duoc__giu_Unknown_khong_nem_khong_them_dong_lech(string ca, int soLoiGoi)
    {
        var (r, a) = await ChoDoiSoatAsync();
        if (ca == "client-nem")
            r.Client.Nem = new TimeoutException();
        if (ca == "chua-cau-hinh")
            r.Cod.Enabled = false;

        var kq = await r.DoiSoat.ReconcileAsync(r.VanDon.Id);

        Assert.Equal(CodReconcileOutcome.NotReadable, kq.Outcome);
        Assert.Equal(CodAdjustmentStatus.Unknown, a.Status);
        Assert.Equal(soLoiGoi, r.Client.LoiGoi.Count);
        Assert.Single(r.Discrepancies.TatCa);
        Assert.Equal(1, r.Metric.SumAll(eCommerceMetricNames.ShippingReconcileFailedTotal));
    }

    /// <summary>§3.2 #17 (c): hãng giữ số mới nhưng sổ ta đã khác số cũ ⇒ không ghi đè.</summary>
    [Fact]
    public async Task DoiSoat_so_va_dat_lech__giu_Unknown_AmountMismatch_khong_ghi_de()
    {
        var (r, a) = await ChoDoiSoatAsync();
        Dat(r.VanDon, nameof(Shipment.CodAmount), 260_000m);
        SoLechGiaLapRollback(r, a);
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");

        var kq = await r.DoiSoat.ReconcileAsync(r.VanDon.Id);

        Assert.Equal(CodReconcileOutcome.LedgerChanged, kq.Outcome);
        Assert.Equal((CodAdjustmentStatus.Unknown, 260_000m), (a.Status, r.VanDon.CodAmount));
        var lech = Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch));
        Assert.Equal((300_000m, 260_000m), (lech.ExpectedAmount, lech.ActualAmount));
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
    }

    // ═════════════════════════ Đối soát tay ═════════════════════════

    [Fact]
    public async Task TriggerReconcile__khong_co_Unknown_thi_0_loi_goi__chua_co_ma_hang_0301__khoa_ban_Lock0001()
    {
        var r = new Rig();
        var kq = await r.DoiSoat.ReconcileAsync(r.VanDon.Id);
        Assert.Equal((CodReconcileOutcome.NothingToReconcile, (CodAdjustmentDto?)null), (kq.Outcome, kq.Adjustment));
        Assert.Empty(r.Client.LoiGoi);

        var chuaCoMa = r.ThemVanDon(100_000m, maHang: null, status: ShipmentStatus.Draft);
        await NemMa(Ma0301, () => r.DoiSoat.ReconcileAsync(chuaCoMa.Id));
        await NemMa(Ma0301, () => r.DoiSoat.ReconcileAsync(Guid.NewGuid()));

        r.Lock.Busy.Add($"shipping:cod-adjust:host:{r.VanDon.Id}");
        await NemMa(MaKhoaBan, () => r.DoiSoat.ReconcileAsync(r.VanDon.Id));
        Assert.Equal(TimeSpan.FromSeconds(ShippingHubSettingNames.Defaults.LockWaitSeconds), r.Lock.Asked[^1].Timeout);
    }

    [Fact]
    public async Task TriggerReconcile_tra_yeu_cau_sau_doi_soat_va_RunId_man()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(270_000, "VND");

        var kq = await r.DoiSoat.ReconcileAsync(r.VanDon.Id);

        Assert.Equal((CodReconcileOutcome.AmountMismatch, a.Id, CodAdjustmentStatus.Unknown), (kq.Outcome, kq.Adjustment!.Id, kq.Adjustment.Status));
        Assert.Equal("man:202612230300", Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch)).RunId);
    }

    // ═════════════════════════ Đóng tay (TC-59 (b)–(e)) ═════════════════════════

    [Fact]
    public async Task TC59_b_dong_tay_khi_hang_van_so_thu_ba__Failed_co_nguoi_dong_va_nhan_yeu_cau_moi()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(270_000, "VND");
        r.User.Id = NguoiDuyet;

        var dto = await r.DongTay(a.Id, LyDoDong);

        Assert.Equal((CodAdjustmentStatus.Failed, (Guid?)NguoiDuyet, (DateTime?)T0), (dto.Status, dto.ClosedBy, dto.ClosedAtUtc));
        Assert.Equal(LyDoDong, dto.FailureReason);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Single(r.Eto<CodAdjustmentFailedEto>());
        Assert.Null(Assert.Single(Lech(r, ShipmentDiscrepancyKind.AmountMismatch)).ResolvedAtUtc);
        Assert.Equal(["doc"], r.Client.LoiGoi);
        Assert.Equal($"CodAdjustment {a.Id}: Unknown->Failed (closed); by {NguoiDuyet:N}.", Assert.Single(r.Audit.Log.Comments));

        r.User.Id = NguoiYeuCau;
        Assert.Equal(2, (await r.YeuCau(320_000m, "k-2")).AttemptNo);
    }

    [Fact]
    public async Task TC59_c_doi_soat_trong_loi_goi_ket_luan_duoc__Confirmed_khong_dong_tay()
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");

        var dto = await r.DongTay(a.Id, LyDoDong);

        Assert.Equal((CodAdjustmentStatus.Confirmed, (Guid?)null), (dto.Status, dto.ClosedBy));
        Assert.Equal(350_000m, r.VanDon.CodAmount);
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
        Assert.Single(r.Audit.Log.Comments);
    }

    [Fact]
    public async Task TC59_d_sai_trang_thai_0302__ly_do_ngan_0312__dong_lap_0302__khoa_ban__0_loi_goi_hang()
    {
        var cho = new Rig();
        var dangCho = await cho.YeuCau(350_000m); // OtpSent
        await cho.NemKhongDauVet(Ma0302, () => cho.DongTay(dangCho.Id, LyDoDong));

        var (r, a) = await ChoDoiSoatAsync();
        await NemMa(Ma0312, () => r.DongTay(a.Id, "abc"));
        await NemMa(Ma0312, () => r.DongTay(a.Id, null));
        r.Lock.Busy.Add($"shipping:cod-adjust:host:{r.VanDon.Id}");
        await NemMa(MaKhoaBan, () => r.DongTay(a.Id, LyDoDong));
        Assert.Empty(r.Client.LoiGoi);
        Assert.Equal(CodAdjustmentStatus.Unknown, a.Status);

        r.Lock.Busy.Clear();
        r.Client.DocLai = CodProviderSnapshot.Read(270_000, "VND");
        await r.DongTay(a.Id, LyDoDong);
        r.Client.LoiGoi.Clear();
        await NemMa(Ma0302, () => r.DongTay(a.Id, LyDoDong));
        Assert.Empty(r.Client.LoiGoi);
        Assert.Single(r.Eto<CodAdjustmentFailedEto>());
    }

    [Fact]
    public async Task TC59_e_so_va_dat_lech_roi_dong_tay__Failed_CodAmount_giu_nguyen()
    {
        var (r, a) = await ChoDoiSoatAsync();
        Dat(r.VanDon, nameof(Shipment.CodAmount), 260_000m);
        SoLechGiaLapRollback(r, a);
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");

        var dto = await r.DongTay(a.Id, LyDoDong);

        Assert.Equal(CodAdjustmentStatus.Failed, dto.Status);
        Assert.Equal(260_000m, r.VanDon.CodAmount);
    }

    // ═════════════════════════ Job yêu cầu treo (TC-10 nhánh job, TC-32) ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC10_job_dong_OTP_qua_han__OtpExpired_0_loi_goi_0_dong_lech(bool daNhapSai)
    {
        var r = new Rig();
        var dto = await r.YeuCau(350_000m);
        if (daNhapSai)
        {
            r.Client.KetQuaDoi = new CodProviderChangeResult(CodProviderOutcome.OtpInvalid);
            await NemMa(Ma0303Job, () => r.Sut.VerifyAsync(dto.Id, "000000"));
        }

        var a = r.Adjustments.TatCa.Single();
        var loiGoi = r.Client.LoiGoi.Count;

        r.Clock.Utc = T0.AddSeconds(300); // đúng hạn còn hiệu lực
        await r.JobTreo.ChayAsync();
        Assert.NotEqual(CodAdjustmentStatus.OtpExpired, a.Status);

        r.Clock.Utc = T0.AddSeconds(301);
        Assert.Equal(0, await r.JobTreo.ChayAsync());

        Assert.Equal(CodAdjustmentStatus.OtpExpired, a.Status);
        Assert.Single(r.Eto<CodAdjustmentFailedEto>());
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.Equal(loiGoi, r.Client.LoiGoi.Count);
        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("reason", "otp_expired")));

        await NemMa(Ma0303Job, () => r.Sut.VerifyAsync(dto.Id, "123456"));
        Assert.Equal(loiGoi, r.Client.LoiGoi.Count);
    }

    private static ShipmentCodAdjustment ThemTreo(Rig r, DateTime luc, bool choDuyet = false, DateTime? duyetLuc = null, Guid? tenant = null)
    {
        var s = r.ThemVanDon(300_000m, maHang: "TRK-" + Guid.NewGuid().ToString("N")[..8]);
        Dat(s, nameof(Shipment.TenantId), tenant);
        var a = new ShipmentCodAdjustment(Guid.NewGuid(), tenant, s.Id, 1, 300_000m, 350_000m, "VND", LyDo, requiresApproval: choDuyet || duyetLuc is not null, requiresOtp: false,
            $"CodAdjust:treo:{Guid.NewGuid()}", new string('a', 64), NguoiYeuCau, luc);
        if (duyetLuc is { } d)
            a.Approve(NguoiDuyet, d);
        r.Adjustments.Them(a);
        return a;
    }

    /// <summary>TC-32: <c>Requested</c> quá hạn ⇒ <c>Unknown</c> + lệch; tính từ lúc DUYỆT; <c>PendingApproval</c> lâu bao nhiêu cũng giữ.</summary>
    [Fact]
    public async Task TC32_a_c_Requested_treo_Unknown__PendingApproval_va_moi_duyet_giu_nguyen()
    {
        var r = new Rig();
        var treo = ThemTreo(r, T0.AddMinutes(-16));
        var chuaToiHan = ThemTreo(r, T0.AddMinutes(-15));
        var choDuyet = ThemTreo(r, T0.AddDays(-30), choDuyet: true);
        var moiDuyet = ThemTreo(r, T0.AddDays(-3), duyetLuc: T0.AddMinutes(-5));

        await r.JobTreo.ChayAsync();

        Assert.Equal(
            (CodAdjustmentStatus.Unknown, CodAdjustmentStatus.Requested, CodAdjustmentStatus.PendingApproval, CodAdjustmentStatus.Requested),
            (treo.Status, chuaToiHan.Status, choDuyet.Status, moiDuyet.Status));
        Assert.Equal(Ma0309, treo.FailureCode);
        var lech = Assert.Single(r.Discrepancies.TatCa);
        Assert.Equal((ShipmentDiscrepancyKind.CodAdjustUnknown, $"adj:{treo.Id:N}", treo.ShipmentId), (lech.Kind, lech.RunId, lech.ShipmentId));
        Assert.Single(r.Eto<ShipmentDiscrepancyFoundEto>());
        Assert.Empty(r.Client.LoiGoi);
        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("reason", "unknown")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Job_treo_khoa_ban__bo_qua(bool khoaTenant)
    {
        var r = new Rig();
        var a = ThemTreo(r, T0.AddMinutes(-16));
        r.Lock.Busy.Add(khoaTenant ? "shipping:cod-adjust-retry:host" : $"shipping:cod-adjust:host:{a.ShipmentId}");

        Assert.Equal(0, await r.JobTreo.ChayAsync());

        Assert.Equal(CodAdjustmentStatus.Requested, a.Status);
        Assert.Equal(khoaTenant ? 1 : 0, r.Metric.Sum(eCommerceMetricNames.LockSkippedTotal, ("module", "shipping")));
        Assert.All(r.Lock.Asked, k => Assert.Equal(TimeSpan.Zero, k.Timeout));
    }

    private sealed class GuardTheoTenant(IIdempotencyGuard trong, ICurrentTenant tenant) : IIdempotencyGuard
    {
        public List<(string Key, Guid? Tenant)> Nhan { get; } = [];

        public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            Nhan.Add((key.ToString(), tenant.Id));
            return trong.ThucThiAsync(key, payloadJson, xuLy, cancellationToken);
        }
    }

    /// <summary>§5.5 "Guard trong hai job": guard chạy ở host với khoá mang tenant; phần ghi chạy trong tenant.</summary>
    [Fact]
    public async Task Hai_job_tenant_khac_host__guard_o_host_khoa_mang_tenant__ghi_trong_tenant()
    {
        var tenant = Guid.NewGuid();
        var r = new Rig();
        var guard = new GuardTheoTenant(r.Guard, r.Tenant);
        r.Guard = guard;
        var a = ThemTreo(r, T0.AddMinutes(-16), tenant: tenant);
        var luc = new List<Guid?>();
        r.AdjustmentsMoc.TruocSua = _ => luc.Add(r.Tenant.Id);

        await r.JobTreo.ChayAsync();

        Assert.Equal((CodAdjustmentStatus.Unknown, tenant), (a.Status, r.Discrepancies.TatCa.Single().TenantId!.Value));
        Assert.Equal([(Guid?)tenant], luc);
        Assert.Equal(($"CodAdjustRetry:{tenant}:{a.Id}:202612230300", (Guid?)null), Assert.Single(guard.Nhan));
        Assert.Contains(r.Lock.Asked, k => k.Name == $"shipping:cod-adjust-retry:{tenant}");

        guard.Nhan.Clear();
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
        await r.JobDoiSoat.ChayAsync();

        Assert.Contains(($"CodReconcile:{tenant}:{Rig.Hang}:202612230300", (Guid?)null), guard.Nhan);
        Assert.All(guard.Nhan, g => Assert.Null(g.Tenant));
        Assert.Contains(r.Lock.Asked, k => k.Name == $"shipping:cod-reconcile:{Rig.Hang}:{tenant}");
        Assert.Null(r.Tenant.Id);
    }

    // ═════════════════════════ Khoá, log, quét bù, gauge ═════════════════════════

    /// <summary>TC-22.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC22_job_doi_soat_khoa_ban__khong_nem_0_loi_goi(bool khoaNhom)
    {
        var (r, a) = await ChoDoiSoatAsync();
        r.Lock.Busy.Add(khoaNhom ? $"shipping:cod-reconcile:{Rig.Hang}:host" : $"shipping:cod-adjust:host:{r.VanDon.Id}");

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.Empty(r.Client.LoiGoi);
        Assert.Equal(CodAdjustmentStatus.Unknown, a.Status);
        Assert.Equal(khoaNhom ? 1 : 0, r.Metric.Sum(eCommerceMetricNames.LockSkippedTotal, ("module", "shipping")));
    }

    /// <summary>TC-54 (phần unit): nhịp rỗng &lt; 10 dòng log, 0 dòng <c>Information</c>.</summary>
    [Fact]
    public async Task TC54_nhip_rong__khong_ngap_log_va_gauge_0()
    {
        var r = new Rig();
        r.Shipments.TatCa.ToList().ForEach(s => Dat(s, nameof(Shipment.ProviderTrackingCode), null));

        Assert.Equal(0, await r.JobDoiSoat.ChayAsync());

        Assert.True(r.LogJob.Entries.Count < 10);
        Assert.Empty(r.LogJob.At(LogLevel.Information));
        Assert.Equal(0, DocGaugeChuaThu(r));
    }

    /// <summary>TC-60 (f): vận đơn thiếu dòng được bù; huỷ ⇒ <c>Cancelled</c>; chưa có mã hãng ⇒ không; kỳ sau 0 dòng mới. Gauge = tổng <c>Pending</c>.</summary>
    [Fact]
    public async Task TC60_f_quet_bu_dong_thieu__va_gauge_chua_thu()
    {
        var r = new Rig();
        var huy = r.ThemVanDon(100_000m, maHang: "TRK-HUY", status: ShipmentStatus.Cancelled);
        r.ThemVanDon(70_000m, maHang: null, status: ShipmentStatus.Draft);
        var giao = r.ThemVanDon(50_000m, maHang: "TRK-GIAO", status: ShipmentStatus.Delivered);

        await r.JobDoiSoat.ChayAsync();

        Assert.Equal(
            new[] { (r.VanDon.Id, 300_000m, ShipmentCodRecordStatus.Pending), (huy.Id, 100_000m, ShipmentCodRecordStatus.Cancelled), (giao.Id, 50_000m, ShipmentCodRecordStatus.Pending) }.OrderBy(x => x.Item1),
            r.CodRecords.TatCa.Select(d => (d.ShipmentId, d.Amount, d.Status)).OrderBy(x => x.ShipmentId));
        Assert.Equal(350_000, DocGaugeChuaThu(r));

        r.Clock.Utc = T0.AddMinutes(15);
        await r.JobDoiSoat.ChayAsync();
        Assert.Equal(3, r.CodRecords.SoLanChen);
    }

    /// <summary>TC-63 (e): sự kiện "đã giao" mất ⇒ job chuyển <c>Collected</c> trong 1 nhịp, đúng 1 ETO; handler tới muộn không phát lần hai.</summary>
    [Fact]
    public async Task TC63_e_quet_bu_dong_da_khop__Collected_1_ETO_1_lan_metric()
    {
        var r = new Rig();
        var dong = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        var khop = T0.AddHours(-2);
        Assert.False(dong.GhiNhanDongDoiSoatKhop(Guid.NewGuid(), khop, 300_000, 300_000, "VND", r.VanDon));
        r.CodRecords.Them(dong);
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        Dat(r.VanDon, nameof(Shipment.ConfirmedAtUtc), T0.AddHours(-1));

        await r.JobDoiSoat.ChayAsync();
        r.Clock.Utc = T0.AddMinutes(15);
        await r.JobDoiSoat.ChayAsync();
        await r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon));

        Assert.Equal((ShipmentCodRecordStatus.Collected, (DateTime?)khop), (dong.Status, dong.CollectedAtUtc));
        Assert.Single(r.Eto<CodCollectedEto>());
        Assert.Equal(300_000, r.Metric.Sum(eCommerceMetricNames.ShippingCodCollectedAmountTotal, ("provider", Rig.Hang)));
        Assert.Equal(300_000, r.Metric.SumAll(eCommerceMetricNames.ShippingCodCollectedAmountTotal));
    }

    [Fact]
    public async Task Handler_Delivered_phat_metric_da_thu()
    {
        var r = new Rig();
        var dong = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        dong.GhiNhanDongDoiSoatKhop(Guid.NewGuid(), T0, 300_000, 300_000, "VND", r.VanDon);
        r.CodRecords.Them(dong);
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        Dat(r.VanDon, nameof(Shipment.ConfirmedAtUtc), T0);

        await r.HandlerDaGiao.HandleEventAsync(EtoDaGiao(r.VanDon));

        Assert.Equal(300_000, r.Metric.Sum(eCommerceMetricNames.ShippingCodCollectedAmountTotal, ("provider", Rig.Hang)));
    }

    [Theory]
    [InlineData(ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returned)]
    public async Task Quet_bu_van_don_huy_hoan__dong_Pending_sang_Cancelled(ShipmentStatus trangThai)
    {
        var r = new Rig();
        var dong = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        r.CodRecords.Them(dong);
        Dat(r.VanDon, nameof(Shipment.Status), trangThai);

        await r.JobDoiSoat.ChayAsync();

        Assert.Equal(ShipmentCodRecordStatus.Cancelled, dong.Status);
        Assert.Equal(0, DocGaugeChuaThu(r));
    }

    /// <summary>Nợ P3: lỗi ném ra SAU khi yêu cầu đã <c>Confirmed</c> ⇒ ném lại lỗi gốc, không ghi <c>Unknown</c>, không log "cần đối soát tay".</summary>
    [Fact]
    public async Task Ghi_ket_qua_loi_sau_khi_da_co_ket_qua__nem_loi_goc_khong_bao_doi_soat_tay()
    {
        var r = new Rig(otp: false);
        r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));
        r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
        // Repo giả không rollback: entity đã Confirmed rồi mới ném — giống commit đã xong mà lỗi vẫn bật ra.
        r.AdjustmentsMoc.TruocSua = a =>
        {
            if (a.Status == CodAdjustmentStatus.Confirmed)
                throw new TimeoutException("commit");
        };

        await Assert.ThrowsAsync<TimeoutException>(() => r.YeuCau(350_000m));

        Assert.Equal(CodAdjustmentStatus.Confirmed, r.Adjustments.TatCa.Single().Status);
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.DoesNotContain(r.LogStep.Lines, l => l.Contains("cần đối soát tay", StringComparison.Ordinal));
        Assert.Single(r.LogStep.Lines, l => l.Contains("đã có kết quả do lần ghi khác", StringComparison.Ordinal));
        Assert.Equal(["doi", "doc"], r.Client.LoiGoi);
    }

    [Fact]
    public void KindLabel_co_nhan_cho_2_loai_lech_COD()
    {
        Assert.Equal("cod_adjust_not_applied", eCommerce.ShippingHub.Webhooks.ShippingWebhookTelemetry.KindLabel(ShipmentDiscrepancyKind.CodAdjustNotApplied));
        Assert.Equal("cod_adjust_unknown", eCommerce.ShippingHub.Webhooks.ShippingWebhookTelemetry.KindLabel(ShipmentDiscrepancyKind.CodAdjustUnknown));
    }
}

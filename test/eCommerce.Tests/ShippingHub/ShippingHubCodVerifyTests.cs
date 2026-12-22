using System.Collections;
using System.Reflection;
using System.Text.Json;
using eCommerce.Kernel.Locking;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Data;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` lát `W28-2c` — xác thực OTP (<see cref="ShipmentCodAdjuster.VerifyAsync"/>), che OTP, 6 metric đổi COD. Dùng chung <c>Rig</c> của <see cref="ShippingHubCodAdjusterTests"/>.
/// </summary>
public partial class ShippingHubCodAdjusterTests
{
    private const string Ma0303 = "eCommerce:Shipping:0303";
    private const string Ma0306 = "eCommerce:Shipping:0306";
    private const string Otp = "739154";

    /// <summary>Ghi lại khoá + nội dung đưa vào guard thật.</summary>
    private sealed class GuardGhi(IIdempotencyGuard trong) : IIdempotencyGuard
    {
        public List<string> Nhan { get; } = [];

        public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            Nhan.Add($"{key} {payloadJson}");
            return trong.ThucThiAsync(key, payloadJson, xuLy, cancellationToken);
        }
    }

    /// <summary>Rig đã có một yêu cầu `OtpSent` 300.000 → 350.000; hãng đọc lại ra số mới.</summary>
    private static async Task<(Rig R, ShipmentCodAdjustment A, GuardGhi Guard)> ChoOtpAsync(long docLai = 350_000)
    {
        var r = new Rig();
        var guard = new GuardGhi(r.Guard);
        r.Guard = guard;
        r.Client.DocLai = CodProviderSnapshot.Read(docLai, "VND");
        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(350_000m)).Status);
        return (r, r.Adjustments.TatCa.Single(), guard);
    }

    private static void HangTra(Rig r, CodProviderOutcome outcome, string? thongDiep = null) => r.Client.KetQuaDoi = new CodProviderChangeResult(outcome, thongDiep);

    private static async Task<BusinessException> NemMa(string ma, Func<Task> viec)
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(viec);
        Assert.Equal(ma, ex.Code);
        return ex;
    }

    private static int SoLanDoi(Rig r) => r.Client.LoiGoi.Count(x => x == "doi-co-otp");

    // ═════════════════════════ Đường thuận ═════════════════════════

    [Fact]
    public async Task TC01_luong_OTP_hai_buoc__verify_doi_roi_doc_lai_moi_Confirmed()
    {
        var (r, a, guard) = await ChoOtpAsync();
        r.CodRecords.Them(new ShipmentCodRecord(Guid.NewGuid(), r.VanDon));

        var dto = await r.Sut.VerifyAsync(a.Id, $"  {Otp} ");

        Assert.Equal((CodAdjustmentStatus.Confirmed, (DateTime?)T0, 0), (dto.Status, dto.ConfirmedAtUtc, dto.OtpAttemptCount));
        Assert.Equal(["otp", "doi-co-otp", "doc"], r.Client.LoiGoi);
        Assert.Equal([Otp], r.Client.OtpDaNhan); // đã cắt khoảng trắng khi dán
        Assert.Equal((350_000m, (DateTime?)T0), (r.VanDon.CodAmount, r.VanDon.CodLastConfirmedAtUtc));
        Assert.Equal(350_000m, r.CodRecords.TatCa.Single().Amount);
        Assert.Equal((a.Id, 0), (r.Eto<CodAdjustmentConfirmedEto>().Single().AggregateId, r.Eto<CodAdjustmentConfirmedEto>().Single().OtpAttemptCount));
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.Equal((1L, 0L), (r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal, ("provider", Rig.Hang)), r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustFailedTotal)));
        Assert.StartsWith($"CodAdjustVerify:{a.Id}:0 ", guard.Nhan[^1], StringComparison.Ordinal);
        Assert.Equal($"shipping:cod-adjust:host:{r.VanDon.Id}", r.Lock.Asked[2].Name); // [0][1] là khoá của lần yêu cầu; khoá vận đơn đứng trước khoá guard
        Assert.Equal(r.Lock.Asked.Count, r.Lock.Released);
        Assert.All(r.Uow.RequiresNew, Assert.True);
    }

    /// <summary>TC-53: mọi dòng log của luồng yêu cầu → OTP sai → xác nhận đều có CorrelationId của yêu cầu.</summary>
    [Fact]
    public async Task TC53_moi_dong_log_cua_luong_co_CorrelationId()
    {
        var (r, a, _) = await ChoOtpAsync();
        HangTra(r, CodProviderOutcome.OtpInvalid);
        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, "000000"));
        HangTra(r, CodProviderOutcome.Success);
        await r.Sut.VerifyAsync(a.Id, Otp);

        var dong = r.Log.Lines.Concat(r.LogStep.Lines).ToList();
        Assert.True(dong.Count >= 4, string.Join("\n", dong)); // đã ghi yêu cầu · đã gửi OTP · OTP sai · đã xác nhận
        Assert.All(dong, l => Assert.Contains("CorrelationId=corr-qa", l, StringComparison.Ordinal));
    }

    /// <summary>TC-53, hai nhánh đóng còn lại (hết hạn, không biết kết quả): log vẫn mang CorrelationId.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC53_log_nhanh_het_han_va_khong_xac_dinh_co_CorrelationId(bool hetHan)
    {
        var (r, a, _) = await ChoOtpAsync();
        var truoc = (r.Log.Lines.Count, r.LogStep.Lines.Count);
        if (hetHan)
            r.Clock.Utc = T0.AddSeconds(301);
        else
            HangTra(r, CodProviderOutcome.Unknown);

        await NemMa(hetHan ? Ma0303 : Ma0309, () => r.Sut.VerifyAsync(a.Id, Otp));

        var moi = r.Log.Lines.Skip(truoc.Item1).Concat(r.LogStep.Lines.Skip(truoc.Item2)).ToList();
        Assert.NotEmpty(moi);
        Assert.All(moi, l => Assert.Contains("CorrelationId=corr-qa", l, StringComparison.Ordinal));
    }

    /// <summary>TC-19 (b): client hãng NÉM (timeout/đứt mạng) giữa lúc đổi kèm OTP ⇒ `Unknown` + `CodAdjustUnknown`, `0309`, đúng 1 lời gọi, giữ chỗ; nhập lại OTP không được gọi hãng lần nữa (BR-11).</summary>
    [Theory]
    [InlineData(typeof(TimeoutException))]
    [InlineData(typeof(HttpRequestException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task TC19_client_nem_o_buoc_verify__Unknown_0309_khong_thu_lai(Type loai)
    {
        var (r, a, _) = await ChoOtpAsync();
        r.Client.Nem = (Exception)Activator.CreateInstance(loai)!;

        await NemMa(Ma0309, () => r.Sut.VerifyAsync(a.Id, Otp));
        r.Client.Nem = null;

        Assert.Equal((CodAdjustmentStatus.Unknown, 0), (a.Status, a.OtpAttemptCount));
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
        await NemMa(Ma0302, () => r.Sut.VerifyAsync(a.Id, Otp));
        await NemMa(Ma0313, () => r.YeuCau(350_000m, "k-2"));
        Assert.Equal(["otp", "doi-co-otp"], r.Client.LoiGoi);
    }

    /// <summary>BR-10 ở đường verify: hãng báo thành công nhưng đọc lại hỏng (không đọc được / khác loại tiền / client ném) ⇒ `Unknown`, không ném, `CodAmount` giữ nguyên.</summary>
    [Theory]
    [InlineData("khong-doc-duoc")]
    [InlineData("khac-loai-tien")]
    [InlineData("client-nem")]
    public async Task TC07_verify_doc_lai_hong_thi_Unknown_COD_giu_nguyen(string kieu)
    {
        var (r, a, _) = await ChoOtpAsync();
        r.Client.DocLai = kieu == "khac-loai-tien" ? CodProviderSnapshot.Read(350_000, "USD") : CodProviderSnapshot.Unreadable;
        if (kieu == "client-nem")
        {
            r.Client.DocLai = CodProviderSnapshot.Read(350_000, "VND");
            r.Client.TruocLoiGoi = ten =>
            {
                if (ten == "doc")
                    r.Client.Nem = new TimeoutException();
            };
        }

        Assert.Equal(CodAdjustmentStatus.Unknown, (await r.Sut.VerifyAsync(a.Id, Otp)).Status);

        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustNotApplied, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.Equal(["otp", "doi-co-otp", "doc"], r.Client.LoiGoi);
    }

    /// <summary>Bấm hai lần / gửi lại sau khi đã xác nhận ⇒ trả trạng thái hiện hành, không gọi hãng lần nữa. Bản ghi guard đã mất ⇒ máy trạng thái chặn (`0302`), vẫn 0 lời gọi.</summary>
    [Fact]
    public async Task Gui_lai_sau_Confirmed_thi_tra_ket_qua_cu__mat_ban_ghi_guard_thi_0302()
    {
        var (r, a, _) = await ChoOtpAsync();
        await r.Sut.VerifyAsync(a.Id, Otp);
        var goi = r.Client.LoiGoi.Count;

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.Sut.VerifyAsync(a.Id, Otp)).Status);
        r.Guard = new IdempotencyGuard(new InMemoryIdempotencyStore(), r.Lock, r.Clock);
        await r.NemKhongDauVet(Ma0302, () => r.Sut.VerifyAsync(a.Id, Otp));

        Assert.Equal(goi, r.Client.LoiGoi.Count);
        Assert.Single(r.Eto<CodAdjustmentConfirmedEto>());
    }

    [Fact]
    public async Task TC07_hang_bao_thanh_cong_ma_doc_lai_ra_so_cu_thi_Unknown_khong_nem_COD_giu_nguyen()
    {
        var (r, a, _) = await ChoOtpAsync(docLai: 300_000);

        var dto = await r.Sut.VerifyAsync(a.Id, Otp);

        Assert.Equal(CodAdjustmentStatus.Unknown, dto.Status);
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(ShipmentDiscrepancyKind.CodAdjustNotApplied, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Empty(r.Eto<CodAdjustmentConfirmedEto>());
        Assert.Equal(1, SoLanDoi(r));
    }

    /// <summary>Lệch tiền đếm ở cửa ghi lệch chung, một lần cho mỗi lệch mới. E17 (`0314`) cần rollback thật ⇒ `ShippingHubCodHostTests.TC50_E17_verify_*`.</summary>
    [Fact]
    public async Task Dong_so_COD_da_dong_thi_Confirmed_kem_AmountMismatch_va_metric_lech_tien()
    {
        var (r, a, _) = await ChoOtpAsync();
        var dongSo = new ShipmentCodRecord(Guid.NewGuid(), r.VanDon);
        Dat(dongSo, nameof(ShipmentCodRecord.Status), ShipmentCodRecordStatus.Cancelled);
        r.CodRecords.Them(dongSo);

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.Sut.VerifyAsync(a.Id, Otp)).Status);

        Assert.Equal(300_000m, dongSo.Amount);
        Assert.Equal(ShipmentDiscrepancyKind.AmountMismatch, Assert.Single(r.Discrepancies.TatCa).Kind);
        Assert.Equal((1L, 1L), (r.Metric.Sum(eCommerceMetricNames.ShippingCodAmountMismatchTotal, ("provider", Rig.Hang)), r.Metric.SumAll(eCommerceMetricNames.ShippingCodAmountMismatchTotal)));
        Assert.Equal(1, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal));
    }

    // ═════════════════════════ OTP sai / hết hạn / chạm trần ═════════════════════════

    [Fact]
    public async Task TC03_OTP_sai_thi_0303_OtpFailed__nhap_lai_dung_thi_Confirmed()
    {
        var (r, a, guard) = await ChoOtpAsync();
        HangTra(r, CodProviderOutcome.OtpInvalid, "OTP_NOT_VALID");

        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, "000000"));

        Assert.Equal((CodAdjustmentStatus.OtpFailed, 1, Ma0303), (a.Status, a.OtpAttemptCount, a.FailureCode));
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Empty(r.Eto<CodAdjustmentFailedEto>()); // còn nhập lại được
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.Contains(r.LogStep.Lines, l => l.Contains("OtpAttemptCount=1", StringComparison.Ordinal) && l.Contains("ErrorCode=" + Ma0303, StringComparison.Ordinal));

        HangTra(r, CodProviderOutcome.Success);
        var dto = await r.Sut.VerifyAsync(a.Id, Otp);
        Assert.Equal((CodAdjustmentStatus.Confirmed, 1, (string?)null), (dto.Status, dto.OtpAttemptCount, dto.FailureCode));
        Assert.StartsWith($"CodAdjustVerify:{a.Id}:1 ", guard.Nhan[^1], StringComparison.Ordinal); // lượt mới, khoá mới
        Assert.Equal(1, r.Eto<CodAdjustmentConfirmedEto>().Single().OtpAttemptCount);
    }

    [Fact]
    public async Task TC10_qua_TTL_thi_OtpExpired_0303_0_loi_goi__dung_han_van_con_hieu_luc()
    {
        var (r, a, _) = await ChoOtpAsync();
        r.Clock.Utc = T0.AddSeconds(301);

        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, Otp));
        Assert.Equal(CodAdjustmentStatus.OtpExpired, a.Status);
        Assert.Equal(Ma0303, Assert.Single(r.Eto<CodAdjustmentFailedEto>()).FailureCode);
        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, Otp)); // đã đóng ⇒ vẫn 0303, không 0302, không ETO thứ hai

        Assert.Equal(["otp"], r.Client.LoiGoi); // 0 lời gọi đổi, 0 lần xin OTP mới
        Assert.Single(r.Eto<CodAdjustmentFailedEto>());
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.Single(r.Adjustments.TatCa);
        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("reason", "otp_expired")));

        var (r2, a2, _) = await ChoOtpAsync();
        r2.Clock.Utc = T0.AddSeconds(300);
        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r2.Sut.VerifyAsync(a2.Id, Otp)).Status);
    }

    [Fact]
    public async Task TC11_sai_5_lan_thi_lan_5_ra_0306_OtpExpired__lan_6_ra_0303_khong_goi_hang()
    {
        var (r, a, _) = await ChoOtpAsync();
        HangTra(r, CodProviderOutcome.OtpInvalid, "OTP_NOT_VALID");

        for (var lan = 1; lan <= 4; lan++)
        {
            await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, "000000"));
            Assert.Equal((CodAdjustmentStatus.OtpFailed, lan), (a.Status, a.OtpAttemptCount));
        }

        await NemMa(Ma0306, () => r.Sut.VerifyAsync(a.Id, "000000"));
        Assert.Equal((CodAdjustmentStatus.OtpExpired, 5), (a.Status, a.OtpAttemptCount));
        Assert.Equal(Ma0306, Assert.Single(r.Eto<CodAdjustmentFailedEto>()).FailureCode);

        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, Otp));
        Assert.Equal((CodAdjustmentStatus.OtpExpired, 5), (a.Status, SoLanDoi(r)));
        Assert.Equal(5, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("provider", Rig.Hang), ("reason", "otp_invalid")));

        HangTra(r, CodProviderOutcome.Success);
        Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(350_000m, "k-2")).Status); // đã giải phóng chỗ
    }

    /// <summary>§3.2 #8: trần bị hạ khi yêu cầu đang `OtpFailed` ⇒ đóng như hết hạn, 0 lời gọi hãng.</summary>
    [Fact]
    public async Task Ha_tran_OTP_khi_dang_OtpFailed_thi_dong_0303()
    {
        var (r, a, _) = await ChoOtpAsync();
        HangTra(r, CodProviderOutcome.OtpInvalid);
        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, "000000"));
        r.Setting.GiaTri[ShippingHubSettingNames.CodOtpMaxAttempts] = "1";

        await NemMa(Ma0303, () => r.Sut.VerifyAsync(a.Id, Otp));

        Assert.Equal((CodAdjustmentStatus.OtpExpired, 1), (a.Status, SoLanDoi(r)));
    }

    // ═════════════════════════ Kết cục khác của hãng ═════════════════════════

    [Theory]
    [InlineData(CodProviderOutcome.PermissionDenied, Ma0302, CodAdjustmentStatus.Failed, "permission_denied")]
    [InlineData(CodProviderOutcome.StatusNotAllowed, Ma0302, CodAdjustmentStatus.Failed, "status_not_allowed")]
    [InlineData(CodProviderOutcome.AmountInvalid, Ma0308, CodAdjustmentStatus.Failed, "amount_invalid")]
    [InlineData(CodProviderOutcome.NotFound, Ma0301, CodAdjustmentStatus.Failed, "not_found")]
    [InlineData(CodProviderOutcome.Unknown, Ma0309, CodAdjustmentStatus.Unknown, "unknown")]
    [InlineData(CodProviderOutcome.QuotaExceeded, Ma0311, CodAdjustmentStatus.Unknown, "unknown")]
    public async Task TC19_TC47_TC61_ket_cuc_hang_o_buoc_verify__1_loi_goi__ghi_roi_nem(CodProviderOutcome outcome, string ma, CodAdjustmentStatus mong, string nhan)
    {
        var (r, a, _) = await ChoOtpAsync();
        HangTra(r, outcome, "loi hang");

        await NemMa(ma, () => r.Sut.VerifyAsync(a.Id, Otp));

        Assert.Equal((mong, ma, "loi hang"), (a.Status, a.FailureCode, a.FailureReason));
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Equal(["otp", "doi-co-otp"], r.Client.LoiGoi);
        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("provider", Rig.Hang), ("reason", nhan)));
        Assert.Equal(1, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustFailedTotal));

        if (mong == CodAdjustmentStatus.Failed)
        {
            Assert.Equal(ma, Assert.Single(r.Eto<CodAdjustmentFailedEto>()).FailureCode);
            Assert.Empty(r.Discrepancies.TatCa);
            Assert.Equal(CodAdjustmentStatus.OtpSent, (await r.YeuCau(350_000m, "k-2")).Status);
        }
        else
        {
            Assert.Equal(ShipmentDiscrepancyKind.CodAdjustUnknown, Assert.Single(r.Discrepancies.TatCa).Kind);
            Assert.Empty(r.Eto<CodAdjustmentFailedEto>());
            await NemMa(Ma0313, () => r.YeuCau(350_000m, "k-2")); // còn giữ chỗ
        }

        await NemMa(Ma0302, () => r.Sut.VerifyAsync(a.Id, Otp)); // không thử lại mù
        Assert.Equal(1, SoLanDoi(r));
    }

    // ═════════════════════════ Chặn trước lời gọi hãng ═════════════════════════

    [Fact]
    public async Task D119_van_don_da_giao_trong_luc_cho_OTP_thi_0302_0_loi_goi()
    {
        var (r, a, _) = await ChoOtpAsync();
        Dat(r.VanDon, nameof(Shipment.Status), ShipmentStatus.Delivered);
        await r.NemKhongDauVet(Ma0302, () => r.Sut.VerifyAsync(a.Id, Otp));
        Assert.Equal(CodAdjustmentStatus.OtpSent, a.Status);
    }

    [Fact]
    public async Task Yeu_cau_dang_cho_duyet_thi_verify_ra_0302()
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        await r.NemKhongDauVet(Ma0302, () => r.Sut.VerifyAsync(dto.Id, Otp));

        await r.Sut.RejectAsync(dto.Id, "Khach da doi y roi");
        await r.NemKhongDauVet(Ma0302, () => r.Sut.VerifyAsync(dto.Id, Otp));
    }

    [Fact]
    public async Task Cau_hinh_hang_thieu_hoac_doi_thi_0101_0_loi_goi()
    {
        var (r, a, _) = await ChoOtpAsync();
        r.Cod.Enabled = false;
        await r.NemKhongDauVet(Ma0101, () => r.Sut.VerifyAsync(a.Id, Otp));

        r.Cod.Enabled = true;
        r.Cod.RequiresOtpToChangeCod = false;
        r.Client.RequiresOtpToChangeCod = false;
        await r.NemKhongDauVet(Ma0101, () => r.Sut.VerifyAsync(a.Id, Otp));
        Assert.Equal(CodAdjustmentStatus.OtpSent, a.Status);
    }

    [Fact]
    public async Task Khoa_ban_thi_Lock_0001__guard_dang_xu_ly_thi_0002__xmin_thi_0309__deu_0_loi_goi()
    {
        var (r, a, _) = await ChoOtpAsync();
        r.Lock.Busy.Add($"shipping:cod-adjust:host:{r.VanDon.Id}");
        await r.NemKhongDauVet(LockErrorCodes.KhongGianhDuocKhoa, () => r.Sut.VerifyAsync(a.Id, Otp));
        r.Lock.Busy.Clear();

        r.AdjustmentsMoc.TruocSua = _ => throw new AbpDbConcurrencyException("xmin");
        await r.NemKhongDauVet(Ma0309, () => r.Sut.VerifyAsync(a.Id, Otp));
        r.AdjustmentsMoc.TruocSua = null;

        r.Guard = new ShpGuardQa { Outcome = new IdempotencyOutcome(IdempotencyOutcomeKind.DangXuLy, ErrorCode: "eCommerce:Messaging:0002") };
        await r.NemKhongDauVet("eCommerce:Messaging:0002", () => r.Sut.VerifyAsync(a.Id, Otp));
    }

    /// <summary>Luồng khác đã ghi kết quả trong lúc ta gọi hãng ⇒ không ghi đè, ra `0309` (tải lại yêu cầu), không phải `0302`.</summary>
    [Theory]
    [InlineData(CodProviderOutcome.Success)]
    [InlineData(CodProviderOutcome.OtpInvalid)]
    [InlineData(CodProviderOutcome.PermissionDenied)]
    [InlineData(CodProviderOutcome.Unknown)]
    public async Task TC17_dong_da_bi_luong_khac_ghi_trong_luc_goi_hang_thi_0309_khong_ghi_de(CodProviderOutcome outcome)
    {
        var (r, a, _) = await ChoOtpAsync();
        HangTra(r, outcome);
        r.Client.TruocLoiGoi = ten =>
        {
            if (ten == "doi-co-otp")
                a.Fail("ma-cua-luong-kia", null);
        };

        var ex = await NemMa(Ma0309, () => r.Sut.VerifyAsync(a.Id, Otp));

        Assert.Equal("ConcurrencyConflict", ex.Data["reason"]);
        Assert.Equal((CodAdjustmentStatus.Failed, "ma-cua-luong-kia", 0), (a.Status, a.FailureCode, a.OtpAttemptCount));
        Assert.Equal(300_000m, r.VanDon.CodAmount);
        Assert.Empty(r.Discrepancies.TatCa);
        Assert.Equal(0, r.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustFailedTotal));
    }

    // ═════════════════════════ OTP không rò (TC-05, BR-04) ═════════════════════════

    /// <summary>Hãng lặp lại OTP trong thông điệp (văn bản tự do, JSON số/chuỗi) hoặc client ném ngoại lệ chứa OTP ⇒ 0 OTP ở log, dòng DB, lệch, ETO, DTO, khoá/nội dung/bản ghi chống trùng, tên khoá, nhãn metric, ngoại lệ ném ra.</summary>
    [Theory]
    [InlineData(CodProviderOutcome.OtpInvalid, false)]
    [InlineData(CodProviderOutcome.PermissionDenied, false)]
    [InlineData(CodProviderOutcome.Unknown, false)]
    [InlineData(CodProviderOutcome.QuotaExceeded, false)]
    [InlineData(CodProviderOutcome.Success, false)]
    [InlineData(CodProviderOutcome.Success, true)]
    public async Task TC05_OTP_khong_ro_ra_dau_ca(CodProviderOutcome outcome, bool clientNem)
    {
        var (r, a, guard) = await ChoOtpAsync(docLai: 300_000);
        HangTra(r, outcome, $$"""ma {{Otp}} khong dung; {"otp":{{Otp}},"code":"{{Otp}}"}""");
        if (clientNem)
            r.Client.Nem = new HttpRequestException($"POST https://hang.invalid/doi?otp={Otp}", new InvalidOperationException($"body otp={Otp}"));

        var ex = await Record.ExceptionAsync(() => r.Sut.VerifyAsync(a.Id, Otp));

        Assert.Equal([Otp], r.Client.OtpDaNhan); // đối chứng dương: OTP có thật trên đường đi
        var noi = new List<string>();
        noi.AddRange(r.Log.Lines);
        noi.AddRange(r.LogStep.Lines);
        noi.AddRange(guard.Nhan);
        noi.AddRange(r.Lock.Asked.Select(k => k.Name));
        noi.AddRange(r.Adjustments.TatCa.Select(x => JsonSerializer.Serialize(x)));
        noi.AddRange(r.Discrepancies.TatCa.Select(x => JsonSerializer.Serialize(x)));
        noi.AddRange(r.Bus.Published.Select(p => JsonSerializer.Serialize(p.Data, p.Type)));
        noi.AddRange(r.Metric.Points.SelectMany(p => p.Tags.Values).Select(v => v ?? ""));
        noi.Add(JsonSerializer.Serialize(CodAdjustmentMapper.ToDto(a)));
        if (ex is not null)
            noi.Add(ex + string.Join("|", ex.Data.Cast<DictionaryEntry>().Select(d => $"{d.Key}={d.Value}")));

        Assert.True(noi.Count > 10);
        Assert.All(noi, s => Assert.DoesNotContain(Otp, s, StringComparison.Ordinal));
        if (outcome != CodProviderOutcome.Success)
            Assert.StartsWith("ma *** khong dung", a.FailureReason, StringComparison.Ordinal); // vẫn giữ phần hữu ích của thông điệp
    }

    /// <summary>Thiếu `[DisableAuditing]` ⇒ OTP vào `AbpAuditLogActions.Parameters`; `record` ⇒ `ToString()` in OTP. DTO ra, ETO, entity: không có trường OTP nào mang giá trị.</summary>
    [Fact]
    public void TC05_OTP_chi_co_o_DTO_vao_va_mang_DisableAuditing()
    {
        Assert.NotNull(typeof(VerifyCodAdjustmentDto).GetProperty(nameof(VerifyCodAdjustmentDto.Otp))!.GetCustomAttribute<DisableAuditingAttribute>());
        Assert.DoesNotContain(Otp, new VerifyCodAdjustmentDto { Otp = Otp }.ToString()!, StringComparison.Ordinal);

        var coOtp = new[] { typeof(VerifyCodAdjustmentDto).Assembly, typeof(ShipmentCodAdjustment).Assembly }
            .SelectMany(x => x.GetTypes())
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(p => p.PropertyType == typeof(string) && p.Name.Contains("otp", StringComparison.OrdinalIgnoreCase))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}");
        Assert.Equal(["VerifyCodAdjustmentDto.Otp"], coOtp);
    }

    // ═════════════════════════ Metric (TC-28, BR-20) ═════════════════════════

    private static readonly string[] SauMetricCod =
    [
        "shipping_cod_adjust_requested_total", "shipping_cod_adjust_confirmed_total", "shipping_cod_adjust_failed_total",
        "shipping_cod_amount_mismatch_total", "shipping_cod_collected_amount_total", "shipping_cod_pending_amount",
    ];

    [Fact]
    public void TC28_6_metric_dung_ten_SRS_13__2_metric_con_no_diem_phat_W28_2d()
    {
        Assert.Equal(SauMetricCod, eCommerceMetricNames.All.Where(t => t.StartsWith("shipping_cod_", StringComparison.Ordinal)));
        Assert.Equal(
            ["shipping_cod_collected_amount_total", "shipping_cod_pending_amount"],
            eCommerceMetricNames.ChuaCoNoiPhat.Keys.Where(t => t.StartsWith("shipping_cod_", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        Assert.All([eCommerceMetricTags.Provider, eCommerceMetricTags.Result, eCommerceMetricTags.Reason], n => Assert.Contains(n, eCommerceMetricTags.Allowed));
    }

    /// <summary>Mỗi yêu cầu đã ghi đếm đúng một lần theo nhánh; duyệt không đếm lại, phát lại không đếm, yêu cầu bị chặn không đếm.</summary>
    [Fact]
    public async Task TC28_requested_total_dem_moi_yeu_cau_mot_lan()
    {
        const string ten = eCommerceMetricNames.ShippingCodAdjustRequestedTotal;

        var r = new Rig();
        var cho = await r.YeuCau(0m);
        await r.YeuCau(0m); // phát lại
        await NemMa(Ma0313, () => r.YeuCau(350_000m, "k-2"));
        await r.Duyet(cho.Id);
        Assert.Equal(1, r.Metric.Sum(ten, ("provider", Rig.Hang), ("result", "pending_approval")));
        Assert.Equal(1, r.Metric.SumAll(ten));

        var (r2, _, _) = await ChoOtpAsync();
        Assert.Equal((1L, 1L), (r2.Metric.Sum(ten, ("result", "otp_sent")), r2.Metric.SumAll(ten)));

        var r3 = new Rig(otp: false);
        r3.Client.DocLai = CodProviderSnapshot.Read(250_000, "VND");
        await r3.YeuCau(250_000m);
        Assert.Equal((1L, 1L), (r3.Metric.Sum(ten, ("result", "no_otp")), r3.Metric.SumAll(ten)));
        Assert.Equal(1, r3.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustConfirmedTotal, ("provider", Rig.Hang)));
        Assert.Equal(0, r3.Metric.SumAll(eCommerceMetricNames.ShippingCodAdjustFailedTotal));
    }

    /// <summary>Các nhánh thất bại của bước yêu cầu (lát `2b2`) cũng có điểm phát; chỉ nhãn trong hợp đồng.</summary>
    [Fact]
    public async Task TC28_failed_total_o_buoc_yeu_cau__va_nhan_chi_gom_provider_result_reason()
    {
        var r = new Rig();
        r.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.NotFound, otpSent: false);
        await NemMa(Ma0301, () => r.YeuCau(350_000m));
        r.Client.KetQuaOtp = new CodProviderOtpRequestResult(CodProviderOutcome.Success, otpSent: false);
        await NemMa(Ma0307, () => r.YeuCau(350_000m, "k-2"));

        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("reason", "not_found")));
        Assert.Equal(1, r.Metric.Sum(eCommerceMetricNames.ShippingCodAdjustFailedTotal, ("reason", "unknown")));
        var diem = r.Metric.Points.Where(p => p.Name.StartsWith("shipping_cod_", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(diem);
        Assert.All(diem, p => Assert.Subset(new HashSet<string> { "provider", "result", "reason" }, p.Tags.Keys.ToHashSet()));
    }

    /// <summary>Lỗi ở lớp metric không được làm hỏng lần đổi COD mà hãng đã áp.</summary>
    [Fact]
    public async Task Metric_nem_loi_thi_nghiep_vu_van_xong()
    {
        var (r, a, _) = await ChoOtpAsync();
        var daGoi = 0;
        using var hong = new System.Diagnostics.Metrics.MeterListener();
        hong.InstrumentPublished = (inst, l) =>
        {
            if (ReferenceEquals(inst, r.Metric.Metrics.ShippingCodAdjustConfirmed))
                l.EnableMeasurementEvents(inst);
        };
        hong.SetMeasurementEventCallback<long>((_, _, _, _) =>
        {
            daGoi++;
            throw new InvalidOperationException("sink hong");
        });
        hong.Start();

        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.Sut.VerifyAsync(a.Id, Otp)).Status);

        Assert.Equal(1, daGoi); // đối chứng dương: metric có ném thật
        ShippingCodTelemetry.Confirmed(null, Rig.Hang); // không đăng ký metric ⇒ im lặng
    }
}

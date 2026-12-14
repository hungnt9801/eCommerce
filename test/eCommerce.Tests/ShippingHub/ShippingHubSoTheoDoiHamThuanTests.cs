using System.Reflection;
using eCommerce.Kernel.Money;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2a` lượt 2 (phiên `N248`, vai `qa`) — các <b>hàm thuần / thực thể sổ</b> của nửa Domain: <see cref="ShipmentCodComparer"/> (TC-08, <c>BR-SHP-002-007</c>), <see cref="ShipmentDiscrepancy"/> (TC-50-dạng, <c>BR-013</c>,
/// <c>D-536</c> AQ4, <c>D-544</c> Q4/Q5), <see cref="ShipmentEvent"/> (<c>BR-005</c> append-only — chỉ đổi 5 cột xử lý, chỉ khi <c>Received</c>), <see cref="CarrierStatusMapping"/> (<c>BR-009</c>, TC-52 khung hiệu lực theo ngày UTC),
/// <see cref="ShipmentEventKeys"/> (<c>BR-002</c> khoá ổn định, TC-53 (b)), <see cref="ShippingHubLockKeys"/> (3 khoá mới — <c>SHP-002-arch</c> §3.5) và 10 Setting mới (<c>shp-002</c> §6.3 (b)). Kỳ vọng từ SRS v0.4.8 + <c>D-536</c>/<c>D-541</c>/<c>D-543</c>/<c>D-544</c>.
/// </summary>
public class ShippingHubSoTheoDoiHamThuanTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);
    private static readonly string Hash = new('a', 64);

    // ═════════════════════════ TC-08 — ShipmentCodComparer (BR-007: Money.Equals, dung sai 0, khác loại tiền = lệch) ═════════════════════════

    [Fact]
    public void TC08_BR007_scale_khac_nhau_cung_gia_tri_khop_250000_00_bang_250000()
        => Assert.False(ShipmentCodComparer.IsMismatch(Money.Vnd(250000.00m), Money.Vnd(250000m)));

    [Fact]
    public void TC08_BR007_lech_1_dong_la_lech_dung_sai_0()
    {
        Assert.True(ShipmentCodComparer.IsMismatch(Money.Vnd(250000m), Money.Vnd(249999m)));
        Assert.True(ShipmentCodComparer.IsMismatch(Money.Vnd(250000m), Money.Vnd(250001m)));
        Assert.True(ShipmentCodComparer.IsMismatch(Money.Vnd(250000m), Money.Vnd(250000.0001m)));
    }

    [Fact]
    public void TC08_BR007_khac_loai_tien_la_lech_khong_nem_khong_quy_doi_cung_so_tien()
        => Assert.True(ShipmentCodComparer.IsMismatch(Money.Vnd(250000m), Money.Usd(250000m)));

    [Theory]
    [InlineData("250000.00", "VND", "250000", "VND", false)]
    [InlineData("250000", "VND", "249999", "VND", true)]
    [InlineData("250000", "VND", "250000", "USD", true)]     // D-544 Q5: cùng số khác loại tiền ⇒ lệch
    [InlineData("10", "USD", "10.00", "USD", false)]
    [InlineData("250000", "vnd", "250000", "VND", false)]    // không phân biệt hoa/thường
    [InlineData("250000", "VND", "250000", "EUR", true)]     // loại tiền chưa đăng ký ở Kernel ⇒ lệch (fail-closed)
    [InlineData("250000", "EUR", "250000", "VND", true)]
    [InlineData("250000", "EUR", "250000", "EUR", true)]     // cả hai chưa đăng ký ⇒ vẫn lệch, KHÔNG coi là khớp
    [InlineData("250000", "", "250000", "VND", true)]
    public void TC08_BR007_ban_nhan_cot_tho_so_tien_va_ma_ISO(string ta, string tienTa, string hang, string tienHang, bool kyVongLech)
        => Assert.Equal(kyVongLech, ShipmentCodComparer.IsMismatch(decimal.Parse(ta, System.Globalization.CultureInfo.InvariantCulture), tienTa, decimal.Parse(hang, System.Globalization.CultureInfo.InvariantCulture), tienHang));

    [Fact]
    public void TC08_BR007_thieu_doi_so_NEM_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ShipmentCodComparer.IsMismatch(null!, Money.Vnd(1m)));
        Assert.Throws<ArgumentNullException>(() => ShipmentCodComparer.IsMismatch(Money.Vnd(1m), null!));
        Assert.Throws<ArgumentNullException>(() => ShipmentCodComparer.IsMismatch(1m, null!, 1m, "VND"));
        Assert.Throws<ArgumentNullException>(() => ShipmentCodComparer.IsMismatch(1m, "VND", 1m, null!));
    }

    // ═════════════════════════ ShipmentDiscrepancy — ctor (TC-50-dạng, D-536 AQ4, D-544) ═════════════════════════

    private static ShipmentDiscrepancy Lech(
        ShipmentDiscrepancyKind kind,
        ShipmentStatus? actualStatus = ShipmentStatus.Delivered,
        decimal? expectedAmount = null,
        decimal? actualAmount = null,
        string? currency = null,
        string? actualCurrency = null,
        string runId = "202612140800",
        Guid? shipmentId = null,
        ShipmentStatus expectedStatus = ShipmentStatus.InTransit)
        => new(Guid.NewGuid(), tenantId: null, shipmentId ?? Guid.NewGuid(), runId, kind, expectedStatus, actualStatus, expectedAmount, actualAmount, currency, actualCurrency, T0);

    [Fact]
    public void TC50_D536_AQ4_UnmatchedEvent_giu_cho_v1_khong_ghi_NEM_ArgumentOutOfRange()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Lech(ShipmentDiscrepancyKind.UnmatchedEvent));

    [Theory]
    [InlineData(ShipmentDiscrepancyKind.StatusMismatch)]
    [InlineData(ShipmentDiscrepancyKind.WebhookOnly)]
    public void D544_Q4_StatusMismatch_WebhookOnly_ActualStatus_null_NEM_ArgumentException_cam_gia_tri_gia(ShipmentDiscrepancyKind kind)
    {
        var ex = Assert.Throws<ArgumentException>(() => Lech(kind, actualStatus: null));

        Assert.Equal("actualStatus", ex.ParamName);
    }

    [Theory]
    [InlineData(ShipmentDiscrepancyKind.StatusMismatch, ShipmentStatus.Cancelled)]
    [InlineData(ShipmentDiscrepancyKind.WebhookOnly, ShipmentStatus.OutForDelivery)]
    public void D544_Q4_StatusMismatch_WebhookOnly_co_ActualStatus_tao_duoc_giu_Expected_va_Actual(ShipmentDiscrepancyKind kind, ShipmentStatus actual)
    {
        var l = Lech(kind, actual, expectedStatus: ShipmentStatus.Delivered);

        Assert.Equal(kind, l.Kind);
        Assert.Equal(ShipmentStatus.Delivered, l.ExpectedStatus);
        Assert.Equal(actual, l.ActualStatus);
        Assert.Equal(T0, l.DetectedAtUtc);
        Assert.Equal(l.DetectedAtUtc, l.LastSeenAtUtc);
        Assert.Null(l.ResolvedAtUtc);
    }

    [Theory]
    [InlineData(ShipmentDiscrepancyKind.UnmappedStatusCode)]
    [InlineData(ShipmentDiscrepancyKind.StuckInTransit)]
    public void D544_Q4_UnmappedStatusCode_StuckInTransit_ActualStatus_null_tao_duoc(ShipmentDiscrepancyKind kind)
    {
        var l = Lech(kind, actualStatus: null);

        Assert.Null(l.ActualStatus);
    }

    [Fact]
    public void D544_Q4_AmountMismatch_ActualStatus_null_tao_duoc_neu_du_hai_so_tien()
    {
        var l = Lech(ShipmentDiscrepancyKind.AmountMismatch, actualStatus: null, expectedAmount: 250000m, actualAmount: 249000m, currency: "VND", actualCurrency: "VND");

        Assert.Null(l.ActualStatus);
        Assert.Equal(250000m, l.ExpectedAmount);
        Assert.Equal(249000m, l.ActualAmount);
    }

    [Fact]
    public void D544_Q5_co_ActualAmount_thieu_actualCurrency_NEM_ArgumentException_khong_muon_Currency()
    {
        var ex = Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 250000m, 249000m, currency: "VND", actualCurrency: null));

        Assert.Equal("actualCurrency", ex.ParamName);
    }

    [Fact]
    public void D544_Q5_co_ExpectedAmount_thieu_Currency_NEM_ArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 250000m, 249000m, currency: null, actualCurrency: "VND"));

        Assert.Equal("currency", ex.ParamName);
    }

    [Theory]
    [InlineData("vnd")]
    [InlineData("VN")]
    [InlineData("VNDD")]
    [InlineData("V1D")]
    public void D544_Q5_ma_tien_khong_phai_ISO_viet_hoa_3_chu_NEM_ArgumentException_ca_Currency_lan_ActualCurrency(string ma)
    {
        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 1m, 1m, currency: ma, actualCurrency: "VND"));
        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 1m, 1m, currency: "VND", actualCurrency: ma));
    }

    [Theory]
    [InlineData(null, 1.0)]
    [InlineData(1.0, null)]
    public void BR013_AmountMismatch_thieu_mot_trong_hai_so_tien_NEM_ArgumentException(double? expected, double? actual)
    {
        decimal? e = expected is null ? null : (decimal)expected.Value;
        decimal? a = actual is null ? null : (decimal)actual.Value;

        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.AmountMismatch, null, e, a, "VND", "VND"));
    }

    [Fact]
    public void D544_Q5_AmountMismatch_VND_va_USD_GetExpectedMoney_VND_GetActualMoney_USD_khong_gan_nhan_loai_tien_cua_ta()
    {
        var l = Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 250000m, 10m, "VND", "USD");

        Assert.Equal(Money.Vnd(250000m), l.GetExpectedMoney());
        Assert.Equal(Money.Usd(10m), l.GetActualMoney());
        Assert.Equal("USD", l.ActualCurrency);
        Assert.Equal("VND", l.Currency);
        Assert.True(ShipmentCodComparer.IsMismatch(l.GetExpectedMoney()!, l.GetActualMoney()!));
    }

    [Fact]
    public void D544_Q5_GetExpectedMoney_GetActualMoney_null_khi_khong_co_so_tien()
    {
        var l = Lech(ShipmentDiscrepancyKind.StatusMismatch);

        Assert.Null(l.GetExpectedMoney());
        Assert.Null(l.GetActualMoney());
    }

    [Fact]
    public void D544_Q5_GetActualMoney_loai_tien_chua_dang_ky_NEM_BusinessException_khong_im_lang_coi_la_VND()
    {
        var l = Lech(ShipmentDiscrepancyKind.AmountMismatch, null, 100m, 100m, "VND", "EUR");

        Assert.Equal(Money.Vnd(100m), l.GetExpectedMoney());
        Assert.Throws<BusinessException>(() => l.GetActualMoney());
    }

    [Fact]
    public void BR013_ctor_ShipmentId_rong_RunId_rong_hoac_dai_hon_40_enum_la_NEM()
    {
        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null, shipmentId: Guid.Empty));
        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null, runId: ""));
        Assert.Throws<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null, runId: new string('r', 41)));
        Assert.ThrowsAny<ArgumentException>(() => Lech((ShipmentDiscrepancyKind)99, null));
        Assert.ThrowsAny<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.StatusMismatch, (ShipmentStatus)99));
        Assert.ThrowsAny<ArgumentException>(() => Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null, expectedStatus: (ShipmentStatus)99));

        Assert.Equal(new string('r', 40), Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null, runId: new string('r', 40)).RunId); // đúng trần
    }

    // ═════════════════════════ ShipmentDiscrepancy.MarkSeen ═════════════════════════

    [Fact]
    public void BR013_MarkSeen_lan_sau_hon_nang_LastSeenAtUtc_khong_tao_dong_moi()
    {
        var l = Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null);

        l.MarkSeen(T0.AddMinutes(15));

        Assert.Equal(T0.AddMinutes(15), l.LastSeenAtUtc);
        Assert.Equal(T0, l.DetectedAtUtc);
    }

    [Fact]
    public void BR013_MarkSeen_thoi_diem_cu_hon_khong_lui_LastSeenAtUtc_max()
    {
        var l = Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null);
        l.MarkSeen(T0.AddMinutes(15));

        l.MarkSeen(T0.AddMinutes(5));

        Assert.Equal(T0.AddMinutes(15), l.LastSeenAtUtc);
    }

    [Fact]
    public void BR013_MarkSeen_lech_da_xu_ly_NEM_InvalidOperationException_lech_tai_dien_phai_la_dong_moi()
    {
        var l = Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, null);
        typeof(ShipmentDiscrepancy).GetProperty(nameof(ShipmentDiscrepancy.ResolvedAtUtc))!.SetValue(l, T0.AddHours(1));

        Assert.Throws<InvalidOperationException>(() => l.MarkSeen(T0.AddHours(2)));
        Assert.Equal(T0, l.LastSeenAtUtc);
    }

    // ═════════════════════════ ShipmentEvent — ctor ═════════════════════════

    private static ShipmentEvent SuKien(
        string? providerEventId = "EVT-1", string? hash = null, int phienBan = 1, string? raw = "{}", string providerCode = "ghn",
        string? tracking = "GHN1", string? statusCode = "delivered", DateTime? xayRa = null)
        => new(Guid.NewGuid(), tenantId: null, providerCode, providerEventId!, tracking, statusCode, xayRa, T0, hash ?? Hash, phienBan, raw!, "203.0.113.5", "corr-1");

    [Fact]
    public void BR005_ShipmentEvent_ctor_Received_AttemptCount_0_giu_nguyen_cot_bang_chung()
    {
        var e = SuKien(xayRa: T0.AddMinutes(-1));

        Assert.Equal(ShipmentEventStatus.Received, e.Status);
        Assert.Equal(0, e.AttemptCount);
        Assert.Null(e.ProcessedAtUtc);
        Assert.Null(e.FailureCode);
        Assert.Null(e.MappedStatus);
        Assert.Equal("EVT-1", e.ProviderEventId);
        Assert.Equal(Hash, e.PayloadHash);
        Assert.Equal(1, e.PayloadHashVersion);
        Assert.Equal(T0, e.ReceivedAtUtc);
        Assert.Equal(T0.AddMinutes(-1), e.ProviderOccurredAtUtc);
        Assert.Equal("203.0.113.5", e.SourceIp);
    }

    [Theory]
    [InlineData("")]                                                    // rỗng
    [InlineData("A")]                                                   // quá ngắn
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")] // 64 nhưng chữ HOA
    [InlineData("gggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggg")] // 64 nhưng ngoài hex
    public void BR005_ShipmentEvent_ctor_PayloadHash_khong_phai_SHA256_hex_thuong_NEM_ArgumentException(string hash)
        => Assert.Throws<ArgumentException>(() => SuKien(hash: hash));

    [Fact]
    public void BR005_ShipmentEvent_ctor_hash_65_ky_tu_NEM()
        => Assert.Throws<ArgumentException>(() => SuKien(hash: new string('a', 65)));

    [Fact]
    public void BR005_ShipmentEvent_ctor_phien_ban_hash_nho_hon_1_NEM_ArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SuKien(phienBan: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SuKien(phienBan: -1));
    }

    [Fact]
    public void BR006_ShipmentEvent_ctor_RawPayloadMasked_null_NEM_ArgumentNullException_rong_thi_duoc()
    {
        Assert.Throws<ArgumentNullException>(() => SuKien(raw: null));
        Assert.Equal(string.Empty, SuKien(raw: string.Empty).RawPayloadMasked);
    }

    [Fact]
    public void BR002_ShipmentEvent_ctor_ProviderEventId_rong_hoac_dai_hon_128_hoac_ProviderCode_rong_NEM()
    {
        Assert.Throws<ArgumentException>(() => SuKien(providerEventId: ""));
        Assert.Throws<ArgumentException>(() => SuKien(providerEventId: new string('e', 129)));
        Assert.Throws<ArgumentException>(() => SuKien(providerCode: ""));
        Assert.Throws<ArgumentException>(() => SuKien(providerCode: new string('p', 33)));
        Assert.Equal(new string('e', 128), SuKien(providerEventId: new string('e', 128)).ProviderEventId);
    }

    [Fact]
    public void BR005_ShipmentEvent_ctor_ma_tho_hang_hon_64_ky_tu_NEM_null_thi_duoc()
    {
        Assert.Throws<ArgumentException>(() => SuKien(statusCode: new string('s', 65)));
        Assert.Throws<ArgumentException>(() => SuKien(tracking: new string('t', 65)));
        Assert.Null(SuKien(statusCode: null, tracking: null).ProviderStatusCode);
    }

    // ═════════════════════════ ShipmentEvent — DanhDau / TangSoLanXuLy (BR-005, SRS §3.3) ═════════════════════════

    [Theory]
    [InlineData(ShipmentEventStatus.Applied)]
    [InlineData(ShipmentEventStatus.IgnoredStale)]
    [InlineData(ShipmentEventStatus.PendingConfirmation)]
    public void BR005_DanhDau_Applied_IgnoredStale_PendingConfirmation_khong_can_FailureCode(ShipmentEventStatus dich)
    {
        var e = SuKien();

        e.DanhDau(dich, null, ShipmentStatus.InTransit, T0.AddSeconds(2));

        Assert.Equal(dich, e.Status);
        Assert.Null(e.FailureCode);
        Assert.Equal(ShipmentStatus.InTransit, e.MappedStatus);
        Assert.Equal(T0.AddSeconds(2), e.ProcessedAtUtc);
    }

    [Theory]
    [InlineData(ShipmentEventStatus.Rejected, "eCommerce:Shipping:0205")]
    [InlineData(ShipmentEventStatus.Rejected, "eCommerce:Shipping:0210")]
    [InlineData(ShipmentEventStatus.Unmatched, "eCommerce:Shipping:0204")]
    public void BR003_DanhDau_Rejected_Unmatched_co_FailureCode_ghi_vet(ShipmentEventStatus dich, string ma)
    {
        var e = SuKien();

        e.DanhDau(dich, ma, null, T0);

        Assert.Equal(dich, e.Status);
        Assert.Equal(ma, e.FailureCode);
        Assert.Null(e.MappedStatus); // 0210: không ánh xạ được
    }

    [Theory]
    [InlineData(ShipmentEventStatus.Rejected, null)]
    [InlineData(ShipmentEventStatus.Rejected, "")]
    [InlineData(ShipmentEventStatus.Rejected, "   ")]
    [InlineData(ShipmentEventStatus.Unmatched, null)]
    [InlineData(ShipmentEventStatus.Unmatched, " ")]
    public void BR003_DanhDau_Rejected_Unmatched_thieu_FailureCode_NEM_ArgumentException_khong_im_lang(ShipmentEventStatus dich, string? ma)
    {
        var e = SuKien();

        Assert.Throws<ArgumentException>(() => e.DanhDau(dich, ma, null, T0));
        Assert.Equal(ShipmentEventStatus.Received, e.Status);
        Assert.Null(e.ProcessedAtUtc);
    }

    [Theory]
    [InlineData(ShipmentEventStatus.Received)]
    [InlineData(ShipmentEventStatus.Duplicate)]
    [InlineData((ShipmentEventStatus)99)]
    public void BR005_DanhDau_dich_Received_Duplicate_giu_cho_hoac_enum_la_NEM_ArgumentOutOfRange(ShipmentEventStatus dich)
    {
        var e = SuKien();

        Assert.ThrowsAny<ArgumentException>(() => e.DanhDau(dich, "eCommerce:Shipping:0205", null, T0));
        Assert.Equal(ShipmentEventStatus.Received, e.Status);
    }

    [Fact]
    public void BR005_DanhDau_FailureCode_dai_hon_64_hoac_MappedStatus_la_NEM_khong_doi_dong()
    {
        var e = SuKien();

        Assert.Throws<ArgumentException>(() => e.DanhDau(ShipmentEventStatus.Rejected, new string('f', 65), null, T0));
        Assert.ThrowsAny<ArgumentException>(() => e.DanhDau(ShipmentEventStatus.Applied, null, (ShipmentStatus)99, T0));
        Assert.Equal(ShipmentEventStatus.Received, e.Status);
    }

    [Theory]
    [InlineData(ShipmentEventStatus.Applied)]
    [InlineData(ShipmentEventStatus.IgnoredStale)]
    [InlineData(ShipmentEventStatus.PendingConfirmation)]
    [InlineData(ShipmentEventStatus.Rejected)]
    [InlineData(ShipmentEventStatus.Unmatched)]
    public void BR005_dong_da_hap_thu_DanhDau_lan_hai_va_TangSoLanXuLy_NEM_InvalidOperationException_khong_doi_gi(ShipmentEventStatus daDanhDau)
    {
        var e = SuKien();
        var ma = daDanhDau is ShipmentEventStatus.Rejected or ShipmentEventStatus.Unmatched ? "eCommerce:Shipping:0205" : null;
        e.DanhDau(daDanhDau, ma, ShipmentStatus.InTransit, T0.AddSeconds(1));

        Assert.Throws<InvalidOperationException>(() => e.DanhDau(ShipmentEventStatus.Applied, null, ShipmentStatus.Delivered, T0.AddSeconds(9)));
        Assert.Throws<InvalidOperationException>(() => e.TangSoLanXuLy());

        Assert.Equal(daDanhDau, e.Status);
        Assert.Equal(ma, e.FailureCode);
        Assert.Equal(ShipmentStatus.InTransit, e.MappedStatus);
        Assert.Equal(T0.AddSeconds(1), e.ProcessedAtUtc);
        Assert.Equal(0, e.AttemptCount);
    }

    [Fact]
    public void BR005_TangSoLanXuLy_tang_tung_lan_tra_so_sau_khi_tang_khi_con_Received()
    {
        var e = SuKien();

        Assert.Equal(1, e.TangSoLanXuLy());
        Assert.Equal(2, e.TangSoLanXuLy());
        Assert.Equal(2, e.AttemptCount);
        Assert.Equal(ShipmentEventStatus.Received, e.Status);
    }

    [Fact]
    public void BR005_ShipmentEvent_khong_co_setter_cong_khai_chi_5_cot_xu_ly_doi_qua_DanhDau_TangSoLanXuLy()
    {
        var congKhai = typeof(ShipmentEvent).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true }).Select(p => p.Name).ToList();

        Assert.Empty(congKhai);
        // Không AggregateRoot/ConcurrencyStamp/ExtraProperties (ABP đổi các cột đó ở mọi UPDATE ⇒ trigger danh sách trắng từ chối — D-541 #12).
        Assert.DoesNotContain(typeof(ShipmentEvent).GetProperties(), p => p.Name is "ConcurrencyStamp" or "ExtraProperties");
        Assert.True(typeof(Volo.Abp.MultiTenancy.IMultiTenant).IsAssignableFrom(typeof(ShipmentEvent)));
    }

    // ═════════════════════════ CarrierStatusMapping (BR-009, TC-52) ═════════════════════════

    private static CarrierStatusMapping Anh(
        ShipmentStatus noiBo = ShipmentStatus.InTransit, DateOnly? tu = null, DateOnly? den = null, string ma = "storing",
        Guid? approvedBy = null, DateTime? approvedAt = null, string? note = null)
        => new(Guid.NewGuid(), tenantId: null, "ghn", ma, noiBo, tu ?? new DateOnly(2026, 12, 15), den, note, isConfirmedByCarrier: false, approvedBy, approvedAt);

    [Theory]
    [InlineData(ShipmentStatus.Draft)]
    [InlineData(ShipmentStatus.Submitting)]
    [InlineData(ShipmentStatus.SubmitFailed)]
    public void BR009_CarrierStatusMapping_dich_la_trang_thai_SHP001_hang_khong_the_bao_NEM_ArgumentOutOfRange(ShipmentStatus dich)
        => Assert.Throws<ArgumentOutOfRangeException>(() => Anh(noiBo: dich));

    [Fact]
    public void BR009_CarrierStatusMapping_enum_la_hoac_khung_hieu_luc_nguoc_hoac_approve_lech_NEM()
    {
        Assert.ThrowsAny<ArgumentException>(() => Anh(noiBo: (ShipmentStatus)99));
        Assert.Throws<ArgumentException>(() => Anh(tu: new DateOnly(2026, 12, 15), den: new DateOnly(2026, 12, 14)));
        Assert.Throws<ArgumentException>(() => Anh(approvedBy: Guid.NewGuid(), approvedAt: null));
        Assert.Throws<ArgumentException>(() => Anh(approvedBy: null, approvedAt: T0));
    }

    [Fact]
    public void BR009_CarrierStatusMapping_ma_hang_rong_dai_hon_64_hoac_ghi_chu_hon_512_NEM_mac_dinh_chua_xac_nhan()
    {
        Assert.Throws<ArgumentException>(() => Anh(ma: ""));
        Assert.Throws<ArgumentException>(() => Anh(ma: new string('m', 65)));
        Assert.Throws<ArgumentException>(() => Anh(note: new string('n', 513)));

        var h = Anh(note: new string('n', 512));
        Assert.False(h.IsConfirmedByCarrier);
        Assert.Null(h.ApprovedBy);
        Assert.Equal(ShipmentStatus.InTransit, h.InternalStatus);
    }

    [Fact]
    public void TC52_BR009_IsEffectiveOn_theo_ngay_UTC_23h30_ngay_14_chua_hieu_luc_00h10_ngay_15_co_hieu_luc()
    {
        var h = Anh(tu: new DateOnly(2026, 12, 15), den: null);

        Assert.False(h.IsEffectiveOn(new DateTime(2026, 12, 14, 23, 30, 0, DateTimeKind.Utc)));
        Assert.True(h.IsEffectiveOn(new DateTime(2026, 12, 15, 0, 10, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void TC52_BR009_IsEffectiveOn_bien_EffectiveFrom_bao_gom_EffectiveTo_loai_tru()
    {
        var h = Anh(tu: new DateOnly(2026, 12, 15), den: new DateOnly(2026, 12, 20));

        Assert.False(h.IsEffectiveOn(new DateTime(2026, 12, 14, 23, 59, 59, DateTimeKind.Utc)));
        Assert.True(h.IsEffectiveOn(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc)));      // = EffectiveFrom 00:00 ⇒ có
        Assert.True(h.IsEffectiveOn(new DateTime(2026, 12, 19, 23, 59, 59, DateTimeKind.Utc)));   // ngày cuối
        Assert.False(h.IsEffectiveOn(new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)));     // = EffectiveTo ⇒ loại trừ
        Assert.False(h.IsEffectiveOn(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void TC52_BR009_IsEffectiveOn_khong_han_EffectiveTo_null_hieu_luc_vo_han_ve_sau()
    {
        var h = Anh(tu: new DateOnly(2026, 12, 15), den: null);

        Assert.True(h.IsEffectiveOn(new DateTime(2040, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void TC52_BR009_EffectiveTo_bang_EffectiveFrom_khung_rong_khong_bao_gio_hieu_luc()
    {
        var h = Anh(tu: new DateOnly(2026, 12, 15), den: new DateOnly(2026, 12, 15));

        Assert.False(h.IsEffectiveOn(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void TC52_BR009_IsEffectiveOn_Kind_Local_NEM_ArgumentException_Unspecified_va_Utc_duoc()
    {
        var h = Anh(tu: new DateOnly(2026, 12, 15), den: null);

        Assert.Throws<ArgumentException>(() => h.IsEffectiveOn(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Local)));
        Assert.True(h.IsEffectiveOn(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Unspecified)));
        Assert.True(h.IsEffectiveOn(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));
    }

    // ═════════════════════════ ShipmentEventKeys (BR-002, TC-53 (b)) ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BR002_ProviderEventId_hang_khong_cap_id_h_cong_hash(string? idHang)
        => Assert.Equal("h:" + Hash, ShipmentEventKeys.ProviderEventId(idHang, Hash));

    [Fact]
    public void BR002_ProviderEventId_hang_cap_id_dung_id_hang_on_dinh_giua_cac_lan_goi()
    {
        Assert.Equal("EVT-9", ShipmentEventKeys.ProviderEventId("EVT-9", Hash));
        Assert.Equal(ShipmentEventKeys.ProviderEventId("EVT-9", Hash), ShipmentEventKeys.ProviderEventId("EVT-9", Hash));
        Assert.Equal("h:" + Hash, ShipmentEventKeys.ProviderEventId(null, Hash));
        Assert.NotEqual(ShipmentEventKeys.ProviderEventId(null, Hash), ShipmentEventKeys.ProviderEventId(null, new string('b', 64)));
    }

    [Fact]
    public void BR002_ProviderEventId_hash_sai_hoac_id_hang_dai_hon_128_NEM_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.ProviderEventId("EVT", "khong-phai-hash"));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.ProviderEventId("EVT", null!));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.ProviderEventId(new string('e', 129), Hash));
        Assert.Equal(new string('e', 128), ShipmentEventKeys.ProviderEventId(new string('e', 128), Hash));
    }

    [Fact]
    public void BR002_Reconcile_dinh_dang_reconcile_runId_shipmentId_N_do_dai_55_job_59_duong_tay()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");

        var job = ShipmentEventKeys.Reconcile("202612140800", id);
        var tay = ShipmentEventKeys.Reconcile(ShipmentEventKeys.ManualRunId(T0.AddMinutes(5)), id);

        Assert.Equal("reconcile:202612140800:11111111222233334444555555555555", job);
        Assert.Equal(55, job.Length);
        Assert.Equal("reconcile:man:202612140805:11111111222233334444555555555555", tay);
        Assert.Equal(59, tay.Length);
        Assert.Equal(job, ShipmentEventKeys.Reconcile("202612140800", id)); // tất định
    }

    [Fact]
    public void BR002_Reconcile_runId_rong_dai_hon_40_hoac_shipmentId_rong_NEM_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.Reconcile("", Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.Reconcile(new string('r', 41), Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.Reconcile("202612140800", Guid.Empty));
        Assert.Equal(40, ShipmentEventKeys.Reconcile(new string('r', 40), Guid.NewGuid()).Split(':')[1].Length);
    }

    [Fact]
    public void BR002_Manual_dinh_dang_manual_id_N_rong_NEM_IsManual_IsReconcile_phan_biet_tien_to()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        var k = ShipmentEventKeys.Manual(id);

        Assert.Equal("manual:aaaaaaaabbbbccccddddeeeeeeeeeeee", k);
        Assert.True(ShipmentEventKeys.IsManual(k));
        Assert.False(ShipmentEventKeys.IsReconcile(k));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.Manual(Guid.Empty));
    }

    [Fact]
    public void BR002_IsReconcile_va_IsManual_chi_dung_tien_to_phan_biet_hoa_thuong_null_va_id_hang()
    {
        var rc = ShipmentEventKeys.Reconcile("202612140800", Guid.NewGuid());

        Assert.True(ShipmentEventKeys.IsReconcile(rc));
        Assert.False(ShipmentEventKeys.IsManual(rc));
        Assert.False(ShipmentEventKeys.IsManual(null));
        Assert.False(ShipmentEventKeys.IsReconcile(null));
        Assert.False(ShipmentEventKeys.IsManual("MANUAL:abc"));
        Assert.False(ShipmentEventKeys.IsReconcile("Reconcile:abc"));
        Assert.False(ShipmentEventKeys.IsManual("EVT-1"));                       // id hãng không bị nhận nhầm
        Assert.False(ShipmentEventKeys.IsReconcile("h:" + Hash));
        Assert.False(ShipmentEventKeys.IsManual("x manual:abc"));                // chỉ tiền tố, không "chứa"
    }

    [Fact]
    public void TC53_b_ManualRunId_2026_12_14T08_05Z_la_man_202612140805_16_ky_tu_JobRunId_12_ky_tu()
    {
        var luc = new DateTime(2026, 12, 14, 8, 5, 0, DateTimeKind.Utc);

        Assert.Equal("man:202612140805", ShipmentEventKeys.ManualRunId(luc));
        Assert.Equal(16, ShipmentEventKeys.ManualRunId(luc).Length);
        Assert.Equal("202612140805", ShipmentEventKeys.JobRunId(luc));
        Assert.Equal(12, ShipmentEventKeys.JobRunId(luc).Length);
        Assert.Equal(ShipmentEventKeys.ManualRunId(luc), ShipmentEventKeys.ManualRunId(luc.AddSeconds(59))); // cùng phút ⇒ cùng RunId (TC-53 (c))
        Assert.NotEqual(ShipmentEventKeys.ManualRunId(luc), ShipmentEventKeys.ManualRunId(luc.AddMinutes(1)));
    }

    [Fact]
    public void TC53_RunId_Kind_Local_NEM_ArgumentException_Unspecified_duoc()
    {
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.JobRunId(new DateTime(2026, 12, 14, 8, 5, 0, DateTimeKind.Local)));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.ManualRunId(new DateTime(2026, 12, 14, 8, 5, 0, DateTimeKind.Local)));
        Assert.Equal("202612140805", ShipmentEventKeys.JobRunId(new DateTime(2026, 12, 14, 8, 5, 0, DateTimeKind.Unspecified)));
    }

    [Fact]
    public void D536_WebhookRunId_evt_cong_Guid_D_dung_40_ky_tu_bang_tran_cot_RunId_rong_NEM()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");

        var run = ShipmentEventKeys.WebhookRunId(id);

        Assert.Equal("evt:11111111-2222-3333-4444-555555555555", run);
        Assert.Equal(40, run.Length);
        Assert.Equal(ShippingHubConsts.RunIdMaxLength, run.Length);
        Assert.Equal(run, ShipmentEventKeys.WebhookRunId(id));
        Assert.Throws<ArgumentException>(() => ShipmentEventKeys.WebhookRunId(Guid.Empty));
    }

    // ═════════════════════════ ShippingHubLockKeys — 3 khoá mới (arch §3.5) ═════════════════════════

    [Fact]
    public void BR002_LockKeys_ReconcileRun_dinh_dang_theo_hang_va_tenant_null_la_host()
    {
        var t = Guid.Parse("99999999-0000-0000-0000-000000000001");

        Assert.Equal("shipping:reconcile:ghn:" + t, ShippingHubLockKeys.ReconcileRun("ghn", t));
        Assert.Equal("shipping:reconcile:ghn:host", ShippingHubLockKeys.ReconcileRun("ghn", null));
        Assert.NotEqual(ShippingHubLockKeys.ReconcileRun("ghn", t), ShippingHubLockKeys.ReconcileRun("ghtk", t));
        Assert.NotEqual(ShippingHubLockKeys.ReconcileRun("ghn", t), ShippingHubLockKeys.ReconcileRun("ghn", Guid.NewGuid()));
    }

    [Fact]
    public void BR002_LockKeys_UnprocessedEventRetry_dinh_dang_theo_tenant_null_la_host()
    {
        var t = Guid.Parse("99999999-0000-0000-0000-000000000001");

        Assert.Equal("shipping:event-retry:" + t, ShippingHubLockKeys.UnprocessedEventRetry(t));
        Assert.Equal("shipping:event-retry:host", ShippingHubLockKeys.UnprocessedEventRetry(null));
    }

    [Fact]
    public void BR002_LockKeys_ShipmentOverride_dinh_dang_tenant_roi_shipmentId_khac_voi_ShipmentCreate()
    {
        var t = Guid.Parse("99999999-0000-0000-0000-000000000001");
        var s = Guid.Parse("11111111-2222-3333-4444-555555555555");

        Assert.Equal("shipping:shipment:" + t + ":" + s, ShippingHubLockKeys.ShipmentOverride(t, s));
        Assert.Equal("shipping:shipment:host:" + s, ShippingHubLockKeys.ShipmentOverride(null, s));
        Assert.NotEqual(ShippingHubLockKeys.ShipmentOverride(null, s), ShippingHubLockKeys.ShipmentCreate(null, s));
    }

    [Fact]
    public void BR002_LockKeys_khong_co_tien_to_ecommerce_vi_host_da_dat_KeyPrefix_va_providerCode_rong_NEM()
    {
        var tatCa = new[]
        {
            ShippingHubLockKeys.ReconcileRun("ghn", null),
            ShippingHubLockKeys.UnprocessedEventRetry(null),
            ShippingHubLockKeys.ShipmentOverride(null, Guid.NewGuid()),
        };

        Assert.All(tatCa, k => Assert.StartsWith("shipping:", k, StringComparison.Ordinal));
        Assert.Throws<ArgumentException>(() => ShippingHubLockKeys.ReconcileRun("", null));
        Assert.Throws<ArgumentException>(() => ShippingHubLockKeys.ReconcileRun("  ", Guid.NewGuid()));
    }

    [Fact]
    public void BR002_LockKeys_khoa_SHP001_cu_khong_doi_dinh_dang()
    {
        var t = Guid.Parse("99999999-0000-0000-0000-000000000001");
        var o = Guid.Parse("11111111-2222-3333-4444-555555555555");

        Assert.Equal("shipping:shipment-create:" + t + ":" + o, ShippingHubLockKeys.ShipmentCreate(t, o));
        Assert.Equal("shipping:submit-retry:host", ShippingHubLockKeys.SubmitRetry(null));
    }

    // ═════════════════════════ 10 Setting mới (shp-002 §6.3 (b)) ═════════════════════════

    private static Dictionary<string, SettingDefinition> DinhNghia()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new ShippingHubSettingDefinitionProvider().Define(new SettingDefinitionContext(kho));
        return kho;
    }

    [Theory]
    [InlineData("ShippingHub.ReconcilePeriodSeconds", "900")]
    [InlineData("ShippingHub.ReconcileBatchSize", "200")]
    [InlineData("ShippingHub.MaxReconcileAttempts", "10")]
    [InlineData("ShippingHub.StuckInTransitHours", "72")]
    [InlineData("ShippingHub.UnprocessedEventRetryMinutes", "10")]
    [InlineData("ShippingHub.MaxEventProcessAttempts", "5")]
    [InlineData("ShippingHub.UnmatchedEventWarnMinutes", "60")]
    [InlineData("ShippingHub.MaxWebhookBodyBytes", "65536")]
    [InlineData("ShippingHub.WebhookIpAllowlist.ghn", "")]    // fail-closed: RỖNG ⇒ từ chối mọi webhook (0207)
    [InlineData("ShippingHub.WebhookIpAllowlist.ghtk", "")]
    public void BR009_Setting_SHP002_dung_ten_va_mac_dinh_dung_SRS_6_3_allowlist_mac_dinh_rong(string ten, string macDinh)
    {
        var s = DinhNghia();

        Assert.True(s.ContainsKey(ten), $"thiếu setting {ten}");
        Assert.Equal(macDinh, s[ten].DefaultValue ?? string.Empty);
        Assert.DoesNotContain(UserSettingValueProvider.ProviderName, s[ten].Providers);
        Assert.Contains(TenantSettingValueProvider.ProviderName, s[ten].Providers);
    }

    [Theory]
    [InlineData("ghn", "ShippingHub.WebhookIpAllowlist.ghn")]
    [InlineData("GHN", "ShippingHub.WebhookIpAllowlist.ghn")]
    [InlineData(" ghtk ", "ShippingHub.WebhookIpAllowlist.ghtk")]
    [InlineData("vtp", "ShippingHub.WebhookIpAllowlist.vtp")]
    public void BR009_WebhookIpAllowlist_ten_khoa_theo_hang_chu_thuong_hang_la_khong_co_dinh_nghia(string hang, string kyVong)
    {
        var ten = ShippingHubSettingNames.WebhookIpAllowlist(hang);

        Assert.Equal(kyVong, ten);
        Assert.Equal(hang.Trim().ToLowerInvariant() is "ghn" or "ghtk", DinhNghia().ContainsKey(ten)); // hãng lạ ⇒ không có khoá ⇒ bên đọc fail-closed 0207
    }

    [Fact]
    public void BR009_WebhookIpAllowlist_providerCode_rong_NEM_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ShippingHubSettingNames.WebhookIpAllowlist(""));
        Assert.Throws<ArgumentException>(() => ShippingHubSettingNames.WebhookIpAllowlist("   "));
    }

    [Fact]
    public void BR008_ma_loi_SHP002_dung_khuon_eCommerce_Shipping_02NN_0201_den_0210_do_module_so_huu()
    {
        var ma = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!)
            .Where(m => m.StartsWith("eCommerce:Shipping:02", StringComparison.Ordinal)).OrderBy(m => m, StringComparer.Ordinal).ToList();

        Assert.Equal(Enumerable.Range(1, 10).Select(i => $"eCommerce:Shipping:02{i:00}").ToList(), ma);
    }
}

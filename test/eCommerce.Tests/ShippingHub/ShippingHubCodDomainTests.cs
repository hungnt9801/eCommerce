using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Kernel.Money;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Logging;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` lát `W28-2a` (phiên `N287`) — tầng DOMAIN của đổi COD: máy trạng thái yêu cầu (<c>CodAdjustmentStateMachine</c> + <c>ShipmentCodAdjustment</c>, SRS §3.2),
/// số tiền COD (<c>ShipmentCodRecord</c>, §3.3) và quét kiến trúc mã lỗi/tiền. Phủ `TC-06`, `TC-18`, `TC-33`, `TC-41`; các nhánh `TC-63` (a)(c)(d)(f)(g) chạy ở đây qua hàm miền
/// (phần handler/job của `TC-63` thuộc lát `W28-2d`). Hàng rào DB (`TC-29`, `TC-49`, `TC-60` (d), `TC-64`) ở `PostgreSqlShippingHubShp003SchemaTests`.
/// </summary>
public class ShippingHubCodDomainTests
{
    private static readonly DateTime T0 = new(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);
    private const string LyDo = "Khách đổi số lượng sản phẩm";
    private static readonly string Hash = new('a', 64);

    private static ShipmentCodAdjustment YeuCau(bool otp = true, bool canDuyet = false, decimal cu = 250_000m, decimal moi = 350_000m, string lyDo = LyDo, int lan = 1, string hash = "")
        => new(Guid.NewGuid(), null, Guid.NewGuid(), lan, cu, moi, "VND", lyDo, canDuyet, otp, "CodAdjust:k", hash == "" ? Hash : hash, Guid.NewGuid(), T0, "corr");

    /// <summary>Đưa yêu cầu tới trạng thái cần thử bằng ĐƯỜNG THẬT (method máy trạng thái), không gán tắt cột.</summary>
    private static ShipmentCodAdjustment O(CodAdjustmentStatus s)
    {
        var y = YeuCau(canDuyet: s is CodAdjustmentStatus.PendingApproval or CodAdjustmentStatus.Rejected);
        switch (s)
        {
            case CodAdjustmentStatus.Requested or CodAdjustmentStatus.PendingApproval: break;
            case CodAdjustmentStatus.Rejected: y.Reject(LyDo); break;
            case CodAdjustmentStatus.Unknown: y.MarkUnknown(ShippingHubErrorCodes.CodAdjustStateUnknown, "timeout"); break;
            case CodAdjustmentStatus.Failed: y.Fail(ShippingHubErrorCodes.CodChangeNotPermitted, "tu choi"); break;
            default:
                y.MarkOtpSent(T0, 300);
                if (s == CodAdjustmentStatus.OtpFailed) y.RecordOtpInvalid(5);
                if (s == CodAdjustmentStatus.OtpExpired) y.ExpireOtp(T0.AddSeconds(301), 5);
                if (s == CodAdjustmentStatus.Confirmed) y.Confirm(350_000, T0);
                break;
        }

        Assert.Equal(s, y.Status); // điểm đo có thật
        return y;
    }

    private static string Ma(Action a) => Assert.Throws<BusinessException>(a).Code!;

    // ═════════════════════════ Máy trạng thái yêu cầu (§3.2) ═════════════════════════

    /// <summary>Bảng SRS §3.2 gõ lại bằng tay ("từ→sang"); so đủ 9 × 9 = 81 cặp: thừa/thiếu một cạnh ⇒ đỏ.</summary>
    [Fact]
    public void BR13_bang_canh_81_cap_dung_15_canh_SRS__canh_sai_NEM_0305_khi_dich_la_Requested_Rejected_con_lai_0302()
    {
        var bang = new HashSet<string>
        {
            "PendingApproval>Requested", "PendingApproval>Rejected", "Requested>OtpSent", "Requested>Confirmed", "OtpSent>Confirmed", "OtpSent>OtpFailed", "OtpFailed>OtpSent",
            "OtpSent>OtpExpired", "OtpFailed>OtpExpired", "Requested>Unknown", "OtpSent>Unknown", "Unknown>Confirmed", "Unknown>Failed", "Requested>Failed", "OtpSent>Failed",
        };
        var soCanh = 0;
        foreach (var tu in Enum.GetValues<CodAdjustmentStatus>())
        {
            foreach (var sang in Enum.GetValues<CodAdjustmentStatus>())
            {
                if (bang.Contains($"{tu}>{sang}"))
                {
                    soCanh++;
                    Assert.True(CodAdjustmentStateMachine.IsAllowed(tu, sang), $"{tu}→{sang} phải hợp lệ");
                    CodAdjustmentStateMachine.EnsureAllowed(tu, sang);
                    continue;
                }

                var mong = sang is CodAdjustmentStatus.Requested or CodAdjustmentStatus.Rejected ? "eCommerce:Shipping:0305" : "eCommerce:Shipping:0302";
                Assert.False(CodAdjustmentStateMachine.IsAllowed(tu, sang), $"{tu}→{sang} phải bị chặn");
                Assert.Equal(mong, Ma(() => CodAdjustmentStateMachine.EnsureAllowed(tu, sang)));
            }
        }

        Assert.Equal(15, soCanh);
        Assert.Equal(15, CodAdjustmentStateMachine.AllowedEdges.Count);
    }

    /// <summary>BR-22: tập "chưa hấp thụ" (bộ lọc partial UNIQUE `…_Open`) = {0,1,2,3,6}, suy từ cạnh; hấp thụ = {OtpExpired, Confirmed, Failed, Rejected}.</summary>
    [Fact]
    public void BR22_tap_chua_hap_thu_la_0_1_2_3_6()
    {
        Assert.Equal([0, 1, 2, 3, 6], CodAdjustmentStateMachine.OpenStatuses.Select(s => (int)s));
        Assert.Equal([4, 5, 7, 8], Enum.GetValues<CodAdjustmentStatus>().Where(CodAdjustmentStateMachine.IsAbsorbing).Select(s => (int)s));
    }

    /// <summary>TC-18: `Confirmed → OtpSent` ⇒ `0302`, mức log `Error` (#14); mọi method chuyển trên cả 4 trạng thái hấp thụ đều NÉM và 0 cột đổi.</summary>
    [Fact]
    public void TC18_Confirmed_sang_OtpSent_NEM_0302_muc_log_Error()
    {
        var ex = Assert.Throws<BusinessException>(() => O(CodAdjustmentStatus.Confirmed).MarkOtpSent(T0, 300));

        Assert.Equal("eCommerce:Shipping:0302", ex.Code);
        Assert.Equal(LogLevel.Error, ex.LogLevel);
        Assert.Equal(LogLevel.Warning, Assert.Throws<BusinessException>(() => O(CodAdjustmentStatus.Failed).MarkOtpSent(T0, 300)).LogLevel);
    }

    [Theory]
    [InlineData(CodAdjustmentStatus.OtpExpired)]
    [InlineData(CodAdjustmentStatus.Confirmed)]
    [InlineData(CodAdjustmentStatus.Failed)]
    [InlineData(CodAdjustmentStatus.Rejected)]
    public void TC18_trang_thai_hap_thu_moi_chuyen_deu_NEM_va_khong_doi_cot_nao(CodAdjustmentStatus s)
    {
        var y = O(s);
        var truoc = Chup(y);

        Assert.Equal("eCommerce:Shipping:0305", Ma(() => y.Approve(Guid.NewGuid(), T0)));
        Assert.Equal("eCommerce:Shipping:0305", Ma(() => y.Reject(LyDo)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.MarkOtpSent(T0, 300)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.RecordOtpInvalid(5)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.ExpireOtp(T0.AddDays(1), 5)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.Confirm(350_000, T0)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.MarkUnknown(null, null)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.Fail(null, null)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.CloseUnknown(Guid.NewGuid(), LyDo, T0)));
        // §3.2 #9/#15: riêng nhập OTP trên OtpExpired ⇒ 0303 ("OTP hết hiệu lực, tạo yêu cầu mới")
        Assert.Equal(s == CodAdjustmentStatus.OtpExpired ? "eCommerce:Shipping:0303" : "eCommerce:Shipping:0302", Ma(() => y.BeginOtpAttempt(T0, 5)));

        Assert.Equal(truoc, Chup(y));
    }

    private static string Chup(object o) => string.Join('|', o.GetType().GetProperties().Where(p => p.GetIndexParameters().Length == 0).OrderBy(p => p.Name).Select(p => $"{p.Name}={p.GetValue(o)}"));

    [Fact]
    public void Khoi_tao_Requested_hoac_PendingApproval_ghi_thang_va_giu_du_cot()
    {
        Assert.Equal(CodAdjustmentStatus.Requested, YeuCau().Status);
        var y = YeuCau(canDuyet: true, lyDo: "  " + LyDo + "  ");
        Assert.Equal(CodAdjustmentStatus.PendingApproval, y.Status);
        Assert.Equal(LyDo, y.Reason);
        Assert.Null(y.ApprovedBy);
        Assert.Equal(0, y.OtpAttemptCount);
        Assert.Equal((250_000m, 350_000m, "VND", T0, "corr"), (y.OldCodAmount, y.NewCodAmount, y.Currency, y.RequestedAtUtc, y.CorrelationId));
    }

    [Fact]
    public void Khoi_tao_sai_NEM__le_0111__am_ArgumentOutOfRange__ly_do_0312__hash_sai_ArgumentException()
    {
        Assert.Equal("eCommerce:Shipping:0111", Ma(() => YeuCau(moi: 350_000.5m)));
        Assert.Throws<ArgumentOutOfRangeException>(() => YeuCau(moi: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => YeuCau(cu: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => YeuCau(lan: 0));
        Assert.Throws<ArgumentException>(() => YeuCau(hash: "ABC"));
        Assert.Throws<ArgumentException>(() => YeuCau(lyDo: new string('x', 513)));
        Assert.Equal(CodAdjustmentStatus.Requested, YeuCau(moi: 0m).Status); // về 0 là số hợp lệ; duyệt hay không do CodApprovalPolicy (W28-2b)
    }

    /// <summary>BR-08/D-607: đếm sau khi cắt khoảng trắng, theo ĐIỂM MÃ như `length()` của PostgreSQL — 5 emoji = 10 `char` .NET nhưng 5 ký tự ở DB ⇒ phải bị chặn ở đây, không để vỡ 23514.</summary>
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("         1", false)]
    [InlineData("123456789", false)]
    [InlineData("1234567890", true)]
    [InlineData("😀😀😀😀😀", false)]
    [InlineData("😀😀😀😀😀😀😀😀😀😀", true)]
    public void BR08_EnsureReason(string? lyDo, bool hopLe)
    {
        if (hopLe)
            Assert.Equal(lyDo, ShipmentCodAdjustment.EnsureReason(lyDo));
        else
            Assert.Equal("eCommerce:Shipping:0312", Ma(() => ShipmentCodAdjustment.EnsureReason(lyDo)));
    }

    [Fact]
    public void Duyet_va_tu_choi_ghi_dung_cot()
    {
        var nguoi = Guid.NewGuid();
        var y = O(CodAdjustmentStatus.PendingApproval);
        Assert.Throws<ArgumentException>(() => y.Approve(Guid.Empty, T0)); // duyệt không có người duyệt ⇒ mất audit
        Assert.Equal(CodAdjustmentStatus.PendingApproval, y.Status);
        Assert.Throws<ArgumentException>(() => O(CodAdjustmentStatus.Unknown).CloseUnknown(Guid.Empty, LyDo, T0));
        y.Approve(nguoi, T0);
        Assert.Equal((CodAdjustmentStatus.Requested, (Guid?)nguoi, (DateTime?)T0), (y.Status, y.ApprovedBy, y.ApprovedAtUtc));

        var z = O(CodAdjustmentStatus.PendingApproval);
        Assert.Equal("eCommerce:Shipping:0312", Ma(() => z.Reject("ngan")));
        Assert.Equal(CodAdjustmentStatus.PendingApproval, z.Status);
        z.Reject(LyDo);
        Assert.Equal((CodAdjustmentStatus.Rejected, LyDo), (z.Status, z.FailureReason));
    }

    [Fact]
    public void BR03_BR05_MarkOtpSent_dat_han_theo_TTL__hang_khong_can_OTP_NEM_0302__OtpFailed_khong_duoc_gia_han()
    {
        var y = YeuCau();
        y.MarkOtpSent(T0, 300, "ref-1");
        Assert.Equal((T0, T0.AddSeconds(300), "ref-1"), (y.OtpSentAtUtc!.Value, y.OtpExpiresAtUtc!.Value, y.ProviderRequestRef));
        Assert.False(y.IsOtpOverdue(T0.AddSeconds(300))); // đúng hạn vẫn hiệu lực (§3.2 #6: now ≤ hạn)
        Assert.True(y.IsOtpOverdue(T0.AddSeconds(300).AddTicks(1)));

        Assert.Equal("eCommerce:Shipping:0302", Ma(() => YeuCau(otp: false).MarkOtpSent(T0, 300)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => O(CodAdjustmentStatus.OtpFailed).MarkOtpSent(T0.AddDays(1), 300)));
        Assert.Throws<ArgumentOutOfRangeException>(() => YeuCau().MarkOtpSent(T0, 0));
    }

    /// <summary>§3.2 #7–#9: sai lần 1, 2 ⇒ `OtpFailed` rồi thử lại được (không gia hạn); lần 3 CHẠM trần 3 ⇒ `OtpExpired`, trả `true` (0306).</summary>
    [Fact]
    public void BR06_OTP_sai_toi_tran_thi_khoa()
    {
        var y = O(CodAdjustmentStatus.OtpSent);
        var han = y.OtpExpiresAtUtc;
        for (var lan = 1; lan <= 2; lan++)
        {
            Assert.False(y.RecordOtpInvalid(3));
            Assert.Equal((CodAdjustmentStatus.OtpFailed, lan, "eCommerce:Shipping:0303"), (y.Status, y.OtpAttemptCount, y.FailureCode));
            y.BeginOtpAttempt(T0.AddSeconds(10), 3);
            Assert.Equal((CodAdjustmentStatus.OtpSent, lan, null, han), (y.Status, y.OtpAttemptCount, y.FailureCode, y.OtpExpiresAtUtc));
        }

        Assert.True(y.RecordOtpInvalid(3));
        Assert.Equal((CodAdjustmentStatus.OtpExpired, 3, "eCommerce:Shipping:0306"), (y.Status, y.OtpAttemptCount, y.FailureCode));
        Assert.Equal("eCommerce:Shipping:0303", Ma(() => y.BeginOtpAttempt(T0, 3)));
    }

    /// <summary>
    /// §3.2 #8/#9, dữ liệu lệch: trần bị HẠ (Setting đổi) sau khi yêu cầu đã `OtpFailed` ⇒ số lần đã sai chạm trần mới mà chưa quá hạn ⇒ không được thử thêm (`0303`),
    /// và được đóng `OtpExpired` ngay.
    /// </summary>
    [Fact]
    public void BR06_con_OtpFailed_ma_da_cham_tran_thi_khong_thu_them_va_dong_duoc_truoc_han()
    {
        var y = O(CodAdjustmentStatus.OtpFailed);
        Assert.Equal(1, y.OtpAttemptCount);
        Assert.False(y.IsOtpOverdue(T0));

        Assert.Equal("eCommerce:Shipping:0303", Ma(() => y.BeginOtpAttempt(T0, 1)));
        Assert.Equal(CodAdjustmentStatus.OtpFailed, y.Status);
        y.ExpireOtp(T0, 1);
        Assert.Equal(CodAdjustmentStatus.OtpExpired, y.Status);
    }

    /// <summary>#10/#19: `Unknown`/`Failed` ghi mã + lý do; hãng từ chối không đổi số tiền của yêu cầu.</summary>
    [Theory]
    [InlineData(CodAdjustmentStatus.Requested)]
    [InlineData(CodAdjustmentStatus.OtpSent)]
    public void BR11_MarkUnknown_va_Fail_ghi_ma_va_ly_do(CodAdjustmentStatus tu)
    {
        var treo = O(tu);
        treo.MarkUnknown(ShippingHubErrorCodes.CodAdjustStateUnknown, "timeout");
        Assert.Equal((CodAdjustmentStatus.Unknown, "eCommerce:Shipping:0309", "timeout"), (treo.Status, treo.FailureCode, treo.FailureReason));

        var hong = O(tu);
        hong.Fail(ShippingHubErrorCodes.CodChangeNotPermitted, "tu choi");
        Assert.Equal((CodAdjustmentStatus.Failed, "eCommerce:Shipping:0302", "tu choi", null), (hong.Status, hong.FailureCode, hong.FailureReason, hong.ConfirmedAtUtc));
    }

    [Theory]
    [InlineData(CodAdjustmentStatus.OtpSent)]
    [InlineData(CodAdjustmentStatus.OtpFailed)]
    public void BR05_qua_han_OTP_khong_duoc_nhap__chi_dong_duoc_khi_da_qua_han(CodAdjustmentStatus s)
    {
        var y = O(s);
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.ExpireOtp(T0.AddSeconds(300), 5))); // chưa quá hạn ⇒ không được đóng
        Assert.Equal("eCommerce:Shipping:0303", Ma(() => y.BeginOtpAttempt(T0.AddSeconds(301), 5)));
        Assert.Equal(s, y.Status);
        y.ExpireOtp(T0.AddSeconds(301), 5);
        Assert.Equal(CodAdjustmentStatus.OtpExpired, y.Status);
    }

    /// <summary>BR-10: `Confirmed` đòi số ĐỌC LẠI = số mới; hãng cần OTP mà nhảy thẳng từ `Requested` ⇒ `0302` (BR-03).</summary>
    [Fact]
    public void BR10_Confirm_chi_khi_doc_lai_khop_va_khong_bo_qua_OTP()
    {
        var y = O(CodAdjustmentStatus.OtpSent);
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => y.Confirm(250_000, T0)));
        Assert.Equal((CodAdjustmentStatus.OtpSent, null), (y.Status, y.ConfirmedAtUtc));
        y.Confirm(350_000, T0);
        Assert.Equal((CodAdjustmentStatus.Confirmed, (DateTime?)T0), (y.Status, y.ConfirmedAtUtc));

        Assert.Equal("eCommerce:Shipping:0302", Ma(() => YeuCau(otp: true).Confirm(350_000, T0)));
        var motBuoc = YeuCau(otp: false);
        motBuoc.Confirm(350_000, T0);
        Assert.Equal(CodAdjustmentStatus.Confirmed, motBuoc.Status);

        var treo = O(CodAdjustmentStatus.Unknown); // #12: đối soát thấy số mới
        treo.Confirm(350_000, T0);
        Assert.Equal((CodAdjustmentStatus.Confirmed, null), (treo.Status, treo.FailureCode));
    }

    [Fact]
    public void BR11_CloseUnknown_chi_tu_Unknown_ghi_nguoi_dong__Requested_OtpSent_NEM_0302()
    {
        var nguoi = Guid.NewGuid();
        var y = O(CodAdjustmentStatus.Unknown);
        Assert.Equal("eCommerce:Shipping:0312", Ma(() => y.CloseUnknown(nguoi, "ngan", T0)));
        y.CloseUnknown(nguoi, LyDo, T0);
        Assert.Equal((CodAdjustmentStatus.Failed, (Guid?)nguoi, (DateTime?)T0, LyDo), (y.Status, y.ClosedBy, y.ClosedAtUtc, y.FailureReason));

        Assert.Equal("eCommerce:Shipping:0302", Ma(() => O(CodAdjustmentStatus.Requested).CloseUnknown(nguoi, LyDo, T0)));
        Assert.Equal("eCommerce:Shipping:0302", Ma(() => O(CodAdjustmentStatus.OtpSent).CloseUnknown(nguoi, LyDo, T0)));
    }

    /// <summary>BR-04 + append-only: entity không có thuộc tính/tham số mang giá trị OTP; mọi setter không công khai.</summary>
    [Fact]
    public void BR04_entity_khong_co_cho_chua_OTP_va_khong_setter_cong_khai()
    {
        var choPhep = new[] { "RequiresOtp", "OtpSentAtUtc", "OtpExpiresAtUtc", "OtpAttemptCount" };
        var props = typeof(ShipmentCodAdjustment).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        Assert.Equal(choPhep.OrderBy(x => x), props.Select(p => p.Name).Where(n => n.Contains("Otp", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x));
        var thamSo = typeof(ShipmentCodAdjustment).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(m => m.GetParameters());
        Assert.DoesNotContain(thamSo, p => p.ParameterType == typeof(string) && p.Name!.Contains("otp", StringComparison.OrdinalIgnoreCase));
        foreach (var t in new[] { typeof(ShipmentCodAdjustment), typeof(ShipmentCodRecord) })
            Assert.All(t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), p => Assert.False(p.SetMethod?.IsPublic ?? false, $"{t.Name}.{p.Name}"));
    }

    // ═════════════════════════ ShipmentCodRecord (§3.3) ═════════════════════════

    private static Shipment VanDon(ShipmentStatus st = ShipmentStatus.InTransit, bool xacNhan = false, decimal cod = 300_000m)
    {
        var don = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), Guid.NewGuid(), don, "DH-1", 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(don, 1), cod, "VND", T0);
        DatVanDon(s, st, xacNhan);
        return s;
    }

    private static void DatVanDon(Shipment s, ShipmentStatus st, bool xacNhan)
    {
        typeof(Shipment).GetProperty(nameof(Shipment.Status))!.SetValue(s, st);
        typeof(Shipment).GetProperty(nameof(Shipment.ConfirmedAtUtc))!.SetValue(s, xacNhan ? T0.AddHours(5) : null);
    }

    private static bool Khop(ShipmentCodRecord r, Shipment s, long khai = 300_000, long so = 300_000, string tien = "VND", Guid? dong = null)
        => r.GhiNhanDongDoiSoatKhop(dong ?? Guid.NewGuid(), T0, khai, so, tien, s);

    [Theory]
    [InlineData(ShipmentStatus.Created, ShipmentCodRecordStatus.Pending)]
    [InlineData(ShipmentStatus.Delivered, ShipmentCodRecordStatus.Pending)]
    [InlineData(ShipmentStatus.Cancelled, ShipmentCodRecordStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returned, ShipmentCodRecordStatus.Cancelled)]
    public void Dong_COD_moi_lay_so_tu_van_don(ShipmentStatus st, ShipmentCodRecordStatus mong)
    {
        var s = VanDon(st);
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        Assert.Equal((s.TenantId, s.Id, s.OrderId, 300_000m, "VND", mong), (r.TenantId, r.ShipmentId, r.OrderId, r.Amount, r.Currency, r.Status));
        Assert.Null(r.ReconLineId);
    }

    /// <summary>TC-63 (a) qua hàm miền: khớp TRƯỚC khi vận đơn xác nhận ⇒ giữ `Pending`, không ném; xác nhận xong ⇒ `Collected` đúng một lần, `CollectedAtUtc = ReconMatchedAtUtc`.</summary>
    [Fact]
    public void TC63a_khop_truoc_xac_nhan_giu_Pending_roi_Collected_dung_mot_lan()
    {
        var s = VanDon();
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        var dong = Guid.NewGuid();
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s));
        Assert.False(Khop(r, s, dong: dong));
        Assert.Equal((ShipmentCodRecordStatus.Pending, (Guid?)dong, (DateTime?)T0), (r.Status, r.ReconLineId, r.ReconMatchedAtUtc));

        DatVanDon(s, ShipmentStatus.Delivered, xacNhan: false);
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s)); // Delivered nhưng chưa xác nhận (BR-004) ⇒ chưa thu
        DatVanDon(s, ShipmentStatus.InTransit, xacNhan: true);
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s));
        DatVanDon(s, ShipmentStatus.Delivered, xacNhan: true);
        Assert.True(r.DanhGiaLaiKhiVanDonXacNhan(s));
        Assert.Equal((ShipmentCodRecordStatus.Collected, r.ReconMatchedAtUtc), (r.Status, r.CollectedAtUtc));
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s)); // không báo lần hai ⇒ không ETO thứ hai
        Assert.False(Khop(r, s));                      // (g) batch Version + 1: no-op, giữ dòng cũ
        Assert.Equal(dong, r.ReconLineId);
    }

    /// <summary>BR-14: vận đơn `Delivered` đã xác nhận mà CHƯA có dòng `REC-003` khớp ⇒ không `Collected`; có dòng khớp ⇒ chuyển ngay trong cùng lời gọi.</summary>
    [Fact]
    public void BR14_khong_co_dong_doi_soat_thi_khong_Collected()
    {
        var s = VanDon(ShipmentStatus.Delivered, xacNhan: true);
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s));
        Assert.Equal(ShipmentCodRecordStatus.Pending, r.Status);
        Assert.True(Khop(r, s));
    }

    [Theory]
    [InlineData(290_000, 300_000, "VND")] // TC-63 (c)
    [InlineData(300_000, 290_000, "VND")] // D-564 (7): so CẢ HAI số
    [InlineData(300_001, 300_000, "VND")] // TC-06: lệch 1 đồng
    [InlineData(300_000, 300_000, "USD")]
    public void TC63c_lech_so_hoac_loai_tien_NEM_0310_khong_doi_cot(long khai, long so, string tien)
    {
        var s = VanDon(ShipmentStatus.Delivered, xacNhan: true);
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        var truoc = Chup(r);
        Assert.Equal("eCommerce:Shipping:0310", Ma(() => Khop(r, s, khai, so, tien)));
        Assert.Equal(truoc, Chup(r));
    }

    [Fact]
    public void TC63d_dong_Cancelled_hap_thu_NEM_0310()
    {
        var s = VanDon(ShipmentStatus.Cancelled);
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        Assert.Equal("eCommerce:Shipping:0310", Ma(() => Khop(r, s)));
        Assert.Equal("eCommerce:Shipping:0310", Ma(() => r.HuyTheoVanDon(s)));
        Assert.False(r.CapNhatAmountKhiDoiCod(1m));
        Assert.Equal(300_000m, r.Amount);
    }

    /// <summary>TC-63 (f): đổi COD sau khi đã khớp ⇒ bỏ dòng khớp cũ ⇒ vận đơn xác nhận cũng KHÔNG `Collected`.</summary>
    [Fact]
    public void TC63f_doi_COD_bo_dong_doi_soat_cu()
    {
        var s = VanDon();
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        Khop(r, s);
        Assert.Equal("eCommerce:Shipping:0111", Ma(() => r.CapNhatAmountKhiDoiCod(250_000.5m)));
        Assert.True(r.CapNhatAmountKhiDoiCod(250_000m));
        Assert.Equal((250_000m, null, null), (r.Amount, r.ReconLineId, r.ReconMatchedAtUtc));
        DatVanDon(s, ShipmentStatus.Delivered, xacNhan: true);
        Assert.False(r.DanhGiaLaiKhiVanDonXacNhan(s));
    }

    [Fact]
    public void HuyTheoVanDon_chi_khi_van_don_huy_hoan__dong_da_thu_khong_doi_duoc_so()
    {
        var s = VanDon();
        var r = new ShipmentCodRecord(Guid.NewGuid(), s);
        Assert.Equal("eCommerce:Shipping:0310", Ma(() => r.HuyTheoVanDon(s)));
        DatVanDon(s, ShipmentStatus.Returned, xacNhan: true);
        r.HuyTheoVanDon(s);
        Assert.Equal(ShipmentCodRecordStatus.Cancelled, r.Status);
        Assert.Throws<ArgumentException>(() => r.HuyTheoVanDon(VanDon())); // vận đơn khác

        var d = VanDon(ShipmentStatus.Delivered, xacNhan: true);
        var thu = new ShipmentCodRecord(Guid.NewGuid(), d);
        Assert.True(Khop(thu, d));
        Assert.False(thu.CapNhatAmountKhiDoiCod(1m)); // ⇒ bên gọi ghi AmountMismatch
        Assert.Equal(300_000m, thu.Amount);
        Assert.Equal("eCommerce:Shipping:0310", Ma(() => thu.HuyTheoVanDon(d)));
    }

    // ═════════════════════════ TC-06 / TC-33 / TC-41 ═════════════════════════

    /// <summary>TC-06: tiền so bằng SỐ NGUYÊN ĐỒNG — khác scale là bằng nhau, lệch 1 đồng là lệch (phần ghi `Discrepancy` thuộc `W28-2c`/`2d`).</summary>
    [Fact]
    public void TC06_so_tien_theo_so_nguyen_dong()
    {
        Assert.Equal(ShippingMoney.ToVndMinorUnits(350_000.0m), ShippingMoney.ToVndMinorUnits(350_000.00m));
        Assert.NotEqual(ShippingMoney.ToVndMinorUnits(350_000m), ShippingMoney.ToVndMinorUnits(349_999m));
        Assert.False(ShipmentCodComparer.IsMismatch(Money.Vnd(350_000.0m), Money.Vnd(350_000.00m)));
        Assert.True(ShipmentCodComparer.IsMismatch(Money.Vnd(350_000m), Money.Vnd(349_999m)));
        var y = YeuCau(moi: 350_000.00m);
        y.MarkOtpSent(T0, 300);
        y.Confirm(ShippingMoney.ToVndMinorUnits(350_000.0m), T0);
        Assert.Equal(CodAdjustmentStatus.Confirmed, y.Status);
    }

    private static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }

    /// <summary>(tệp, mã đã bỏ dòng chú thích) của mọi `.cs` dưới <paramref name="goc"/>.</summary>
    private static List<(string Tep, string Ma)> MaNguon(params string[] goc)
        => Directory.GetFiles(Path.Combine([GocRepo(), .. goc]), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Replace('\\', '/').Contains("/obj/", StringComparison.Ordinal) && !f.Replace('\\', '/').Contains("/bin/", StringComparison.Ordinal))
            .Select(f => (Path.GetFileName(f), string.Join('\n', File.ReadAllLines(f).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)))))
            .ToList();

    /// <summary>TC-33 (BR-17): 0 literal `eCommerce:Shipping:*` ngoài `ShippingHubErrorCodes`; 0 mã Shipping ở `eCommerceConsts`; mỗi mã `0301`–`0315` khai đúng 1 lần và có đúng 1 `options.Map` ở Host; 0 dải cũ.</summary>
    [Fact]
    public void TC33_ma_loi_chi_o_ShippingHubErrorCodes_va_moi_ma_03xx_duoc_map_o_Host()
    {
        var module = MaNguon("modules", "ShippingHub");
        Assert.True(module.Count > 50, "quét rỗng");
        Assert.Equal(["ShippingHubErrorCodes.cs"], module.Where(x => x.Ma.Contains("\"eCommerce:Shipping:", StringComparison.Ordinal)).Select(x => x.Tep));
        Assert.DoesNotContain(MaNguon("src", "eCommerce.Domain.Shared"), x => x.Ma.Contains("eCommerce:Shipping:", StringComparison.Ordinal));

        var khai = module.Single(x => x.Tep == "ShippingHubErrorCodes.cs").Ma;
        var host = MaNguon("src", "eCommerce.HttpApi.Host").Single(x => x.Tep == "eCommerceHttpApiHostModule.cs").Ma;
        var hang = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).ToDictionary(f => (string)f.GetRawConstantValue()!, f => f.Name);
        foreach (var ma in Enumerable.Range(1, 15).Select(i => $"eCommerce:Shipping:03{i:00}"))
        {
            Assert.Single(Regex.Matches(khai, Regex.Escape($"\"{ma}\"")));
            Assert.Single(Regex.Matches(host, $@"options\.Map\([\w.]*ShippingHubErrorCodes\.{hang[ma]},"));
        }

        Assert.DoesNotMatch(@"eCommerce:Shipping:00\d\d", khai); // dải cũ 0004/0007/0016–0025
        var cod = module.Where(x => x.Tep.Contains("Cod", StringComparison.Ordinal) && x.Tep != "ShippingHubErrorCodes.cs").ToList();
        Assert.True(cod.Count >= 4, "quét rỗng luồng COD");
        Assert.DoesNotContain(cod, x => x.Ma.Contains("WebhookNotConfigured", StringComparison.Ordinal));
    }

    /// <summary>TC-41 (BR-09): ĐÚNG MỘT hàm `decimal → long` (`ShippingMoney.ToVndMinorUnits`) trong module + Kernel (mọi method, kể cả private); 0 làm tròn/ép `long` trong mã COD.</summary>
    [Fact]
    public void TC41_dung_mot_ham_decimal_sang_long()
    {
        var ham = ShippingHubModuleKienTrucTests.NamAssembly.Append(typeof(Money).Assembly)
            .SelectMany(a => a.GetTypes())
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.ReturnType == typeof(long) && m.GetParameters().Any(p => p.ParameterType == typeof(decimal) || p.ParameterType == typeof(Money)))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}").ToList();
        Assert.Equal(["ShippingMoney.ToVndMinorUnits"], ham);

        var cod = MaNguon("modules", "ShippingHub").Where(x => x.Tep.Contains("Cod", StringComparison.Ordinal)).ToList();
        Assert.True(cod.Count >= 4, "quét rỗng");
        foreach (var (tep, ma) in cod)
            Assert.False(Regex.IsMatch(ma, @"IRoundingPolicy|\.Round\(|\(long\)|ToInt64|\b(double|float)\b"), $"{tep}: làm tròn/ép kiểu tiền ngoài ShippingMoney.ToVndMinorUnits");
    }
}

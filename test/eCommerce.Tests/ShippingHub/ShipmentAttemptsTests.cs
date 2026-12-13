using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2d` (phiên `N237`, vai `qa`) — <see cref="ShipmentAttempts"/> theo <b>(b)</b> của <c>D-109</c> (4) (KHÔNG theo (a′) của <c>D-511</c> — còn ĐỀ XUẤT):
/// <c>ChacChanHangChuaTao</c> · <c>JobDuocNhat</c> (§3.2 #5, Q15 <c>D-114</c>) · <c>SubmitFailedLaHapThu</c>/<c>ChoPhepTaoGenerationMoi</c> (§3.2 #1, <c>0108</c>).
/// Mọi ca "(b) ≠ (a′)" được đánh dấu để khi người chốt chuyển (a′) thì CHỈ các ca đó phải đổi cùng một vị từ.
/// Cộng test quét kiến trúc: <c>ShipmentAttemptResult.Rejected</c> chỉ xuất hiện ở <c>ShipmentAttempts.cs</c> + <c>ShipmentFailureMapper.cs</c> trong <c>modules/ShippingHub</c>.
/// </summary>
public class ShipmentAttemptsTests
{
    private const ShipmentAttemptResult Rej = ShipmentAttemptResult.Rejected;
    private const ShipmentAttemptResult Tra = ShipmentAttemptResult.TransientFailure;

    private static readonly ShipmentAttemptResult[] KhongCoAttempt = Array.Empty<ShipmentAttemptResult>();

    // ═════════════════════════ ChacChanHangChuaTao ═════════════════════════

    public static TheoryData<ShipmentAttemptResult[], bool> CacTapAttempt => new()
    {
        { Array.Empty<ShipmentAttemptResult>(), false },
        { new[] { Rej }, true },
        { new[] { Rej, Rej, Rej }, true },
        { new[] { Tra, Rej }, false },
        { new[] { Rej, Tra }, false },
        { new[] { Tra }, false },
        { new[] { ShipmentAttemptResult.Created }, false },
        { new[] { ShipmentAttemptResult.DuplicateIgnored }, false },
        { new[] { ShipmentAttemptResult.Cancelled }, false },
        { new[] { Rej, Rej, ShipmentAttemptResult.Cancelled }, false },
    };

    [Theory]
    [MemberData(nameof(CacTapAttempt))]
    public void D109_4_ChacChanHangChuaTao_chi_true_khi_co_it_nhat_1_attempt_va_MOI_attempt_la_Rejected(ShipmentAttemptResult[] attempts, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentAttempts.ChacChanHangChuaTao(attempts));

    [Fact]
    public void D109_4_ChacChanHangChuaTao_null_NEM_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => ShipmentAttempts.ChacChanHangChuaTao(null!));

    // ═════════════════════════ JobDuocNhat — (b) ═════════════════════════

    [Fact]
    public void JobDuocNhat_b_chi_SubmitFailed_duoi_tran_duoc_nhat_moi_trang_thai_khac_khong()
    {
        foreach (var status in Enum.GetValues<ShipmentStatus>())
        {
            var duocNhat = ShipmentAttempts.JobDuocNhat(status, submitAttemptCount: 1, maxAttempts: 5, new[] { Tra });
            Assert.Equal(status == ShipmentStatus.SubmitFailed, duocNhat);
        }
    }

    [Fact]
    public void Q15_D114_Draft_KHONG_bao_gio_duoc_job_nhat_ke_ca_count_0()
        => Assert.False(ShipmentAttempts.JobDuocNhat(ShipmentStatus.Draft, 0, 5, KhongCoAttempt));

    [Theory]
    [InlineData(0, 5, true)]
    [InlineData(4, 5, true)]
    [InlineData(5, 5, false)]
    [InlineData(6, 5, false)]
    [InlineData(1, 1, false)]
    public void JobDuocNhat_b_bien_tran_count_nho_hon_max_moi_duoc_nhat(int count, int max, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, count, max, new[] { Tra }));

    [Fact]
    public void D511_b_JobDuocNhat_van_nhat_vận_don_moi_attempt_la_Rejected_duoi_tran_day_la_diem_KHAC_a_phay()
    {
        // (b): KHÔNG lọc !ChacChanHangChuaTao ⇒ [Rejected] dưới trần VẪN được nhặt. Chuyển (a′) ⇒ ca này đổi thành false (sửa MỘT vị từ).
        Assert.True(ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 1, 5, new[] { Rej }));
        Assert.True(ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 2, 5, new[] { Rej, Rej }));
    }

    [Fact]
    public void JobDuocNhat_attempts_null_NEM_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 1, 5, null!));

    // ═════════════════════════ SubmitFailedLaHapThu — (b) ═════════════════════════

    [Theory]
    [InlineData(5, 5, true, false, true)]    // vượt trần + chắc chắn chưa tạo
    [InlineData(5, 5, false, true, true)]    // vượt trần + tra hãng xác nhận không có
    [InlineData(5, 5, true, true, true)]
    [InlineData(5, 5, false, false, false)]  // vượt trần nhưng chưa rõ ⇒ KHÔNG hấp thụ ⇒ 0108
    [InlineData(7, 5, false, false, false)]
    [InlineData(7, 5, true, false, true)]
    public void D109_4_SubmitFailedLaHapThu_b_vuot_tran_VA_(int count, int max, bool toanRejected, bool traHangKhongCo, bool mongDoi)
    {
        var attempts = toanRejected ? new[] { Rej, Rej } : new[] { Tra, Rej };

        Assert.Equal(mongDoi, ShipmentAttempts.SubmitFailedLaHapThu(count, max, attempts, traHangKhongCo));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 5)]
    [InlineData(4, 5)]
    public void D511_b_SubmitFailedLaHapThu_DUOI_tran_luon_false_ke_ca_toan_Rejected_va_tra_hang_khong_co_day_la_diem_KHAC_a_phay(int count, int max)
    {
        // (b): chưa vượt trần ⇒ KHÔNG hấp thụ, dù chắc chắn hãng chưa tạo. (a′) sẽ cho true với [Rejected].
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(count, max, new[] { Rej }, traHangXacNhanKhongCo: false));
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(count, max, new[] { Rej }, traHangXacNhanKhongCo: true));
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(count, max, KhongCoAttempt, traHangXacNhanKhongCo: true));
    }

    [Fact]
    public void D109_4_SubmitFailedLaHapThu_vuot_tran_attempt_rong_chi_hap_thu_neu_tra_hang_xac_nhan_khong_co()
    {
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(5, 5, KhongCoAttempt, traHangXacNhanKhongCo: false));
        Assert.True(ShipmentAttempts.SubmitFailedLaHapThu(5, 5, KhongCoAttempt, traHangXacNhanKhongCo: true));
    }

    // ═════════════════════════ ChoPhepTaoGenerationMoi — §3.2 #1 ═════════════════════════

    [Fact]
    public void BR022_ChoPhepTaoGenerationMoi_Cancelled_luon_duoc_moi_trang_thai_khac_ngoai_SubmitFailed_khong()
    {
        foreach (var status in Enum.GetValues<ShipmentStatus>().Where(s => s != ShipmentStatus.SubmitFailed))
        {
            var mongDoi = status == ShipmentStatus.Cancelled;
            // thử cả tổ hợp "thuận lợi nhất" (vượt trần, toàn Rejected, tra hãng không có) — chỉ Cancelled mới true
            Assert.Equal(mongDoi, ShipmentAttempts.ChoPhepTaoGenerationMoi(status, 99, 5, new[] { Rej }, traHangXacNhanKhongCo: true));
            Assert.Equal(mongDoi, ShipmentAttempts.ChoPhepTaoGenerationMoi(status, 0, 5, KhongCoAttempt, traHangXacNhanKhongCo: false));
        }
    }

    [Theory]
    [InlineData(5, 5, true, false, true)]
    [InlineData(5, 5, false, true, true)]
    [InlineData(5, 5, false, false, false)]   // ⇒ bên gọi NÉM 0108 (VanDonCuChuaRoKetQua)
    [InlineData(2, 5, true, true, false)]     // (b): dưới trần ⇒ chưa hấp thụ
    public void BR022_ChoPhepTaoGenerationMoi_SubmitFailed_uy_quyen_dung_cho_SubmitFailedLaHapThu(int count, int max, bool toanRejected, bool traHangKhongCo, bool mongDoi)
    {
        var attempts = toanRejected ? new[] { Rej } : new[] { Tra };

        Assert.Equal(mongDoi, ShipmentAttempts.ChoPhepTaoGenerationMoi(ShipmentStatus.SubmitFailed, count, max, attempts, traHangKhongCo));
        Assert.Equal(ShipmentAttempts.SubmitFailedLaHapThu(count, max, attempts, traHangKhongCo),
            ShipmentAttempts.ChoPhepTaoGenerationMoi(ShipmentStatus.SubmitFailed, count, max, attempts, traHangKhongCo));
    }

    // ═════════════════════════ Test kiến trúc/quét: "CHỖ DUY NHẤT" của D-511 ═════════════════════════

    [Fact]
    public void D511_ShipmentAttemptResult_Rejected_chi_xuat_hien_o_ShipmentAttempts_va_ShipmentFailureMapper_trong_modules_ShippingHub()
    {
        var goc = ShippingHubHamThuanTests.GocRepo();
        var thuMuc = Path.Combine(goc, "modules", "ShippingHub");
        var cacTep = Directory.EnumerateFiles(thuMuc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.True(cacTep.Count > 20, $"quét phải thấy nhiều tệp .cs của module (thấy {cacTep.Count}) — chống quét rỗng");

        // Bỏ dòng chú thích (//, ///) — chỉ đếm MÃ. Khớp `ShipmentAttemptResult.Rejected` hoặc `Rejected` đứng một mình trong switch/so sánh enum.
        var mau = new Regex(@"\bShipmentAttemptResult\s*\.\s*Rejected\b", RegexOptions.CultureInvariant);
        var viPham = new List<string>();
        var coTrongChoDuocPhep = new HashSet<string>();
        foreach (var tep in cacTep)
        {
            var ten = Path.GetFileName(tep);
            var dem = File.ReadAllLines(tep).Count(d => !d.TrimStart().StartsWith("//", StringComparison.Ordinal) && mau.IsMatch(d));
            if (dem == 0)
                continue;

            if (ten is "ShipmentAttempts.cs" or "ShipmentFailureMapper.cs")
                coTrongChoDuocPhep.Add(ten);
            else if (ten != "ShipmentEnums.cs")
                viPham.Add($"{ten} ({dem})");
        }

        Assert.True(viPham.Count == 0, "ShipmentAttemptResult.Rejected lọt ra ngoài chỗ duy nhất: " + string.Join(", ", viPham));
        Assert.Contains("ShipmentAttempts.cs", coTrongChoDuocPhep);
        Assert.Contains("ShipmentFailureMapper.cs", coTrongChoDuocPhep);
    }
}

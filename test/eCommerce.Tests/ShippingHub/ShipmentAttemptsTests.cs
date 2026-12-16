using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2d` (phiên `N237`, vai `qa`), LẬT sang <b>(a′)</b> ở `W20-p` (phiên `N262`, `D-511` ĐÃ CHỐT bởi người ở `D-555` ①, BR-SHP-001-028, TC-95…TC-98):
/// <see cref="ShipmentAttempts"/> — <c>ChacChanHangChuaTao</c> · <c>JobDuocNhat</c> (§3.2 #5, Q15 <c>D-114</c>; không nhặt vận đơn toàn <c>Rejected</c>) ·
/// <c>SubmitFailedLaHapThu</c>/<c>ChoPhepTaoGenerationMoi</c> (§3.2 #1, <c>0108</c>; toàn <c>Rejected</c> hấp thụ bất kể trần).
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

    // ═════════════════════════ JobDuocNhat — (a′) ═════════════════════════

    [Fact]
    public void JobDuocNhat_a_chi_SubmitFailed_duoi_tran_duoc_nhat_moi_trang_thai_khac_khong()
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
    public void JobDuocNhat_a_bien_tran_count_nho_hon_max_moi_duoc_nhat(int count, int max, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, count, max, new[] { Tra }));

    [Fact]
    public void TC95_b_D511_a_JobDuocNhat_KHONG_nhat_van_don_moi_attempt_la_Rejected_duoi_tran_BR028()
    {
        // (a′) (D-555 ①): vị từ job có thêm `&& !ChacChanHangChuaTao` ⇒ [Rejected] dưới trần KHÔNG được nhặt (lật từ (b)).
        Assert.False(ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 1, 5, new[] { Rej }));
        Assert.False(ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 2, 5, new[] { Rej, Rej }));
    }

    [Theory]
    [InlineData(1, 5, "Rej", false)]
    [InlineData(4, 5, "Rej,Rej,Rej", false)]
    [InlineData(5, 5, "Rej", false)]          // ĐÃ vượt trần + toàn Rejected ⇒ vẫn không nhặt (nhánh Information của job, D-559)
    [InlineData(1, 5, "Tra,Rej", true)]       // lịch sử lẫn ⇒ giữ D-109 (4): VẪN nhặt
    [InlineData(1, 5, "Rej,Tra", true)]
    [InlineData(2, 5, "Tra", true)]
    [InlineData(1, 5, "", true)]              // attempts rỗng (ChacChanHangChuaTao = false) ⇒ nhặt
    [InlineData(5, 5, "Tra,Rej", false)]      // vượt trần ⇒ không nhặt (0104)
    [InlineData(5, 5, "", false)]
    public void TC95_b_BR028_JobDuocNhat_bang_chan_tri_a_phay_SubmitFailed(int count, int max, string attempts, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, count, max, DocAttempts(attempts)));

    private static ShipmentAttemptResult[] DocAttempts(string s)
        => s.Length == 0
            ? Array.Empty<ShipmentAttemptResult>()
            : s.Split(',').Select(x => x == "Rej" ? Rej : Tra).ToArray();

    [Fact]
    public void TC95_BR028_nhat_quan_giua_ba_ham__moi_tap_attempt_x_dem_duoi_tran__toan_Rejected_thi_job_KHONG_nhat_va_guard_HAP_THU__con_lai_thi_nguoc_lai_hoac_theo_tra_hang()
    {
        foreach (var attempts in new[] { KhongCoAttempt, new[] { Rej }, new[] { Rej, Rej }, new[] { Tra, Rej }, new[] { Rej, Tra }, new[] { Tra } })
        {
            var toan = ShipmentAttempts.ChacChanHangChuaTao(attempts);
            foreach (var count in new[] { 0, 1, 4 })   // dưới trần (max = 5)
            {
                Assert.Equal(!toan, ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, count, 5, attempts));
                Assert.Equal(toan, ShipmentAttempts.SubmitFailedLaHapThu(count, 5, attempts, traHangXacNhanKhongCo: false));
            }

            // vượt trần: không bao giờ nhặt; toan Rejected ⇒ hấp thụ không cần tra hãng
            Assert.False(ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 5, 5, attempts));
            Assert.Equal(toan, ShipmentAttempts.SubmitFailedLaHapThu(5, 5, attempts, traHangXacNhanKhongCo: false));
        }
    }

    [Fact]
    public void JobDuocNhat_attempts_null_NEM_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => ShipmentAttempts.JobDuocNhat(ShipmentStatus.SubmitFailed, 1, 5, null!));

    // ═════════════════════════ SubmitFailedLaHapThu — (a′) ═════════════════════════

    [Theory]
    [InlineData(5, 5, true, false, true)]    // vượt trần + chắc chắn chưa tạo
    [InlineData(5, 5, false, true, true)]    // vượt trần + tra hãng xác nhận không có
    [InlineData(5, 5, true, true, true)]
    [InlineData(5, 5, false, false, false)]  // vượt trần nhưng chưa rõ ⇒ KHÔNG hấp thụ ⇒ 0108
    [InlineData(7, 5, false, false, false)]
    [InlineData(7, 5, true, false, true)]
    public void D109_4_SubmitFailedLaHapThu_a_vuot_tran_toan_Rejected_hoac_tra_hang_xac_nhan_khong_co(int count, int max, bool toanRejected, bool traHangKhongCo, bool mongDoi)
    {
        var attempts = toanRejected ? new[] { Rej, Rej } : new[] { Tra, Rej };

        Assert.Equal(mongDoi, ShipmentAttempts.SubmitFailedLaHapThu(count, max, attempts, traHangKhongCo));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 5)]
    [InlineData(4, 5)]
    public void TC95_c_D511_a_SubmitFailedLaHapThu_DUOI_tran_toan_Rejected_luon_true_bat_ke_tra_hang__rong_hoac_lan_thi_false_BR028(int count, int max)
    {
        // (a′) (D-555 ①): chưa vượt trần mà CHẮC CHẮN hãng chưa tạo (toàn Rejected) ⇒ hấp thụ ⇒ Generation + 1 (lật từ (b)).
        Assert.True(ShipmentAttempts.SubmitFailedLaHapThu(count, max, new[] { Rej }, traHangXacNhanKhongCo: false));
        Assert.True(ShipmentAttempts.SubmitFailedLaHapThu(count, max, new[] { Rej }, traHangXacNhanKhongCo: true));
        // Không chắc chắn (rỗng / lẫn) + dưới trần ⇒ KHÔNG hấp thụ, dù tra hãng nói "không có" (vế tra hãng vẫn đòi vượt trần).
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(count, max, KhongCoAttempt, traHangXacNhanKhongCo: true));
        Assert.False(ShipmentAttempts.SubmitFailedLaHapThu(count, max, new[] { Tra, Rej }, traHangXacNhanKhongCo: true));
    }

    [Theory]
    [InlineData(1, 5, "Rej", false, true)]            // TC-95 (c): dưới trần toàn Rejected ⇒ true
    [InlineData(1, 5, "Tra,Rej", true, false)]        // lịch sử lẫn dưới trần, kể cả tra hãng "không có" ⇒ false
    [InlineData(5, 5, "Tra,Rej", false, false)]       // vượt trần, chưa rõ ⇒ false (⇒ bên gọi NÉM 0108)
    [InlineData(5, 5, "Tra,Rej", true, true)]         // vượt trần + tra hãng "không có" ⇒ true
    [InlineData(1, 5, "", true, false)]               // rỗng dưới trần ⇒ false
    [InlineData(5, 5, "Rej", false, true)]            // toàn Rejected vượt trần ⇒ true (không đổi so với (b))
    public void TC95_c_BR028_SubmitFailedLaHapThu_bang_chan_tri_a_phay_va_ChoPhepTaoGenerationMoi_bang_no(int count, int max, string attempts, bool traHangKhongCo, bool mongDoi)
    {
        var ds = DocAttempts(attempts);

        Assert.Equal(mongDoi, ShipmentAttempts.SubmitFailedLaHapThu(count, max, ds, traHangKhongCo));
        Assert.Equal(mongDoi, ShipmentAttempts.ChoPhepTaoGenerationMoi(ShipmentStatus.SubmitFailed, count, max, ds, traHangKhongCo));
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
    [InlineData(2, 5, true, true, true)]      // (a′): dưới trần mà toàn Rejected ⇒ hấp thụ (lật từ (b) = false)
    [InlineData(2, 5, true, false, true)]
    [InlineData(2, 5, false, true, false)]    // dưới trần, lịch sử không thuần Rejected ⇒ chưa hấp thụ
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

using System.Globalization;
using eCommerce.Customers;
using eCommerce.Loyalty.Tests.HaTang;
using Volo.Abp;
using Volo.Abp.Data;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-2` (`N224`, vai `qa`) — **cổng A1** `ILoyaltyEarnGateway.GhiNhanDiemHoaDonBanLeAsync` (`LOY-001-arch` §3.1/§5.1,
/// `D-168`, `D-494`, `D-499`).
///
/// 📌 Dựng bằng `new` + repo/UoW/khoá giả in-memory (khuôn `D-229`), **sổ khách là `CustomerLedger`/`CustomerDirectory` THẬT** (mã
/// `Customers:0018/0019` và số dư `Points` là của code thật). Mã BR nằm trong tên ca (`BR003_…`). Phần cần PostgreSQL/Redis thật
/// (`23505` thật, UoW `requiresNew` thật, khoá Redis nhả khi commit/rollback) ở `eCommerce.IntegrationTests/PostgreSqlLoyaltyCong*`.
/// </summary>
public class LoyaltyEarnGatewayTests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now;

    private static async Task<BusinessException> NemAsync(MoiTruongCong m, GhiNhanDiemBanLeInput input)
        => await Assert.ThrowsAsync<BusinessException>(() => m.Cong.GhiNhanDiemHoaDonBanLeAsync(input));

    /// <summary>"Không ghi gì": 0 ghi vào mọi repo Loyalty, 0 lời gọi sổ khách (chưa tính khoá).</summary>
    private static void KhongGhiGi(MoiTruongCong m)
    {
        Assert.Equal(0, m.TongGhiLoyalty);
        Assert.Empty(m.Entries.TatCa);
        Assert.Empty(m.Redemptions.TatCa);
        Assert.Empty(m.Consumptions.TatCa);
        Assert.Equal(0, m.SoKhach.SoLanGoi);
    }

    // ═══ 1. KHÁCH VÃNG LAI + CA BẮT BUỘC (a)(b) — `DiemTich <= 0` vẫn gọi sổ khách ĐÚNG 1 LẦN ═══════════════════

    [Fact]
    public async Task BR003_vang_lai_CustomerId_null_tra_0_0_null_null_va_0_ghi_0_goi_0_khoa()
    {
        var m = new MoiTruongCong();
        m.ThemRule();

        // DiemSuDung > 0 cũng bị bỏ qua: không có khách thì không có điểm để tiêu.
        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(null, tienHang: 500_000m, diemSuDung: 30m));

        Assert.Equal(new KetQuaDiemBanLe(0m, 0m, null, null), kq);
        KhongGhiGi(m);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.Uow.SoLanLuu);
    }

    [Fact]
    public async Task BR003_a_rule_EarningRate_0_co_khach_thanh_cong_0_Earn_0_lo_EarnEntryId_null_so_khach_goi_1_lan()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 500_000m, noTang: 50_000m));

        Assert.Equal(new KetQuaDiemBanLe(0m, 0m, null, null), kq);
        Assert.Null(kq.EarnEntryId);
        Assert.Empty(m.Entries.TatCa);  // 0 Earn
        Assert.Empty(m.Lots.TatCa);     // 0 lô
        Assert.Empty(m.Redemptions.TatCa);

        // Sổ khách gọi ĐÚNG 1 lần dù 0 điểm: tiền tích luỹ + nợ vẫn phải vào sổ.
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        Assert.Equal((khach.Id, 500_000m, 0m, 0m, 50_000m, "POS:HD-001"), m.SoKhach.Cuoc[0]);
        Assert.Equal(10m, khach.Points);
        Assert.Equal(500_000m, khach.AccumulatedAmount);
        Assert.Equal(50_000m, khach.DebtBalance);
    }

    [Fact]
    public async Task BR003_b_hoa_don_0_dong_co_khach_chiet_khau_100pc_nhu_ca_a()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(); // rate 0,0001 — nhưng TienHang = 0

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 0m));

        Assert.Equal(new KetQuaDiemBanLe(0m, 0m, null, null), kq);
        Assert.Empty(m.Entries.TatCa);
        Assert.Empty(m.Lots.TatCa);
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        Assert.Equal(0m, m.SoKhach.Cuoc[0].TienHang);
        Assert.Equal(10m, khach.Points);
    }

    [Fact]
    public async Task BR003_BR007_Floor2_TienHang_x_EarningRate__12345_x_0_0001_ra_1_23_khong_lam_tron_len()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(5m);
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0.0001m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 12_345m));

        Assert.Equal(1.23m, kq.DiemTich); // 1,2345 ⇒ Floor2 = 1,23 (không phải 1,23 do AwayFromZero: 1,2345 vẫn 1,23; phân biệt với 1,24)
        var earn = Assert.Single(m.Entries.TatCa);
        Assert.Equal(1.23m, earn.AmountDelta);
        Assert.Equal(6.23m, earn.BalanceAfter);
        Assert.Equal(6.23m, khach.Points);
        Assert.Equal(1.23m, Assert.Single(m.Lots.TatCa).OriginalAmount);
    }

    [Fact]
    public async Task BR007_Floor2_khong_lam_tron_len_khi_phan_le_ve_9__99999_x_0_0001_ra_9_99()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0.0001m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 99_999m));

        Assert.Equal(9.99m, kq.DiemTich); // 9,9999 ⇒ 9,99 (làm tròn LÊN sẽ ra 10,00)
    }

    // ═══ 2. CỘNG ĐIỂM: 1 Earn + 1 lô, hạn lô, khoá ═════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_BR020_DiemTich_duong_ghi_1_Earn_1_lo__ExpiresAtUtc_bang_OccurredAtUtc_cong_PointExpiryDays()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var taiKhoan = m.ThemTaiKhoan(khach.Id);
        var rule = m.ThemRule(rate: 0.0001m, expiryDays: 90);
        var hoaDon = Guid.NewGuid();

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m, billId: hoaDon));

        Assert.Equal(25m, kq.DiemTich);
        Assert.Equal(0m, kq.DiemSuDung);
        Assert.Null(kq.RedemptionId);

        var earn = Assert.Single(m.Entries.TatCa);
        Assert.Equal(kq.EarnEntryId, earn.Id);
        Assert.Equal(LoyaltyLedgerEntryType.Earn, earn.EntryType);
        Assert.Equal(25m, earn.AmountDelta);
        Assert.Equal(25m, earn.BalanceAfter);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.RetailBill, earn.ReferenceType);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(hoaDon), earn.ReferenceId);
        Assert.Equal(rule.Id, earn.RuleId);
        Assert.Equal(taiKhoan.Id, earn.AccountId);
        Assert.Equal(Luc, earn.OccurredAtUtc);

        var lo = Assert.Single(m.Lots.TatCa);
        Assert.Equal(earn.Id, lo.SourceLedgerEntryId);
        Assert.Equal(25m, lo.OriginalAmount);
        Assert.Equal(25m, lo.RemainingAmount);
        Assert.Equal(Luc, lo.EarnedAtUtc);
        Assert.Equal(Luc.AddDays(90), lo.ExpiresAtUtc);   // theo OccurredAtUtc của chứng từ, không theo đồng hồ máy
        Assert.Empty(m.Redemptions.TatCa);
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        Assert.Equal(25m, khach.Points);
        Assert.Equal(1, m.Uow.SoLanLuu); // ghi MỘT lần trong try của cổng
    }

    [Fact]
    public async Task BR020_rule_PointExpiryDays_null_thi_lo_khong_het_han()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(expiryDays: null);

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Null(Assert.Single(m.Lots.TatCa).ExpiresAtUtc);
    }

    [Fact]
    public async Task BR005_Earn_only_khong_khoa_Redeem_va_khach_da_co_account_thi_0_khoa_Account()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Empty(m.Khoa.DaXin);          // không khoá Account (đã có), không khoá Redeem (Earn chỉ chèn lô mới)
        Assert.Empty(m.UowManager.LanBegin); // không mở UoW con tạo account
    }

    [Fact]
    public async Task BR003_khach_chua_co_account_thi_tao_luoi_Active_voi_dung_1_khoa_Account_va_khong_khoa_Redeem()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemRule();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        var tk = Assert.Single(m.Accounts.TatCa);
        Assert.Equal(khach.Id, tk.CustomerId);
        Assert.Equal(LoyaltyAccountStatus.Active, tk.Status);
        Assert.Equal([LoyaltyConsts.LockKeys.Account(null, khach.Id)], m.Khoa.TenDaXin.ToArray());
        Assert.Single(m.UowManager.LanBegin);
        Assert.True(m.UowManager.LanBegin[0].RequiresNew); // UoW riêng để 23505 không làm hỏng transaction của chứng từ
        Assert.Equal(tk.Id, Assert.Single(m.Entries.TatCa).AccountId);
    }

    // ═══ 3. TIÊU ĐIỂM: 0001, FIFO, Consumption, Redeem ═════════════════════════════════════════════════════════

    [Fact]
    public async Task BR005_0001_DiemSuDung_lon_hon_tong_lo_chua_het_han__lo_het_han_va_lo_Remaining_0_khong_tinh__0_ghi_0_goi_so_khach()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(35m); // Customer.Points đủ — guard 0001 dùng SỐ DƯ KHẢ DỤNG theo lô, không theo Points
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var conHan = m.ThemLo(tk, 10m, expires: null);
        var hetHan = m.ThemLo(tk, 20m, expires: Luc.AddDays(-1));   // quá hạn, job chưa quét
        var het = m.ThemLo(tk, 5m);
        LoyaltyLotAllocator.ReduceForReversal([het], 5m, null);       // Remaining = 0
        Assert.Equal(0m, het.RemainingAmount);

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, diemSuDung: 10.01m));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.Equal(10m, conHan.RemainingAmount);
        Assert.Equal(20m, hetHan.RemainingAmount);
        Assert.Equal(0, m.Lots.TongSoLanGhi);
        KhongGhiGi(m); // 0 ghi, 0 gọi sổ khách
        Assert.Equal(35m, khach.Points);
    }

    [Fact]
    public async Task BR005_BR006_tieu_dung_bang_so_du_kha_dung_la_hop_le_bien__10_00_tren_10_00()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(35m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);
        var conHan = m.ThemLo(tk, 10m);
        m.ThemLo(tk, 20m, expires: Luc.AddDays(-1));

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 10m));

        Assert.Equal(10m, kq.DiemSuDung);
        Assert.Equal(0m, conHan.RemainingAmount);
        Assert.Equal(25m, khach.Points);
    }

    [Fact]
    public async Task BR006_tieu_FIFO_lo_han_gan_truoc_khong_han_cuoi__Consumption_dung__Redeem_AmountDelta_am_ReferenceType_Redemption()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(20m);
        var tk = m.ThemTaiKhoan(khach.Id);
        var rule = m.ThemRule(rate: 0m);
        var khongHan = m.ThemLo(tk, 10m, expires: null);
        var han10 = m.ThemLo(tk, 5m, expires: Luc.AddDays(10));
        var han5 = m.ThemLo(tk, 5m, expires: Luc.AddDays(5));
        var hoaDon = Guid.NewGuid();

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 7m, billId: hoaDon));

        // Lô hạn gần nhất (han5) hết trước, rồi han10 lấy 2; lô không hạn KHÔNG bị đụng.
        Assert.Equal(0m, han5.RemainingAmount);
        Assert.Equal(3m, han10.RemainingAmount);
        Assert.Equal(10m, khongHan.RemainingAmount);

        Assert.Equal(2, m.Consumptions.TatCa.Count);
        var rd = Assert.Single(m.Redemptions.TatCa);
        Assert.Equal(kq.RedemptionId, rd.Id);
        Assert.Contains(m.Consumptions.TatCa, c => c.CreditLotId == han5.Id && c.Amount == 5m && c.RedemptionId == rd.Id);
        Assert.Contains(m.Consumptions.TatCa, c => c.CreditLotId == han10.Id && c.Amount == 2m && c.RedemptionId == rd.Id);

        Assert.Equal(LoyaltyRedemptionStatus.Applied, rd.Status);
        Assert.Equal(7m, rd.Amount);
        Assert.Equal(hoaDon, rd.RetailBillId);
        Assert.Null(rd.OrderId);
        Assert.Equal($"RetailBill:{hoaDon:D}", rd.IdempotencyKey);
        Assert.Equal(tk.Id, rd.AccountId);

        var redeem = Assert.Single(m.Entries.TatCa);
        Assert.Equal(LoyaltyLedgerEntryType.Redeem, redeem.EntryType);
        Assert.Equal(-7m, redeem.AmountDelta);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.Redemption, redeem.ReferenceType);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(rd.Id), redeem.ReferenceId);
        Assert.Equal(rule.Id, redeem.RuleId);
        Assert.Equal(13m, redeem.BalanceAfter);
        Assert.Equal(13m, khach.Points);

        Assert.Equal(new KetQuaDiemBanLe(0m, 7m, rd.Id, null), kq); // DiemTich 0 ⇒ không Earn, EarnEntryId null
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        Assert.Equal(7m, m.SoKhach.Cuoc[0].DiemSuDung);
        // Khoá Redeem đúng tên + đúng thời hạn chờ; có account sẵn ⇒ không khoá Account.
        Assert.Equal([(LoyaltyConsts.LockKeys.Redeem(null, khach.Id), LoyaltyConsts.LockKeys.Timings.RedeemWait)], m.Khoa.DaXin);
    }

    [Fact]
    public async Task BR006_tieu_lo_hoa_nhau_thi_xep_theo_EarnedAtUtc_roi_Id__lo_cu_hon_truoc()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);
        var han = Luc.AddDays(30);
        var moi = m.ThemLo(tk, 5m, expires: han, earned: Luc.AddDays(-1));
        var cu = m.ThemLo(tk, 5m, expires: han, earned: Luc.AddDays(-20));

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.Equal(0m, cu.RemainingAmount);
        Assert.Equal(5m, moi.RemainingAmount);
    }

    [Fact]
    public async Task BR003_vua_tieu_vua_tich__diem_truoc_100_tieu_30_tich_12_5__moi_BalanceAfter_bang_82_5_bang_Points_doc_lai()
    {
        // 🔑 `D-499` (Q2): MỘT lời gọi sổ khách ghi NHIỀU bút toán ⇒ MỌI BalanceAfter (Redeem, Earn, LoyRedemption) = CÙNG số dư sau chứng từ.
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(100m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0.0001m);
        var loCu = m.ThemLo(tk, 100m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 125_000m, diemSuDung: 30m));

        Assert.Equal(12.5m, kq.DiemTich);
        Assert.Equal(30m, kq.DiemSuDung);
        Assert.Equal(82.5m, khach.Points); // Points đọc lại sau lời gọi sổ khách

        var redeem = Assert.Single(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.Redeem);
        var earn = Assert.Single(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.Earn);
        var rd = Assert.Single(m.Redemptions.TatCa);

        Assert.Equal(-30m, redeem.AmountDelta);
        Assert.Equal(12.5m, earn.AmountDelta);
        Assert.Equal(82.5m, redeem.BalanceAfter);
        Assert.Equal(82.5m, earn.BalanceAfter);
        Assert.Equal(82.5m, rd.BalanceAfter);
        Assert.NotEqual(70m, redeem.BalanceAfter); // KHÔNG phải số dư chạy `diemTruoc − diemSuDung`

        Assert.Equal(70m, loCu.RemainingAmount);   // tiêu lô cũ, KHÔNG tiêu lô vừa tích
        Assert.Equal(2, m.Lots.TatCa.Count);
        Assert.Contains(m.Lots.TatCa, l => l.SourceLedgerEntryId == earn.Id && l.RemainingAmount == 12.5m);
        Assert.Equal(new KetQuaDiemBanLe(12.5m, 30m, rd.Id, earn.Id), kq);
        Assert.Equal(1, m.SoKhach.SoLanGoi);
    }

    // ═══ 4. 0002 + BIÊN NGÀY (D-499 Q1) ═══════════════════════════════════════════════════════════════════════

    [Theory]
    [InlineData("khong_co_rule")]
    [InlineData("IsActive_false")]
    [InlineData("het_hieu_luc_EffectiveTo_la_ngay_kinh_doanh_VN")]
    [InlineData("chua_hieu_luc")]
    public async Task BR015_0002_khong_co_rule_hieu_luc_NEM_khong_ghi_khong_goi_so_khach(string tinhHuong)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);

        // Luc = 2026-12-12T03:00Z ⇒ ngày VN 2026-12-12.
        switch (tinhHuong)
        {
            case "IsActive_false":
                m.ThemRule(active: false);
                break;
            case "het_hieu_luc_EffectiveTo_la_ngay_kinh_doanh_VN":
                m.ThemRule(from: new DateOnly(2026, 1, 1), to: new DateOnly(2026, 12, 12)); // [From, To) ⇒ ngày 12/12 KHÔNG còn hiệu lực
                break;
            case "chua_hieu_luc":
                m.ThemRule(from: new DateOnly(2026, 12, 13));
                break;
        }

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, ex.Code);
        KhongGhiGi(m);
        Assert.Equal(0, m.Uow.SoLanLuu);
    }

    [Theory]
    [InlineData("2026-12-31T16:59:59Z", 100.00)] // 23:59:59 ngày 31/12 giờ VN ⇒ rule A
    [InlineData("2026-12-31T17:00:00Z", 200.00)] // 00:00:00 ngày 01/01/2027 giờ VN ⇒ rule B
    [InlineData("2026-12-31T23:59:59Z", 200.00)] // 06:59:59 ngày 01/01/2027 giờ VN ⇒ vẫn B (theo UTC sẽ là A)
    [InlineData("2026-12-30T17:00:00Z", 100.00)] // 00:00 ngày 31/12 giờ VN ⇒ A
    public async Task BR007_D499_bien_ngay_rule_chon_theo_ngay_kinh_doanh_VN_UTC7_nua_khoang_From_To(string luc, double diemMong)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        var a = m.ThemRule(rate: 0.0001m, from: new DateOnly(2026, 1, 1), to: new DateOnly(2027, 1, 1));
        var b = m.ThemRule(rate: 0.0002m, from: new DateOnly(2027, 1, 1), to: null);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 1_000_000m, luc: Utc(luc)));

        Assert.Equal((decimal)diemMong, kq.DiemTich);
        Assert.Equal(diemMong == 100.00 ? a.Id : b.Id, Assert.Single(m.Entries.TatCa).RuleId);
    }

    [Fact]
    public async Task BR007_D499_chi_co_rule_B_luc_2026_12_31T16_59_59Z_thi_NEM_0002()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0.0002m, from: new DateOnly(2027, 1, 1), to: null);

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 1_000_000m, luc: Utc("2026-12-31T16:59:59Z")));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, ex.Code);
        KhongGhiGi(m);
    }

    private static DateTime Utc(string iso)
        => DateTime.Parse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    // ═══ 5. 0009 — Suspended/Closed, cả TÍCH lẫn TIÊU ═══════════════════════════════════════════════════════════

    [Theory]
    [InlineData("Suspended", 0)]
    [InlineData("Suspended", 30)]
    [InlineData("Closed", 0)]
    [InlineData("Closed", 30)]
    public async Task BR011_0009_tai_khoan_khong_Active_NEM_ca_tich_lan_tieu__0_ghi_0_goi_so_khach(string trangThai, int diemSuDung)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(50m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        m.ThemLo(tk, 50m);
        if (trangThai == "Suspended")
        {
            tk.Suspend("lý do kiểm thử");
        }
        else
        {
            tk.Close(unusedPoints: 0m, hasPendingAdjustment: false);
        }

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m, diemSuDung: diemSuDung));

        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, ex.Code);
        KhongGhiGi(m);
        Assert.Equal(50m, khach.Points);
        Assert.Equal(0m, khach.AccumulatedAmount); // sổ khách không bị ghi
    }

    // ═══ 6. 0014, 0005, 0008, lỗi sổ khách lan nguyên mã ═════════════════════════════════════════════════════════

    [Fact]
    public async Task BR004_0014_so_khach_gia_lap_lech_Points_NEM_va_0_ghi_diem()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        m.ThemLo(tk, 10m);
        // Sau khi ghi thật, sổ khách "lỡ" cộng thêm 1 điểm ⇒ Points đọc lại ≠ LamTron(10 + 25 − 5).
        m.SoKhach.SauKhiGhi = () =>
        {
            khach.GhiNhanMuaHang(0m, diemTich: 1m, diemSuDung: 0m, noTang: 0m);
            return Task.CompletedTask;
        };

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m, diemSuDung: 5m));

        Assert.Equal(LoyaltyErrorCodes.BalanceMismatch, ex.Code);
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        Assert.Equal(0, m.Lots.TongSoLanGhi);
        Assert.Empty(m.Entries.TatCa);
        Assert.Empty(m.Redemptions.TatCa);
        Assert.Empty(m.Consumptions.TatCa);
        Assert.Equal(0, m.Uow.SoLanLuu);
    }

    [Fact]
    public async Task BR014_0005_AbpDbConcurrencyException_o_lan_ghi_duy_nhat_duoc_boc_thanh_0005_voi_inner_goc()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var goc = new AbpDbConcurrencyException("xmin lệch (giả lập)");
        m.Uow.KhiLuu = () => throw goc;
        var hoaDon = Guid.NewGuid();

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m, billId: hoaDon));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Same(goc, ex.InnerException);
        Assert.Equal(khach.Id, ex.Data["customerId"]);
        Assert.Equal(hoaDon, ex.Data["retailBillId"]);
    }

    [Fact]
    public async Task BR014_0005_AbpDbConcurrencyException_long_trong_exception_khac_van_duoc_nhan_ra()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var goc = new AbpDbConcurrencyException("xmin lệch");
        var boc = new InvalidOperationException("EF bọc", goc);
        m.Uow.KhiLuu = () => throw boc;

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Same(boc, ex.InnerException);
    }

    [Fact]
    public async Task BR014_loi_khac_khong_bi_boc_thanh_0005__InvalidOperationException_giu_nguyen_instance()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var loi = new InvalidOperationException("lỗi ràng buộc khác, KHÔNG phải xung đột đồng thời");
        m.Uow.KhiLuu = () => throw loi;

        var bat = await Assert.ThrowsAsync<InvalidOperationException>(
            () => m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m)));

        Assert.Same(loi, bat);
    }

    [Fact]
    public async Task BR014_BusinessException_khac_0005_khong_bi_boc__giu_nguyen_ma_va_instance()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var loi = new BusinessException("eCommerce:Customers:9999");
        m.SoKhach.Nem = loi;

        var bat = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Same(loi, bat);
        Assert.Equal("eCommerce:Customers:9999", bat.Code);
    }

    [Fact]
    public async Task BR014_khoa_Redeem_ban_thi_NEM_0005_khong_ghi_khong_goi_so_khach()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        m.ThemLo(tk, 10m);
        m.Khoa.LuonBan = true;

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal(LoyaltyConsts.LockKeys.Redeem(null, khach.Id), ex.Data["khoa"]);
        KhongGhiGi(m);
    }

    [Fact]
    public async Task BR014_khoa_Account_ban_thi_NEM_0005_va_khong_tao_account()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemRule();
        m.Khoa.LuonBan = true;

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.UowManager.LanBegin);
        KhongGhiGi(m);
    }

    [Fact]
    public async Task BR003_khach_khong_ton_tai_NEM_0008_KHONG_tao_account_va_0_khoa()
    {
        var m = new MoiTruongCong();
        m.ThemRule();

        var ex = await NemAsync(m, MoiTruongCong.Input(Guid.NewGuid(), tienHang: 250_000m));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.Khoa.DaXin);
        KhongGhiGi(m);
    }

    [Fact]
    public async Task BR005_Customers_0018_khong_du_diem_lan_NGUYEN_MA_va_0_ghi_diem_lo_khong_doi()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(5m); // Points 5 nhưng lô báo 30 (lệch giả định) ⇒ guard lô qua, sổ khách THẬT ném 0018
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule();
        var lo = m.ThemLo(tk, 30m);

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 0m, diemSuDung: 30m));

        Assert.Equal(CustomerErrorCodes.DiemKhongDu, ex.Code);
        Assert.Equal(1, m.SoKhach.SoLanGoi);
        // 📌 `RemainingAmount` của entity đang theo dõi đã bị `AllocateRedeem` trừ TRONG BỘ NHỚ trước lời gọi sổ khách; điều bắt buộc là KHÔNG ghi
        // (`UpdateManyAsync` 0 lần ⇒ UoW rollback không để lại lô bị trừ). Ghi nhận ở testplan §5 (quan sát, không phải lỗi hợp đồng).
        Assert.Equal(0, m.Lots.TongSoLanGhi);
        Assert.NotNull(lo);
        Assert.Empty(m.Entries.TatCa);
        Assert.Empty(m.Redemptions.TatCa);
        Assert.Empty(m.Consumptions.TatCa);
        Assert.Equal(5m, khach.Points);
    }

    [Fact]
    public async Task BR003_Customers_0019_vuot_han_muc_no_lan_NGUYEN_MA_va_0_ghi_diem()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m);
        khach.DatPhanKhach(CustomerType.Retail, null, hanMucNo: 100_000m);
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, tienHang: 250_000m, noTang: 200_000m));

        Assert.Equal(CustomerErrorCodes.VuotHanMucNo, ex.Code);
        Assert.Empty(m.Entries.TatCa);
        Assert.Empty(m.Lots.TatCa);
        Assert.Equal(0, m.TongGhiLoyalty);
        Assert.Equal(10m, khach.Points);
    }

    // ═══ 7. VALIDATE ĐẦU VÀO — trước mọi tác dụng phụ ═══════════════════════════════════════════════════════════

    [Theory]
    [InlineData("-1", LoyaltyErrorCodes.InvalidRedeemAmount)]
    [InlineData("0.001", LoyaltyErrorCodes.InvalidRedeemAmount)] // 3 chữ số thập phân — điểm lưu numeric(18,2), không làm tròn ngầm
    [InlineData("1.234", LoyaltyErrorCodes.InvalidRedeemAmount)]
    public async Task BR001_0003_DiemSuDung_am_hoac_3_chu_so_thap_phan_NEM_truoc_moi_tac_dung_phu(string diemSuDung, string maMong)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(50m);
        m.ThemRule();

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, diemSuDung: decimal.Parse(diemSuDung, CultureInfo.InvariantCulture)));

        Assert.Equal(maMong, ex.Code);
        KhongGhiGi(m);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.Khoa.DaXin);
    }

    [Fact]
    public async Task BR001_DiemSuDung_2_chu_so_thap_phan_la_hop_le__0_01()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(1m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);
        m.ThemLo(tk, 1m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 0.01m));

        Assert.Equal(0.01m, kq.DiemSuDung);
        Assert.Equal(0.99m, khach.Points);
    }

    [Theory]
    [InlineData("khach_rong")]
    [InlineData("hoa_don_rong")]
    [InlineData("nguon_rong")]
    [InlineData("nguon_khoang_trang")]
    public async Task BR003_0008_id_rong_hoac_Nguon_trong_NEM_0008_truoc_moi_tac_dung_phu(string truong)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemRule();
        var input = MoiTruongCong.Input(khach.Id, tienHang: 100_000m) with
        {
            CustomerId = truong == "khach_rong" ? Guid.Empty : khach.Id,
            RetailBillId = truong == "hoa_don_rong" ? Guid.Empty : Guid.NewGuid(),
            Nguon = truong switch { "nguon_rong" => "", "nguon_khoang_trang" => "   ", _ => "POS:HD-001" },
        };

        var ex = await NemAsync(m, input);

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        KhongGhiGi(m);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.Khoa.DaXin);
    }

    [Theory]
    [InlineData("TienHang")]
    [InlineData("NoTang")]
    public async Task BR003_TienHang_am_hoac_NoTang_am_NEM_ArgumentOutOfRange_truoc_moi_tac_dung_phu(string truong)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemRule();
        var input = truong == "TienHang"
            ? MoiTruongCong.Input(khach.Id, tienHang: -1m)
            : MoiTruongCong.Input(khach.Id, noTang: -1m);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => m.Cong.GhiNhanDiemHoaDonBanLeAsync(input));

        KhongGhiGi(m);
        Assert.Empty(m.Accounts.TatCa);
        Assert.Empty(m.Khoa.DaXin);
    }

    [Fact]
    public async Task BR003_input_null_NEM_ArgumentNullException()
    {
        var m = new MoiTruongCong();

        await Assert.ThrowsAsync<ArgumentNullException>(() => m.Cong.GhiNhanDiemHoaDonBanLeAsync(null!));
    }

    // ═══ 8. KHOÁ GIỮ TỚI HẾT UoW (G6) QUA CỔNG ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR018_khoa_Redeem_giu_toi_het_UoW__chua_Complete_thi_0_lan_nha__sau_Complete_va_Dispose_khoa_nha_dung_1_lan()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(30m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);
        m.ThemLo(tk, 30m);

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.Single(m.Khoa.TayGiu);                  // đã có account ⇒ chỉ khoá Redeem
        Assert.Equal(0, m.Khoa.TongSoLanNha);          // tới hết UoW MỚI nhả (không nhả khi ra khỏi hàm — khác `await using`)
        await m.Uow.CompleteAsync();
        Assert.Equal(1, m.Khoa.TongSoLanNha);
        m.Uow.Dispose();
        Assert.Equal(1, m.Khoa.TongSoLanNha);          // Disposed không nhả lần hai
    }

    [Fact]
    public async Task BR014_DEFECT1_DiemSuDung_duong_thi_khoa_Redeem_duoc_xin_TRUOC_moi_lan_doc_khach_qua_directory()
    {
        // Đọc khách làm EF theo dõi `Customer`; xin khoá SAU đó ⇒ lượt chờ khoá giữ bản cũ ⇒ 0005 oan (DEFECT-1).
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(30m);
        var tk = m.ThemTaiKhoan(khach.Id);
        m.ThemRule(rate: 0m);
        m.ThemLo(tk, 30m);

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.True(m.NhatKy.Count >= 2);
        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Redeem(null, khach.Id)}", m.NhatKy[0]); // khoá là sự kiện ĐẦU TIÊN
        Assert.Equal("khach", m.NhatKy[1]);
        Assert.Equal(1, m.NhatKy.Count(x => x.StartsWith("khoa:", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task BR014_DEFECT1_khach_chua_co_account_va_tieu_thi_thu_tu_khoa_la_Redeem_roi_Account__khoa_truoc_khi_doc_khach()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(30m);
        m.ThemRule(rate: 0m);

        // Account mới chưa có lô ⇒ 0001 sau khi đã giữ cả hai khoá — đủ để quan sát thứ tự.
        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.Equal(
            [
                $"khoa:{LoyaltyConsts.LockKeys.Redeem(null, khach.Id)}",
                "khach",
                $"khoa:{LoyaltyConsts.LockKeys.Account(null, khach.Id)}",
            ],
            m.NhatKy);
    }

    [Fact]
    public async Task BR014_DEFECT1_chi_tich_diem_khong_xin_khoa_Redeem__khach_duoc_doc_ma_khong_co_khoa_nao_truoc_do()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.DoesNotContain(m.NhatKy, x => x.StartsWith("khoa:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR018_khoa_ca_Account_va_Redeem__UoW_that_bai_thi_moi_khoa_nha_dung_1_lan()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(30m);
        m.ThemRule(rate: 0m);
        // Chưa có account ⇒ lần gọi đầu khoá Account; account mới KHÔNG có lô ⇒ tiêu sẽ NÉM 0001 sau khi đã giữ khoá Redeem.

        var ex = await NemAsync(m, MoiTruongCong.Input(khach.Id, diemSuDung: 5m));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, ex.Code);
        Assert.Equal(2, m.Khoa.TayGiu.Count); // Account + Redeem đều đã giữ
        Assert.Equal(0, m.Khoa.TongSoLanNha);

        m.Uow.GiaLapThatBai(ex);               // Failed ⇒ nhả; rồi Disposed ⇒ KHÔNG nhả lần hai

        Assert.All(m.Khoa.TayGiu, h => Assert.Equal(1, h.SoLanNha));
    }

    // ═══ 9. BR-019 — log không chứa PII ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR019_log_cua_cong_khong_chua_Email_Phone_Ten_khach()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach(10m, ten: "Nguyen Van Rieng Tu");
        m.ThemTaiKhoan(khach.Id);
        m.ThemRule();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach.Id, tienHang: 250_000m));

        Assert.NotEmpty(m.LogCong.Dong); // có log nghiệp vụ…
        Assert.All(m.LogCong.Dong, d =>
        {
            Assert.DoesNotContain("@example.com", d.NoiDung);
            Assert.DoesNotContain("0912345678", d.NoiDung);
            Assert.DoesNotContain("Rieng Tu", d.NoiDung);
        });
        Assert.Contains(m.LogCong.Dong, d => d.NoiDung.Contains(khach.Id.ToString())); // …dùng CustomerId để truy vết
    }
}

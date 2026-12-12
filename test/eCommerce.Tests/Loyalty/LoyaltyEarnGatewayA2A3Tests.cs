using eCommerce.Customers;
using eCommerce.Loyalty.Tests.HaTang;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-3` (`N224`, vai `qa`) — **cổng A2 huỷ** (`HuyDiemHoaDonBanLeAsync`) và **A3 trả hàng**
/// (`GhiNhanDaoDiemTraHangBanLeAsync`): `LOY-001-arch` §3.1 hàng A2/A3, §5.2, `D-165`/`D-167`/`D-168` (5)/`D-491` (2)/`D-495`/`D-499`.
///
/// 📌 Khuôn lát 2b-2: `new` + repo/UoW/khoá giả in-memory, sổ khách `CustomerLedger`/`CustomerDirectory` **THẬT**. Dữ liệu `Earn`/lô/lô tiêu
/// của hoá đơn được dựng bằng **chính cổng A1** (không `new` thủ công) ⇒ A2/A3 chạy trên đúng cấu trúc A1 ghi ra.
/// </summary>
public class LoyaltyEarnGatewayA2A3Tests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now;
    private const string NguonTra = "POS-TRA:HD-001";

    // ── dựng dữ liệu ─────────────────────────────────────────────────────────────────────────────

    private static Task<KetQuaDiemBanLe> BanAsync(MoiTruongCong m, Guid khach, Guid bill, decimal tienHang, decimal tieu = 0m, decimal noTang = 0m)
        => m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(khach, tienHang, tieu, noTang, billId: bill));

    /// <summary>Xoá nhật ký quan sát SAU bước dựng (A1) để chỉ đo A2/A3.</summary>
    private static void BatDau(MoiTruongCong m)
    {
        m.NhatKy.Clear();
        m.SoKhach.Cuoc.Clear();
        m.SoKhach.CuocDao.Clear();
        m.SoKhach.CuocTra.Clear();
        m.LogCong.Dong.Clear();
        m.Khoa.DaXin.Clear();
        m.Khoa.TayGiu.Clear();
        m.Entries.ThuTuChen.Clear();
    }

    /// <summary>Khách có `diemDau` điểm (kèm account + lô gốc `diemDau`), rule 0,0001; bán `tienHang` qua A1; xoá nhật ký.</summary>
    private static async Task<(MoiTruongCong M, Customer K, Guid Bill, KetQuaDiemBanLe Ban)> HoaDonAsync(
        decimal diemDau = 0m, decimal tienHang = 600_000m, decimal tieu = 0m, int? hanNgay = null, decimal noTang = 0m)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach(diemDau);
        if (diemDau > 0m)
        {
            m.ThemLo(m.ThemTaiKhoan(k.Id), diemDau);
        }

        m.ThemRule(rate: 0.0001m, expiryDays: hanNgay);
        var bill = Guid.NewGuid();
        var ban = await BanAsync(m, k.Id, bill, tienHang, tieu, noTang);
        BatDau(m);
        return (m, k, bill, ban);
    }

    private static HuyDiemBanLeInput Huy(Guid? khach, Guid bill, decimal tienHang = 0m, decimal noGiam = 0m, params Guid[] phieuTra)
        => new(khach, bill, tienHang, noGiam, "POS-HUY:HD-001", phieuTra, Luc);

    private static Task<KetQuaDaoDiem> TraAsync(
        MoiTruongCong m, Guid? khach, Guid bill, Guid phieu, decimal t, decimal v, decimal vTruoc, decimal tienHangTra = 0m, decimal noGiam = 0m)
        => m.Cong.GhiNhanDaoDiemTraHangBanLeAsync(khach, bill, phieu, t, v, vTruoc, tienHangTra, noGiam, NguonTra);

    private static LoyaltyPointLedgerEntry Mot(MoiTruongCong m, LoyaltyLedgerEntryType loai, string refType, Guid? refId = null)
        => Assert.Single(m.Entries.TatCa, e => e.EntryType == loai && e.ReferenceType == refType
                                               && (refId is null || e.ReferenceId == LoyaltyConsts.ReferenceTypes.IdOf(refId.Value)));

    private static decimal TongLo(MoiTruongCong m) => m.Lots.TatCa.Sum(l => l.RemainingAmount);

    private static async Task<BusinessException> NemHuyAsync(MoiTruongCong m, HuyDiemBanLeInput input)
        => await Assert.ThrowsAsync<BusinessException>(() => m.Cong.HuyDiemHoaDonBanLeAsync(input));

    private static async Task<BusinessException> NemTraAsync(MoiTruongCong m, Guid? khach, Guid bill, Guid phieu, decimal t, decimal v, decimal vTruoc)
        => await Assert.ThrowsAsync<BusinessException>(() => TraAsync(m, khach, bill, phieu, t, v, vTruoc));

    // ═══ A2 — HUỶ ═════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR009_A2_vang_lai_CustomerId_null_tra_0_0_va_0_ghi_0_goi_0_khoa()
    {
        var m = new MoiTruongCong();

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(null, Guid.NewGuid(), 500_000m, 10_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(0m, 0m), kq);
        Assert.Equal(0, m.TongGhiLoyalty);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Empty(m.NhatKy);
    }

    [Fact]
    public async Task BR010_A2_huy_day_du_E_duong_Reversal_bang_tru_E__RetailBillVoid__BalanceAfter_bang_Points__lo_ve_0()
    {
        var (m, k, bill, ban) = await HoaDonAsync(tienHang: 600_000m, noTang: 100_000m); // E = 60, nợ 100.000
        Assert.Equal(60m, ban.DiemTich);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m, 100_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(60m, 0m), kq);
        var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill);
        Assert.Equal(-60m, rev.AmountDelta);
        Assert.Equal(0m, rev.BalanceAfter);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(bill), rev.ReferenceId);
        Assert.Equal(0m, k.Points);
        Assert.Equal(0m, TongLo(m));
        Assert.Equal(0m, k.AccumulatedAmount);
        Assert.Equal(0m, k.DebtBalance);
        // Sổ khách ĐÚNG 1 lần với (tienHang, diemTich = E_còn, diemSuDung = 0, noGiam).
        Assert.Equal([(k.Id, 600_000m, 60m, 0m, 100_000m, "POS-HUY:HD-001")],
            m.SoKhach.CuocDao.Select(c => (c.KhachId!.Value, c.TienHang, c.DiemTich, c.DiemSuDung, c.NoGiam, c.Nguon)));
        Assert.Equal(1, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR009_A2_hoa_don_khong_Earn_va_khong_tieu__0_ghi_diem_nhung_so_khach_van_1_lan_dao_tien_va_no()
    {
        // Hoá đơn 0 đ ⇒ A1 không `Earn`. Huỷ vẫn phải đảo tiền tích luỹ/nợ ở sổ khách.
        var (m, k, bill, ban) = await HoaDonAsync(tienHang: 0m);
        Assert.Null(ban.EarnEntryId);
        k.GhiNhanMuaHang(500_000m, 0m, 0m, 80_000m); // phần tiền/nợ của hoá đơn (A1 truyền 0)

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 500_000m, 80_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(0m, 0m), kq);
        Assert.Equal(0, m.Entries.TongSoLanGhi + m.Lots.TongSoLanGhi + m.Redemptions.TongSoLanGhi + m.Consumptions.TongSoLanGhi);
        Assert.Empty(m.Entries.TatCa);
        Assert.Single(m.SoKhach.CuocDao);
        Assert.Equal(1, m.SoKhach.TongSoLanGoi);
        Assert.Equal(0m, k.AccumulatedAmount);
        Assert.Equal(0m, k.DebtBalance);
    }

    [Fact]
    public async Task BR009_A2_khong_tao_account_va_khong_NEM_0009_ke_ca_tai_khoan_Suspended__duong_sua_sai()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        m.Accounts.TatCa.Single().Suspend("khoá để kiểm thử");
        var soAccount = m.Accounts.TatCa.Count;

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(60m, kq.DiemDaDao);               // vẫn đảo dù Suspended
        Assert.Equal(soAccount, m.Accounts.TatCa.Count);
        Assert.Equal(0, m.Accounts.TongSoLanGhi - 1);  // không thêm/sửa account sau lần tạo lười của A1
        Assert.Empty(m.UowManager.LanBegin.Skip(1));    // không mở UoW con
    }

    [Fact]
    public async Task BR016_A2_co_tieu__VoidRedeem_hoan_DUNG_lo_theo_Consumption_giu_ExpiresAtUtc__Redemption_Voided__VoidRedeem_truoc_Reversal()
    {
        // Khách 100 điểm (1 lô 100, hạn Luc+90). Hoá đơn: tích 12,5 (125.000đ) + tiêu 30 ⇒ Points 82,5.
        var m = new MoiTruongCong();
        var k = m.ThemKhach(100m);
        var tk = m.ThemTaiKhoan(k.Id);
        var han = Luc.AddDays(90);
        var loCu = m.ThemLo(tk, 100m, expires: han);
        m.ThemRule(rate: 0.0001m);
        var bill = Guid.NewGuid();
        var ban = await BanAsync(m, k.Id, bill, 125_000m, tieu: 30m);
        Assert.Equal(82.5m, k.Points);
        Assert.Equal(70m, loCu.RemainingAmount);
        var redemption = Assert.Single(m.Redemptions.TatCa);
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 125_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(12.5m, 30m), kq);
        Assert.Equal(LoyaltyRedemptionStatus.Voided, redemption.Status);
        Assert.NotNull(redemption.VoidReason);
        // Hoàn đúng lô đã tiêu (Consumption), giữ hạn gốc; lô vừa tích (gốc) bị Reversal về 0.
        Assert.Equal(100m, loCu.RemainingAmount);
        Assert.Equal(han, loCu.ExpiresAtUtc);
        var loMoi = Assert.Single(m.Lots.TatCa, l => l.SourceLedgerEntryId == ban.EarnEntryId);
        Assert.Equal(0m, loMoi.RemainingAmount);
        // Σ lô = Points = trạng thái TRƯỚC hoá đơn.
        Assert.Equal(100m, k.Points);
        Assert.Equal(100m, TongLo(m));

        var voidRedeem = Mot(m, LoyaltyLedgerEntryType.VoidRedeem, LoyaltyConsts.ReferenceTypes.Redemption, redemption.Id);
        var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill);
        Assert.Equal(30m, voidRedeem.AmountDelta);
        Assert.Equal(-12.5m, rev.AmountDelta);
        // 🔑 D-499 (Q2): mọi BalanceAfter của lời gọi = Points đọc lại.
        Assert.Equal(100m, voidRedeem.BalanceAfter);
        Assert.Equal(100m, rev.BalanceAfter);
        // D-168 (5): VoidRedeem ghi TRƯỚC Reversal.
        var thuTu = m.Entries.ThuTuChen.Select(e => e.EntryType).ToArray();
        Assert.Equal([LoyaltyLedgerEntryType.VoidRedeem, LoyaltyLedgerEntryType.Reversal], thuTu);
        Assert.Equal([(k.Id, 125_000m, 12.5m, 30m, 0m, "POS-HUY:HD-001")],
            m.SoKhach.CuocDao.Select(c => (c.KhachId!.Value, c.TienHang, c.DiemTich, c.DiemSuDung, c.NoGiam, c.Nguon)));
    }

    [Fact]
    public async Task BR016_A2_hoan_lo_tieu_qua_2_lo__moi_lo_ve_dung_so_va_giu_han_rieng()
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach(15m);
        var tk = m.ThemTaiKhoan(k.Id);
        var a = m.ThemLo(tk, 5m, expires: Luc.AddDays(5));
        var b = m.ThemLo(tk, 10m, expires: Luc.AddDays(10));
        m.ThemRule(rate: 0m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 0m, tieu: 12m); // A hết 5, B còn 3
        Assert.Equal(0m, a.RemainingAmount);
        Assert.Equal(3m, b.RemainingAmount);
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill));

        Assert.Equal(new KetQuaHuyDiemBanLe(0m, 12m), kq);
        Assert.Equal(5m, a.RemainingAmount);
        Assert.Equal(10m, b.RemainingAmount);
        Assert.Equal(Luc.AddDays(5), a.ExpiresAtUtc);
        Assert.Equal(Luc.AddDays(10), b.ExpiresAtUtc);
        Assert.Equal(15m, k.Points);
    }

    [Fact]
    public async Task BR016_A2_E_bang_0_va_co_tieu__chi_VoidRedeem_khong_Reversal()
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach(50m);
        var lo = m.ThemLo(m.ThemTaiKhoan(k.Id), 50m);
        m.ThemRule(rate: 0.0001m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 0m, tieu: 20m); // 0 đ ⇒ không Earn
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill));

        Assert.Equal(new KetQuaHuyDiemBanLe(0m, 20m), kq);
        Assert.DoesNotContain(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.Reversal);
        Assert.Single(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.VoidRedeem);
        Assert.Equal(50m, lo.RemainingAmount);
        Assert.Equal(50m, k.Points);
        Assert.Single(m.SoKhach.CuocDao);
    }

    [Fact]
    public async Task BR011_A2_huy_lan_2_khi_Redemption_da_Voided_NEM_0010_va_0_goi_so_khach()
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach(50m);
        m.ThemLo(m.ThemTaiKhoan(k.Id), 50m);
        m.ThemRule(rate: 0m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 0m, tieu: 20m);
        await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill));
        var truocLan2 = m.SoKhach.CuocDao.Count;
        var diemTruoc = k.Points;
        var chenTruoc = m.Entries.ThuTuChen.Count;

        var ex = await NemHuyAsync(m, Huy(k.Id, bill));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, ex.Code);
        Assert.Equal(truocLan2, m.SoKhach.CuocDao.Count); // KHÔNG gọi sổ khách lần 2
        Assert.Equal(diemTruoc, k.Points);
        Assert.Equal(chenTruoc, m.Entries.ThuTuChen.Count);
    }

    [Fact]
    public async Task BR010_A2_phan_phieu_tra_da_thu_x__E_con_bang_E_tru_x__Reversal_bang_tru_E_tru_x__tong_thu_hoi_bang_E__tong_lo_bang_truoc_hoa_don()
    {
        // Khách có 15 điểm (lô 15) trước hoá đơn. Hoá đơn tích E = 60 ⇒ 75. Trả 100k/600k ⇒ thu 10 ⇒ huỷ đảo 50.
        var (m, k, bill, _) = await HoaDonAsync(diemDau: 15m, tienHang: 600_000m);
        var r1 = Guid.NewGuid();
        var tra = await TraAsync(m, k.Id, bill, r1, t: 600_000m, v: 100_000m, vTruoc: 0m, tienHangTra: 100_000m);
        Assert.Equal(new KetQuaDaoDiem(10m, 10m), tra);
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 500_000m, 0m, r1));

        Assert.Equal(50m, kq.DiemDaDao);
        var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill);
        Assert.Equal(-50m, rev.AmountDelta);                       // −(E − x), không phải −E
        var thuTra = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailReturn, r1);
        Assert.Equal(60m, -thuTra.AmountDelta + -rev.AmountDelta);  // Σ thu hồi = E
        Assert.Equal([(k.Id, 500_000m, 50m, 0m, 0m, "POS-HUY:HD-001")],
            m.SoKhach.CuocDao.Select(c => (c.KhachId!.Value, c.TienHang, c.DiemTich, c.DiemSuDung, c.NoGiam, c.Nguon)));
        Assert.Equal(15m, k.Points);                                // = trước hoá đơn
        Assert.Equal(15m, TongLo(m));                               // Σ lô = trước hoá đơn
    }

    [Fact]
    public async Task BR010_A2_hai_phieu_tra_roi_huy__Sigma_thu_hoi_bang_E__lo_ve_trang_thai_truoc_hoa_don()
    {
        var (m, k, bill, _) = await HoaDonAsync(diemDau: 15m, tienHang: 600_000m); // E = 60
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();
        await TraAsync(m, k.Id, bill, r1, 600_000m, 100_000m, 0m, 100_000m);       // 10
        await TraAsync(m, k.Id, bill, r2, 600_000m, 300_000m, 100_000m, 200_000m);  // 30 − 10 = 20
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 300_000m, 0m, r1, r2));

        Assert.Equal(30m, kq.DiemDaDao);
        var tongThu = m.Entries.TatCa.Where(e => e.EntryType == LoyaltyLedgerEntryType.Reversal).Sum(e => -e.AmountDelta);
        Assert.Equal(60m, tongThu);
        Assert.Equal(15m, k.Points);
        Assert.Equal(15m, TongLo(m));
    }

    [Fact]
    public async Task BR010_A2_RetailReturnIds_gom_id_phieu_khong_co_diem_thi_bo_qua__khong_lam_E_con_giam()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m, 0m, Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(60m, kq.DiemDaDao);
    }

    [Fact]
    public async Task BR010_A2_id_phieu_tra_cua_KHACH_KHAC_NEM_0008_va_0_goi_so_khach()
    {
        var m = new MoiTruongCong();
        m.ThemRule(rate: 0.0001m);
        var k1 = m.ThemKhach();
        var k2 = m.ThemKhach();
        var bill1 = Guid.NewGuid();
        var bill2 = Guid.NewGuid();
        var r2 = Guid.NewGuid();
        await BanAsync(m, k1.Id, bill1, 600_000m);
        await BanAsync(m, k2.Id, bill2, 600_000m);
        await TraAsync(m, k2.Id, bill2, r2, 600_000m, 100_000m, 0m, 100_000m);
        BatDau(m);

        var ex = await NemHuyAsync(m, Huy(k1.Id, bill1, 600_000m, 0m, r2));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR009_A2_Earn_cua_khach_khac_NEM_0008()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var khac = m.ThemKhach();
        BatDau(m);

        var ex = await NemHuyAsync(m, Huy(khac.Id, bill, 600_000m));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Equal(60m, k.Points);
    }

    [Fact]
    public async Task BR009_A2_lo_tieu_cua_khach_khac_NEM_0008()
    {
        var m = new MoiTruongCong();
        var k1 = m.ThemKhach(50m);
        m.ThemLo(m.ThemTaiKhoan(k1.Id), 50m);
        var k2 = m.ThemKhach();
        m.ThemRule(rate: 0m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k1.Id, bill, 0m, tieu: 10m); // không Earn ⇒ chỉ có lô tiêu của k1
        BatDau(m);

        var ex = await NemHuyAsync(m, Huy(k2.Id, bill));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR009_A2_khach_khong_ton_tai_NEM_0008_khong_ghi_khong_goi_so_khach()
    {
        var m = new MoiTruongCong();

        var ex = await NemHuyAsync(m, Huy(Guid.NewGuid(), Guid.NewGuid(), 100m));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.TongGhiLoyalty);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR017_A2_kep_Points_nho_hon_E_con__Reversal_la_so_thuc_da_dao__Warning__Sigma_lo_bang_Points()
    {
        // E = 60 ⇒ khách tiêu bớt 50 ở nơi khác (Points 10, lô gốc còn 10 — lô và sổ khớp nhau).
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 50m, 0m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 50m, null);
        Assert.Equal(10m, k.Points);
        Assert.Equal(10m, TongLo(m));

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(10m, 0m), kq); // thực < E_còn
        var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill);
        Assert.Equal(-10m, rev.AmountDelta);
        Assert.Equal(0m, k.Points);
        Assert.Equal(0m, TongLo(m));
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-A2-KEP]"));
        Assert.DoesNotContain(m.LogCong.Dong, d => d.Muc == LogLevel.Critical);
    }

    [Fact]
    public async Task BR017_A2_kep_ve_0__Points_da_het__van_ghi_MOT_Reversal_bang_0_va_Warning()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 60m, 0m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 60m, null);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(0m, kq.DiemDaDao);
        Assert.Equal(0m, Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill).AmountDelta);
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-A2-KEP]"));
    }

    [Fact]
    public async Task BR010_A3_giam_lo_theo_DiemDaDao_THUC_khong_phai_diemThuHoi_danh_nghia__khi_so_lo_con_nhieu_hon_Points()
    {
        // Sổ lô lệch có chủ đích: lô còn 60 nhưng khách chỉ còn 10 điểm (50 điểm tiêu qua nơi khác). Kẹp ⇒ đảo thực 10 ⇒ lô giảm ĐÚNG 10.
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 50m, 0m);
        Assert.Equal(10m, k.Points);

        var kq = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 600_000m, 0m);

        Assert.Equal(new KetQuaDaoDiem(60m, 10m), kq);
        Assert.Equal(50m, TongLo(m)); // 60 − 10 (không phải 0 như khi giảm theo 60)
    }

    [Fact]
    public async Task BR010_A2_giam_lo_theo_so_diem_tich_THUC_da_dao_khong_phai_E_con__khi_so_lo_con_nhieu_hon_Points()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 50m, 0m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(10m, kq.DiemDaDao);
        Assert.Equal(50m, TongLo(m));
    }

    [Fact]
    public async Task BR010_A2_Reversal_la_tru_DiemTichDaDao__bao_gom_phan_da_tieu__khong_phai_so_rong_cua_so_khach()
    {
        // Tích 60, tiêu 10 (cùng hoá đơn). Sổ khách trả số RÒNG 50; điểm TÍCH đảo = 50 + 10 = 60 ⇒ Reversal = −60, VoidRedeem = +10.
        var m = new MoiTruongCong();
        var k = m.ThemKhach(100m);
        m.ThemLo(m.ThemTaiKhoan(k.Id), 100m);
        m.ThemRule(rate: 0.0001m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 600_000m, tieu: 10m);
        Assert.Equal(150m, k.Points);
        BatDau(m);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(new KetQuaHuyDiemBanLe(60m, 10m), kq);
        Assert.Equal(-60m, Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill).AmountDelta);
        Assert.Equal(10m, Assert.Single(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.VoidRedeem).AmountDelta);
        Assert.Equal(100m, k.Points);
        Assert.Equal(100m, TongLo(m));
    }

    [Fact]
    public async Task BR017_A2_thieu_lo__Sigma_lo_nho_hon_so_can_dao__lo_ve_0_log_Critical_KHONG_NEM()
    {
        // Sổ lô đã lệch từ trước: lô gốc chỉ còn 20 nhưng khách vẫn có 60 điểm.
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 40m, null);
        Assert.Equal(60m, k.Points);

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal(60m, kq.DiemDaDao);
        Assert.Equal(0m, TongLo(m));
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Critical && d.NoiDung.Contains("[LOY-RECON]"));
        Assert.Equal(-60m, Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailBillVoid, bill).AmountDelta);
    }

    [Fact]
    public async Task BR017_A2_E_con_am__tong_thu_hoi_phieu_tra_lon_hon_E__kep_0_Critical_khong_Reversal_nhung_van_goi_so_khach()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m); // E = 60
        var r9 = Guid.NewGuid();
        var tk = m.Accounts.TatCa.Single();
        m.Entries.Them(LoyaltyPointLedgerEntry.Create(
            Guid.NewGuid(), null, tk.Id, k.Id, LoyaltyLedgerEntryType.Reversal, -80m, 0m,
            LoyaltyConsts.ReferenceTypes.RetailReturn, LoyaltyConsts.ReferenceTypes.IdOf(r9), null, Luc)); // sổ lệch: thu 80 > E
        var chenTruoc = m.Entries.ThuTuChen.Count;

        var kq = await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m, 0m, r9));

        Assert.Equal(new KetQuaHuyDiemBanLe(0m, 0m), kq);
        Assert.Equal(chenTruoc, m.Entries.ThuTuChen.Count);
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Critical && d.NoiDung.Contains("[LOY-A2-RECON]"));
        Assert.Single(m.SoKhach.CuocDao);
        Assert.Equal(0m, m.SoKhach.CuocDao[0].DiemTich);
    }

    [Theory]
    [InlineData("khach_rong")]
    [InlineData("hoa_don_rong")]
    [InlineData("nguon_rong")]
    [InlineData("phieu_rong")]
    public async Task BR009_A2_id_rong_Nguon_trong_hoac_phieu_Guid_Empty_NEM_0008_truoc_moi_tac_dung_phu(string truong)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();
        var input = Huy(k.Id, Guid.NewGuid()) with
        {
            CustomerId = truong == "khach_rong" ? Guid.Empty : k.Id,
            RetailBillId = truong == "hoa_don_rong" ? Guid.Empty : Guid.NewGuid(),
            Nguon = truong == "nguon_rong" ? " " : "POS-HUY:HD-001",
            RetailReturnIds = truong == "phieu_rong" ? [Guid.Empty] : [],
        };

        var ex = await NemHuyAsync(m, input);

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Theory]
    [InlineData("TienHang")]
    [InlineData("NoGiam")]
    public async Task BR009_A2_TienHang_am_hoac_NoGiam_am_NEM_ArgumentOutOfRange(string truong)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();
        var input = truong == "TienHang" ? Huy(k.Id, Guid.NewGuid(), tienHang: -1m) : Huy(k.Id, Guid.NewGuid(), noGiam: -1m);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => m.Cong.HuyDiemHoaDonBanLeAsync(input));

        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR009_A2_input_null_NEM_ArgumentNullException()
    {
        var m = new MoiTruongCong();

        await Assert.ThrowsAsync<ArgumentNullException>(() => m.Cong.HuyDiemHoaDonBanLeAsync(null!));
    }

    [Fact]
    public async Task BR014_DEFECT1_A2_thu_tu_khoa__Redeem_la_su_kien_DAU_truoc_moi_lan_doc_khach__nha_dung_1_lan_sau_Complete()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);

        await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}", m.NhatKy[0]);
        Assert.Equal("khach", m.NhatKy[1]);
        Assert.Equal(1, m.NhatKy.Count(x => x.StartsWith("khoa:", StringComparison.Ordinal))); // A2 chỉ lấy Redeem
        Assert.All(m.Khoa.TayGiu, h => Assert.Equal(0, h.SoLanNha)); // giữ tới hết UoW
        await m.Uow.CompleteAsync();
        m.Uow.Dispose();
        Assert.All(m.Khoa.TayGiu, h => Assert.Equal(1, h.SoLanNha));
    }

    [Fact]
    public async Task BR004_A2_0014_so_khach_lech_Points_NEM_va_0_Reversal_0_VoidRedeem()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        m.SoKhach.SauKhiGhi = () =>
        {
            k.GhiNhanMuaHang(0m, 1m, 0m, 0m);
            return Task.CompletedTask;
        };
        var chenTruoc = m.Entries.ThuTuChen.Count;

        var ex = await NemHuyAsync(m, Huy(k.Id, bill, 600_000m));

        Assert.Equal(LoyaltyErrorCodes.BalanceMismatch, ex.Code);
        Assert.Single(m.SoKhach.CuocDao);
        Assert.Equal(chenTruoc, m.Entries.ThuTuChen.Count);
    }

    [Fact]
    public async Task BR014_A2_AbpDbConcurrencyException_o_lan_ghi_duy_nhat_thanh_0005_voi_inner_goc__loi_khac_va_BusinessException_khac_giu_nguyen()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var goc = new AbpDbConcurrencyException("xmin lệch");
        m.Uow.KhiLuu = () => throw goc;

        var ex = await NemHuyAsync(m, Huy(k.Id, bill, 600_000m));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Same(goc, ex.InnerException);
        Assert.Equal(bill, ex.Data["retailBillId"]);

        var khac = new InvalidOperationException("không phải xung đột");
        m.Uow.KhiLuu = () => throw khac;
        Assert.Same(khac, await Assert.ThrowsAsync<InvalidOperationException>(() => m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m))));

        m.Uow.KhiLuu = null;
        var nghiepVu = new BusinessException("eCommerce:Customers:9999");
        m.SoKhach.Nem = nghiepVu;
        Assert.Same(nghiepVu, await NemHuyAsync(m, Huy(k.Id, bill, 600_000m)));
    }

    [Fact]
    public async Task BR014_A2_khoa_Redeem_ban_NEM_0005_0_ghi_0_goi_so_khach()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        m.Khoa.LuonBan = true;

        var ex = await NemHuyAsync(m, Huy(k.Id, bill, 600_000m));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Equal(60m, k.Points);
    }

    [Fact]
    public async Task BR019_A2_log_khong_chua_Email_Phone_Ten()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);

        await m.Cong.HuyDiemHoaDonBanLeAsync(Huy(k.Id, bill, 600_000m));

        Assert.Contains(m.LogCong.Dong, d => d.NoiDung.Contains("[LOY-A2]"));
        Assert.All(m.LogCong.Dong, d =>
        {
            Assert.DoesNotContain("@example.com", d.NoiDung);
            Assert.DoesNotContain("0912345678", d.NoiDung);
            Assert.DoesNotContain("Nguyen Van A", d.NoiDung);
        });
    }

    // ═══ A3 — TRẢ HÀNG ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR009_A3_vang_lai_customerId_null_tra_0_0_va_0_ghi_0_goi_0_khoa()
    {
        var m = new MoiTruongCong();

        var kq = await TraAsync(m, null, Guid.NewGuid(), Guid.NewGuid(), 100m, 50m, 0m, 50m, 10m);

        Assert.Equal(new KetQuaDaoDiem(0m, 0m), kq);
        Assert.Equal(0, m.TongGhiLoyalty);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Empty(m.Khoa.DaXin);
    }

    [Fact]
    public async Task BR009_A3_c_hoa_don_KHONG_Earn_co_no__so_khach_1_lan_tienHangTra_0_noGiam__0_Reversal__log_NOOP()
    {
        // Hoá đơn bán TRƯỚC cutover/0 điểm: E = 0. Tiền tích luỹ + nợ vẫn phải giảm.
        var m = new MoiTruongCong();
        var k = m.ThemKhach();
        m.ThemRule(rate: 0m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 500_000m, noTang: 100_000m);
        Assert.Equal(100_000m, k.DebtBalance);
        BatDau(m);
        var phieu = Guid.NewGuid();

        var kq = await TraAsync(m, k.Id, bill, phieu, t: 500_000m, v: 200_000m, vTruoc: 0m, tienHangTra: 200_000m, noGiam: 40_000m);

        Assert.Equal(new KetQuaDaoDiem(0m, 0m), kq);
        Assert.Equal([(k.Id, 200_000m, 0m, 40_000m, NguonTra)],
            m.SoKhach.CuocTra.Select(c => (c.KhachId!.Value, c.TienHangTra, c.DiemThuHoi, c.NoGiam, c.Nguon)));
        Assert.Equal(1, m.SoKhach.TongSoLanGoi);
        Assert.DoesNotContain(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.Reversal);
        Assert.Equal(0, m.Entries.TongSoLanGhi);
        Assert.Equal(300_000m, k.AccumulatedAmount);
        Assert.Equal(60_000m, k.DebtBalance);
        Assert.Contains(m.LogCong.Dong, d => d.NoiDung.Contains("[LOY-A3-NOOP]"));
    }

    [Fact]
    public async Task BR009_A3_T_bang_0_voi_E_duong__0_Reversal_so_khach_van_1_lan_log_NOOP()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);

        var kq = await TraAsync(m, k.Id, bill, Guid.NewGuid(), t: 0m, v: 0m, vTruoc: 0m, tienHangTra: 0m, noGiam: 5_000m);

        Assert.Equal(new KetQuaDaoDiem(0m, 0m), kq);
        Assert.DoesNotContain(m.Entries.TatCa, e => e.EntryType == LoyaltyLedgerEntryType.Reversal);
        Assert.Single(m.SoKhach.CuocTra);
        Assert.Contains(m.LogCong.Dong, d => d.NoiDung.Contains("[LOY-A3-NOOP]"));
    }

    [Fact]
    public async Task BR009_A3_E_khong_duong_thi_tham_so_rac_KHONG_NEM__no_op_diem_va_van_goi_so_khach()
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();
        m.ThemRule(rate: 0m);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 100_000m);
        BatDau(m);

        // T âm, V > T, V_trước > V — nhưng E = 0 ⇒ no-op phần điểm xét TRƯỚC (SRS §6.2 0015).
        var kq = await TraAsync(m, k.Id, bill, Guid.NewGuid(), t: -5m, v: 10m, vTruoc: 20m);

        Assert.Equal(new KetQuaDaoDiem(0m, 0m), kq);
        Assert.Single(m.SoKhach.CuocTra);
    }

    [Theory]
    [InlineData("-1", "0", "0")]       // T < 0 với E > 0
    [InlineData("600000", "50", "100")] // V < V_trước
    [InlineData("600000", "700000", "0")] // V > T
    [InlineData("600000", "100", "-1")] // V_trước < 0
    public async Task BR021_A3_0015_tham_so_sai_NEM_TRUOC_khi_goi_so_khach_0_ghi(string t, string v, string vTruoc)
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var chenTruoc = m.Entries.ThuTuChen.Count;
        static decimal D(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        var ex = await NemTraAsync(m, k.Id, bill, Guid.NewGuid(), D(t), D(v), D(vTruoc));

        Assert.Equal(LoyaltyErrorCodes.InvalidReturnParameters, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Equal(chenTruoc, m.Entries.ThuTuChen.Count);
        Assert.Equal(60m, k.Points);
    }

    [Fact]
    public async Task BR021_A3_cong_thuc_Floor2_luy_ke__tra_het_3_phieu_100k_300k_600k_tren_E_60__10_20_30__Sigma_bang_E__lo_va_Points_ve_0()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m); // E = 60
        var r = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var k1 = await TraAsync(m, k.Id, bill, r[0], 600_000m, 100_000m, 0m, 100_000m);
        var k2 = await TraAsync(m, k.Id, bill, r[1], 600_000m, 300_000m, 100_000m, 200_000m);
        var k3 = await TraAsync(m, k.Id, bill, r[2], 600_000m, 600_000m, 300_000m, 300_000m);

        Assert.Equal([10m, 20m, 30m], [k1.DiemThuHoi, k2.DiemThuHoi, k3.DiemThuHoi]);
        Assert.Equal([10m, 20m, 30m], [k1.DiemDaDao, k2.DiemDaDao, k3.DiemDaDao]);
        foreach (var (phieu, x) in r.Zip(new[] { 10m, 20m, 30m }))
        {
            var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailReturn, phieu);
            Assert.Equal(-x, rev.AmountDelta);
        }

        Assert.Equal(0m, k.Points);
        Assert.Equal(0m, TongLo(m));
        Assert.Equal(0m, k.AccumulatedAmount);
        Assert.Equal(3, m.SoKhach.CuocTra.Count);
    }

    [Fact]
    public async Task BR021_A3_lam_tron_xuong_luy_ke__E_25_chia_3_dong_bang_nhau__8_33_8_33_8_34__Sigma_25()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 250_000m); // E = 25
        var a = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 300m, 100m, 0m);
        var b = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 300m, 200m, 100m);
        var c = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 300m, 300m, 200m);

        Assert.Equal([8.33m, 8.33m, 8.34m], [a.DiemThuHoi, b.DiemThuHoi, c.DiemThuHoi]);
        Assert.Equal(25m, a.DiemThuHoi + b.DiemThuHoi + c.DiemThuHoi);
        Assert.Equal(0m, k.Points);
    }

    [Fact]
    public async Task BR021_A3_BalanceAfter_cua_Reversal_bang_Points_doc_lai__ReferenceType_RetailReturn()
    {
        var (m, k, bill, _) = await HoaDonAsync(diemDau: 15m, tienHang: 600_000m);
        var phieu = Guid.NewGuid();

        await TraAsync(m, k.Id, bill, phieu, 600_000m, 300_000m, 0m, 300_000m);

        var rev = Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailReturn, phieu);
        Assert.Equal(-30m, rev.AmountDelta);
        Assert.Equal(45m, k.Points);
        Assert.Equal(45m, rev.BalanceAfter);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(phieu), rev.ReferenceId);
        Assert.NotNull(rev.RuleId);
    }

    [Fact]
    public async Task BR016_A3_giam_lo_GOC_truoc_roi_FIFO_NULLS_LAST__lo_goc_con_2_phan_con_lai_lay_o_lo_han_gan_truoc_lo_khong_han_cuoi()
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach(20m);
        var tk = m.ThemTaiKhoan(k.Id);
        var loHan5 = m.ThemLo(tk, 10m, expires: Luc.AddDays(5));
        var loKhongHan = m.ThemLo(tk, 10m, expires: null);
        m.ThemRule(rate: 0.0001m, expiryDays: 30);
        var bill = Guid.NewGuid();
        await BanAsync(m, k.Id, bill, 200_000m); // E = 20 ⇒ lô gốc 20 (hạn +30)
        var loGoc = Assert.Single(m.Lots.TatCa, l => l.SourceLedgerEntryId != Guid.Empty && l.OriginalAmount == 20m);
        BatDau(m);

        // Trả nửa (10): lấy ở LÔ GỐC dù lô hạn +5 đáng lẽ đi trước.
        await TraAsync(m, k.Id, bill, Guid.NewGuid(), 200_000m, 100_000m, 0m);
        Assert.Equal(10m, loGoc.RemainingAmount);
        Assert.Equal(10m, loHan5.RemainingAmount);
        Assert.Equal(10m, loKhongHan.RemainingAmount);

        // Lô gốc đã bị tiêu bớt ⇒ còn 2.
        LoyaltyLotAllocator.ReduceForReversal([loGoc], 8m, null);
        k.GhiNhanMuaHang(0m, 0m, 8m, 0m); // giữ Points khớp lô
        await TraAsync(m, k.Id, bill, Guid.NewGuid(), 200_000m, 200_000m, 100_000m); // thu nốt 10 = Floor2(20×1) − Floor2(20×0,5)

        Assert.Equal(0m, loGoc.RemainingAmount);        // gốc hết trước
        Assert.Equal(2m, loHan5.RemainingAmount);       // rồi FIFO: hạn gần nhất…
        Assert.Equal(10m, loKhongHan.RemainingAmount);  // …lô không hạn xếp CUỐI, không bị đụng
    }

    [Fact]
    public async Task BR017_A3_kep_Points_nho_hon_diemThuHoi__Reversal_la_so_thuc__KetQua_phan_biet_danh_nghia_va_thuc__Warning__Sigma_lo_bang_Points()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 50m, 0m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 50m, null);
        Assert.Equal(10m, k.Points);
        var phieu = Guid.NewGuid();

        var kq = await TraAsync(m, k.Id, bill, phieu, 600_000m, 600_000m, 0m, 600_000m);

        Assert.Equal(new KetQuaDaoDiem(60m, 10m), kq);
        Assert.Equal(-10m, Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailReturn, phieu).AmountDelta);
        Assert.Equal(0m, k.Points);
        Assert.Equal(0m, TongLo(m));
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-A3-KEP]"));
        Assert.DoesNotContain(m.LogCong.Dong, d => d.Muc == LogLevel.Critical); // giảm lô đúng số THỰC ⇒ không báo thiếu lô oan
    }

    [Fact]
    public async Task BR017_A3_kep_ve_0__Points_het__van_ghi_MOT_Reversal_bang_0_khong_NEM()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        k.GhiNhanMuaHang(0m, 0m, 60m, 0m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 60m, null);
        var phieu = Guid.NewGuid();

        var kq = await TraAsync(m, k.Id, bill, phieu, 600_000m, 600_000m, 0m);

        Assert.Equal(new KetQuaDaoDiem(60m, 0m), kq);
        Assert.Equal(0m, Mot(m, LoyaltyLedgerEntryType.Reversal, LoyaltyConsts.ReferenceTypes.RetailReturn, phieu).AmountDelta);
    }

    [Fact]
    public async Task BR017_A3_thieu_lo__lo_ve_0_log_Critical_KHONG_NEM()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        LoyaltyLotAllocator.ReduceForReversal(m.Lots.TatCa, 40m, null); // lô chỉ còn 20, Points vẫn 60

        var kq = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 600_000m, 0m);

        Assert.Equal(60m, kq.DiemDaDao);
        Assert.Equal(0m, TongLo(m));
        Assert.Contains(m.LogCong.Dong, d => d.Muc == LogLevel.Critical && d.NoiDung.Contains("[LOY-RECON]"));
    }

    [Fact]
    public async Task BR009_A3_khach_khong_ton_tai_NEM_0008_0_goi_so_khach_0_ghi()
    {
        var m = new MoiTruongCong();

        var ex = await NemTraAsync(m, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, 50m, 0m);

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Equal(0, m.TongGhiLoyalty);
    }

    [Fact]
    public async Task BR009_A3_Earn_cua_khach_khac_NEM_0008_0_goi_so_khach()
    {
        var (m, _, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var khac = m.ThemKhach();
        BatDau(m);

        var ex = await NemTraAsync(m, khac.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m);

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Theory]
    [InlineData("khach_rong")]
    [InlineData("hoa_don_rong")]
    [InlineData("phieu_rong")]
    [InlineData("nguon_rong")]
    public async Task BR009_A3_id_rong_hoac_Nguon_trong_NEM_0008_truoc_khoa_va_moi_tac_dung_phu(string truong)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => m.Cong.GhiNhanDaoDiemTraHangBanLeAsync(
            truong == "khach_rong" ? Guid.Empty : k.Id,
            truong == "hoa_don_rong" ? Guid.Empty : Guid.NewGuid(),
            truong == "phieu_rong" ? Guid.Empty : Guid.NewGuid(),
            100m, 50m, 0m, 50m, 0m,
            truong == "nguon_rong" ? "" : NguonTra));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Theory]
    [InlineData("tienHangTra")]
    [InlineData("noGiam")]
    public async Task BR009_A3_tienHangTra_am_hoac_noGiam_am_NEM_ArgumentOutOfRange(string truong)
    {
        var m = new MoiTruongCong();
        var k = m.ThemKhach();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => TraAsync(
            m, k.Id, Guid.NewGuid(), Guid.NewGuid(), 100m, 50m, 0m,
            tienHangTra: truong == "tienHangTra" ? -1m : 0m, noGiam: truong == "noGiam" ? -1m : 0m));

        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
    }

    [Fact]
    public async Task BR014_DEFECT1_A3_thu_tu_khoa__Redeem_roi_Reverse_TRUOC_doc_khach__nha_dung_1_lan_ca_hai()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var phieu = Guid.NewGuid();

        await TraAsync(m, k.Id, bill, phieu, 600_000m, 100_000m, 0m, 100_000m);

        Assert.Equal(
            [
                $"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}",
                $"khoa:{LoyaltyConsts.LockKeys.Reverse(null, k.Id, bill, phieu)}",
                "khach",
            ],
            m.NhatKy.Take(3));
        Assert.Equal(LoyaltyConsts.LockKeys.Timings.RedeemWait, m.Khoa.DaXin[0].ChoToiDa);
        Assert.Equal(LoyaltyConsts.LockKeys.Timings.DefaultWait, m.Khoa.DaXin[1].ChoToiDa);
        Assert.Equal(2, m.Khoa.TayGiu.Count);
        Assert.All(m.Khoa.TayGiu, h => Assert.Equal(0, h.SoLanNha));
        await m.Uow.CompleteAsync();
        m.Uow.Dispose();
        Assert.All(m.Khoa.TayGiu, h => Assert.Equal(1, h.SoLanNha));
    }

    [Fact]
    public async Task BR004_A3_0014_so_khach_lech_NEM_0_Reversal()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        m.SoKhach.SauKhiGhi = () =>
        {
            k.GhiNhanMuaHang(0m, 1m, 0m, 0m);
            return Task.CompletedTask;
        };
        var chenTruoc = m.Entries.ThuTuChen.Count;

        var ex = await NemTraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m);

        Assert.Equal(LoyaltyErrorCodes.BalanceMismatch, ex.Code);
        Assert.Single(m.SoKhach.CuocTra);
        Assert.Equal(chenTruoc, m.Entries.ThuTuChen.Count);
    }

    [Fact]
    public async Task BR014_A3_AbpDbConcurrencyException_thanh_0005_voi_inner_goc_va_retailReturnId__loi_khac_giu_nguyen()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var phieu = Guid.NewGuid();
        var goc = new AbpDbConcurrencyException("xmin lệch");
        m.Uow.KhiLuu = () => throw goc;

        var ex = await NemTraAsync(m, k.Id, bill, phieu, 600_000m, 100_000m, 0m);

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Same(goc, ex.InnerException);
        Assert.Equal(phieu, ex.Data["retailReturnId"]);

        var khac = new InvalidOperationException("khác");
        m.Uow.KhiLuu = () => throw khac;
        Assert.Same(khac, await Assert.ThrowsAsync<InvalidOperationException>(
            () => TraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m)));
    }

    [Theory]
    [InlineData("redeem")]
    [InlineData("reverse")]
    public async Task BR014_A3_khoa_Redeem_hoac_Reverse_ban_NEM_0005_0_goi_so_khach(string khoaBan)
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var phieu = Guid.NewGuid();
        m.Khoa.BanTheoTen.Add(khoaBan == "redeem"
            ? LoyaltyConsts.LockKeys.Redeem(null, k.Id)
            : LoyaltyConsts.LockKeys.Reverse(null, k.Id, bill, phieu));

        var ex = await NemTraAsync(m, k.Id, bill, phieu, 600_000m, 100_000m, 0m);

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal(0, m.SoKhach.TongSoLanGoi);
        Assert.Equal(60m, k.Points);
    }

    [Fact]
    public async Task BR005_A3_Customers_loi_so_khach_lan_nguyen_instance_0_Reversal()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        var loi = new BusinessException("eCommerce:Customers:9999");
        m.SoKhach.Nem = loi;

        var bat = await NemTraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m);

        Assert.Same(loi, bat);
    }

    [Fact]
    public async Task BR009_A3_khong_NEM_0009_khi_account_Suspended__duong_sua_sai()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);
        m.Accounts.TatCa.Single().Suspend("khoá");

        var kq = await TraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m);

        Assert.Equal(10m, kq.DiemDaDao);
    }

    [Fact]
    public async Task BR019_A3_log_khong_chua_Email_Phone_Ten()
    {
        var (m, k, bill, _) = await HoaDonAsync(tienHang: 600_000m);

        await TraAsync(m, k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m);

        Assert.Contains(m.LogCong.Dong, d => d.NoiDung.Contains("[LOY-A3]"));
        Assert.All(m.LogCong.Dong, d =>
        {
            Assert.DoesNotContain("@example.com", d.NoiDung);
            Assert.DoesNotContain("0912345678", d.NoiDung);
            Assert.DoesNotContain("Nguyen Van A", d.NoiDung);
        });
    }
}

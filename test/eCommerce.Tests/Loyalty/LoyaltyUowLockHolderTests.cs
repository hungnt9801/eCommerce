using eCommerce.Loyalty.Tests.HaTang;
using Microsoft.Extensions.Logging;
using Volo.Abp;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-2` — `LoyaltyUowLockHolder` (`LOY-001-arch` §6.2, `G6`): khoá phân tán **giữ tới hết UoW**, nhả **đúng 1 lần**
/// qua 3 đường (`OnCompleted` / `Failed` / `Disposed`). UoW giả có sự kiện thật (`UowLoy`); khoá giả đếm số lần nhả từng tay giữ.
///
/// 🚨 Ca bắt buộc của `be.qaTodo`: nhả 1 lần ở cả 3 đường · lỗi nhả chỉ log · không UoW ⇒ `InvalidOperationException` ·
/// `TryAcquire` null ⇒ `0005` và KHÔNG đăng ký nhả.
/// </summary>
public class LoyaltyUowLockHolderTests
{
    private static readonly TimeSpan Cho = TimeSpan.FromSeconds(7);

    private static (LoyaltyUowLockHolder Holder, KhoaLoy Khoa, UowManagerLoy Mgr, UowLoy Uow, LogGhi<LoyaltyUowLockHolder> Log) Dung()
    {
        var khoa = new KhoaLoy();
        var mgr = new UowManagerLoy();
        var log = new LogGhi<LoyaltyUowLockHolder>();
        var uow = mgr.MoUowChungTu();
        return (new LoyaltyUowLockHolder(khoa, mgr, log), khoa, mgr, uow, log);
    }

    [Fact]
    public async Task BR018_giu_khoa_xin_dung_ten_va_thoi_han_cho__chua_ket_thuc_UoW_thi_0_lan_nha()
    {
        var (holder, khoa, _, uow, _) = Dung();

        await holder.GiuDenHetUowAsync("loyalty:redeem:host:abc", Cho);

        Assert.Equal([("loyalty:redeem:host:abc", Cho)], khoa.DaXin);
        Assert.Single(khoa.TayGiu);
        Assert.Equal(0, khoa.TongSoLanNha); // KHÁC `await using`: ra khỏi hàm KHÔNG nhả
        Assert.Equal(1, uow.SoOnCompletedDangKy);
        Assert.Equal(1, uow.SoFailedDangKy);
        Assert.Equal(1, uow.SoDisposedDangKy);
    }

    [Fact]
    public async Task BR018_nha_1_lan_o_duong_OnCompleted__roi_Disposed_khong_nha_lan_hai()
    {
        var (holder, khoa, _, uow, _) = Dung();
        await holder.GiuDenHetUowAsync("k1", Cho);

        await uow.CompleteAsync();
        Assert.Equal(1, khoa.TongSoLanNha);

        uow.Dispose();
        Assert.Equal(1, khoa.TongSoLanNha);
    }

    [Fact]
    public async Task BR018_nha_1_lan_o_duong_Failed__roi_Disposed_khong_nha_lan_hai()
    {
        var (holder, khoa, _, uow, _) = Dung();
        await holder.GiuDenHetUowAsync("k1", Cho);

        uow.GiaLapThatBai(); // bắn Failed rồi Dispose

        Assert.Equal(1, khoa.TongSoLanNha);
    }

    [Fact]
    public async Task BR018_nha_1_lan_o_duong_Disposed_khi_UoW_bi_bo_ma_khong_Complete_khong_Failed()
    {
        var (holder, khoa, _, uow, _) = Dung();
        await holder.GiuDenHetUowAsync("k1", Cho);

        uow.Dispose();

        Assert.Equal(1, khoa.TongSoLanNha);
    }

    [Fact]
    public async Task BR018_nhieu_khoa_trong_cung_UoW_moi_khoa_nha_dung_1_lan()
    {
        var (holder, khoa, _, uow, _) = Dung();
        await holder.GiuDenHetUowAsync("account", Cho);
        await holder.GiuDenHetUowAsync("redeem", Cho);

        await uow.CompleteAsync();
        uow.Dispose();

        Assert.Equal(2, khoa.TayGiu.Count);
        Assert.All(khoa.TayGiu, h => Assert.Equal(1, h.SoLanNha));
    }

    [Fact]
    public async Task BR018_loi_nha_khoa_chi_log_Error_khong_nem_o_ca_3_duong()
    {
        // Mỗi đường một UoW riêng, khoá luôn NÉM lúc nhả.
        foreach (var duong in new[] { "complete", "failed", "dispose" })
        {
            var (holder, khoa, _, uow, log) = Dung();
            khoa.NemKhiNha = true;
            await holder.GiuDenHetUowAsync("k-loi", Cho);

            switch (duong)
            {
                case "complete":
                    await uow.CompleteAsync(); // không ném
                    break;
                case "failed":
                    uow.GiaLapThatBai();       // không ném
                    break;
                default:
                    uow.Dispose();             // không ném
                    break;
            }

            Assert.Equal(1, khoa.TongSoLanNha);
            var dong = Assert.Single(log.Dong);
            Assert.Equal(LogLevel.Error, dong.Muc);
            Assert.Contains("LOY-NHA-KHOA", dong.NoiDung);
            Assert.Contains("k-loi", dong.NoiDung);
            Assert.IsType<InvalidOperationException>(dong.Loi);
        }
    }

    [Fact]
    public async Task BR018_khong_co_UoW_NEM_InvalidOperationException_va_KHONG_xin_khoa()
    {
        var khoa = new KhoaLoy();
        var mgr = new UowManagerLoy(); // Current = null
        var holder = new LoyaltyUowLockHolder(khoa, mgr, new LogGhi<LoyaltyUowLockHolder>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => holder.GiuDenHetUowAsync("k1", Cho));

        Assert.Empty(khoa.DaXin);
    }

    [Fact]
    public async Task BR014_TryAcquire_null_NEM_0005_voi_khoa_va_thoi_han__KHONG_dang_ky_nha()
    {
        var (holder, khoa, _, uow, log) = Dung();
        khoa.LuonBan = true;

        var ex = await Assert.ThrowsAsync<BusinessException>(() => holder.GiuDenHetUowAsync("k-ban", Cho));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal("k-ban", ex.Data["khoa"]);
        Assert.Equal(7d, ex.Data["choGiay"]);
        Assert.Equal(0, uow.SoOnCompletedDangKy);
        Assert.Equal(0, uow.SoFailedDangKy);
        Assert.Equal(0, uow.SoDisposedDangKy);
        Assert.Empty(khoa.TayGiu);
        await uow.CompleteAsync();
        uow.Dispose();
        Assert.Empty(log.Dong);
    }

    [Fact]
    public async Task BR018_dang_ky_nha_that_bai_thi_nha_NGAY_roi_nem_tiep__khong_de_khoa_mo_coi()
    {
        var (holder, khoa, _, uow, _) = Dung();
        uow.NemKhiDangKyOnCompleted = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => holder.GiuDenHetUowAsync("k1", Cho));

        Assert.Equal(1, Assert.Single(khoa.TayGiu).SoLanNha);
    }

    [Fact]
    public async Task BR018_ten_khoa_rong_NEM_ArgumentException_truoc_khi_xin_khoa()
    {
        var (holder, khoa, _, _, _) = Dung();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => holder.GiuDenHetUowAsync(" ", Cho));

        Assert.Empty(khoa.DaXin);
    }
}

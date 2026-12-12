using eCommerce.Loyalty.Tests.HaTang;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-2` — `LoyaltyAccountResolver` (`LOY-001-arch` §3.1 "Quy tắc chung"): lấy-hoặc-tạo account LƯỜI.
/// Có sẵn ⇒ 0 khoá/0 ghi · chưa có ⇒ khoá `Account` → double-check → tạo trong UoW `requiresNew` · `23505` ⇒ đọc lại của người khác ·
/// lỗi khác KHÔNG nuốt. 📌 `23505` THẬT + UoW `requiresNew` THẬT: `eCommerce.IntegrationTests/PostgreSqlLoyaltyCong*`.
/// </summary>
public class LoyaltyAccountResolverTests
{
    [Fact]
    public async Task BR003_account_co_san_thi_khong_khoa_khong_ghi_khong_mo_UoW_con_va_tra_cung_instance()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var co = m.ThemTaiKhoan(khach.Id);

        var kq = await m.Resolver.LayHoacTaoAsync(khach.Id);

        Assert.Same(co, kq);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Empty(m.UowManager.LanBegin);
        Assert.Equal(0, m.Accounts.TongSoLanGhi);
    }

    [Fact]
    public async Task BR003_chua_co_thi_khoa_Account_dung_ten_va_thoi_han__tao_trong_UoW_requiresNew_transactional_va_Complete()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();

        var kq = await m.Resolver.LayHoacTaoAsync(khach.Id);

        Assert.Equal([(LoyaltyConsts.LockKeys.Account(null, khach.Id), LoyaltyConsts.LockKeys.Timings.DefaultWait)], m.Khoa.DaXin);
        Assert.Equal("loyalty:account:host:" + khach.Id, m.Khoa.DaXin[0].Ten); // tenant null ⇒ "host"
        var begin = Assert.Single(m.UowManager.LanBegin);
        Assert.True(begin.RequiresNew);
        Assert.True(begin.IsTransactional);
        var uowCon = m.UowManager.Uows.Single(u => !ReferenceEquals(u, m.Uow));
        Assert.True(uowCon.IsCompleted);
        Assert.True(uowCon.IsDisposed);
        Assert.Same(m.Uow, m.UowManager.Current); // trả `Current` về UoW của chứng từ

        Assert.Equal(1, m.Accounts.SoLanChen);
        Assert.Equal(khach.Id, kq.CustomerId);
        Assert.Equal(LoyaltyAccountStatus.Active, kq.Status);
        Assert.Null(kq.TenantId);
        Assert.Single(m.Khoa.TayGiu);
        Assert.Equal(0, m.Khoa.TongSoLanNha); // khoá giữ tới hết UoW CHỨNG TỪ
    }

    [Fact]
    public async Task BR003_ten_khoa_dung_TenantId_khi_co_tenant_va_account_tao_ra_mang_TenantId()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var tenantId = Guid.NewGuid();

        LoyaltyAccount kq;
        using (m.Tenant.Change(tenantId))
        {
            kq = await m.Resolver.LayHoacTaoAsync(khach.Id);
        }

        Assert.Equal($"loyalty:account:{tenantId}:{khach.Id}", Assert.Single(m.Khoa.DaXin).Ten);
        Assert.Equal(tenantId, kq.TenantId);
    }

    [Fact]
    public async Task BR014_double_check_sau_khi_khoa__nguoi_khac_vua_tao_xong_trong_luc_cho_khoa_thi_dung_lai_khong_ghi()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var cuaNguoiKhac = new LoyaltyAccount(Guid.NewGuid(), null, khach.Id);
        m.Khoa.KhiXin = _ => m.Accounts.Them(cuaNguoiKhac); // tạo xong NGAY trong lúc ta xin khoá

        var kq = await m.Resolver.LayHoacTaoAsync(khach.Id);

        Assert.Same(cuaNguoiKhac, kq);
        Assert.Equal(0, m.Accounts.TongSoLanGhi);
        Assert.Empty(m.UowManager.LanBegin); // chưa kịp mở UoW con
    }

    [Theory]
    [InlineData(false)] // SqlState ngay ở exception ngoài cùng
    [InlineData(true)]  // SqlState nằm sâu trong InnerException (EF bọc `DbUpdateException`)
    public async Task BR014_23505_nguoi_khac_vua_tao_thi_doc_lai_account_cua_ho__UoW_con_KHONG_Complete(bool longSau)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var cuaNguoiKhac = new LoyaltyAccount(Guid.NewGuid(), null, khach.Id);
        m.Accounts.TruocKhiChen = _ =>
        {
            m.Accounts.Them(cuaNguoiKhac); // người khác commit xong ngay trước lần chèn của ta
            throw longSau
                ? new DbUpdateException("save", new LoiSqlGia("23505"))
                : new LoiSqlGia("23505");
        };

        var kq = await m.Resolver.LayHoacTaoAsync(khach.Id);

        Assert.Same(cuaNguoiKhac, kq);
        var uowCon = m.UowManager.Uows.Single(u => !ReferenceEquals(u, m.Uow));
        Assert.False(uowCon.IsCompleted); // UoW con bị bỏ (rollback) — KHÔNG commit sau lỗi
        Assert.True(uowCon.IsDisposed);
        Assert.Same(m.Uow, m.UowManager.Current);
    }

    [Theory]
    [InlineData("23503")] // FK violation
    [InlineData("23514")] // CHECK violation
    [InlineData("40001")] // serialization failure
    public async Task BR014_loi_SQL_khac_23505_KHONG_bi_nuot(string sqlState)
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var loi = new LoiSqlGia(sqlState);
        m.Accounts.TruocKhiChen = _ => throw loi;

        var bat = await Assert.ThrowsAsync<LoiSqlGia>(() => m.Resolver.LayHoacTaoAsync(khach.Id));

        Assert.Same(loi, bat);
    }

    [Fact]
    public async Task BR014_loi_khong_lien_quan_SQL_khong_bi_nuot()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        var loi = new InvalidOperationException("hỏng");
        m.Accounts.TruocKhiChen = _ => throw loi;

        var bat = await Assert.ThrowsAsync<InvalidOperationException>(() => m.Resolver.LayHoacTaoAsync(khach.Id));

        Assert.Same(loi, bat);
    }

    [Fact]
    public async Task BR014_23505_nhung_doc_lai_van_khong_thay_account_thi_NEM_0004_khong_tra_null()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.Accounts.TruocKhiChen = _ => throw new LoiSqlGia("23505"); // không ai thật sự tạo ⇒ dữ liệu bất thường

        var ex = await Assert.ThrowsAsync<BusinessException>(() => m.Resolver.LayHoacTaoAsync(khach.Id));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, ex.Code);
    }

    [Fact]
    public async Task BR003_customerId_rong_NEM_0008_va_0_khoa()
    {
        var m = new MoiTruongCong();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => m.Resolver.LayHoacTaoAsync(Guid.Empty));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, ex.Code);
        Assert.Empty(m.Khoa.DaXin);
        Assert.Equal(0, m.Accounts.TongSoLanGhi);
    }

    [Fact]
    public async Task BR014_khoa_Account_ban_thi_NEM_0005_va_khong_tao()
    {
        var m = new MoiTruongCong();
        var khach = m.ThemKhach();
        m.Khoa.LuonBan = true;

        var ex = await Assert.ThrowsAsync<BusinessException>(() => m.Resolver.LayHoacTaoAsync(khach.Id));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, ex.Code);
        Assert.Equal(0, m.Accounts.TongSoLanGhi);
        Assert.Empty(m.UowManager.LanBegin);
    }
}

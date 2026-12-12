using eCommerce.Messaging;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` vòng sửa REV `W31-4` (`D-503` Q2, **`D-504`**) — khoá **mã `Messaging:0001` ngoài guard** và **nhận diện `23505` theo TÊN index**:
/// (i) giá trị hằng khớp mã gốc; (ii) module Loyalty **không** chứa token `MessagingErrorCodes` (B2 `D-490` (2)); (iii) chuỗi mã `Messaging` chỉ ở **một** tệp;
/// (iv) `TC-55` — `LoyaltyViPhamRangBuoc.LaTrungTheoTen`. Khuôn `AddressModuleKienTrucTests` TC27 (quét nguồn vì hằng `const` bị nội tuyến, phản chiếu không thấy).
/// </summary>
public class LoyaltyMaLoiMessagingTests
{
    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
        {
            d = d.Parent;
        }

        Assert.NotNull(d);
        return d!.FullName;
    }

    private static List<string> TepNguonLoyalty()
    {
        var tep = Directory.EnumerateFiles(Path.Combine(GocRepo(), "modules", "Loyalty"), "*.cs", SearchOption.AllDirectories)
            .Where(f =>
            {
                var t = f.Replace('\\', '/');
                return !t.Contains("/bin/", StringComparison.Ordinal) && !t.Contains("/obj/", StringComparison.Ordinal);
            })
            .ToList();
        Assert.True(tep.Count > 30, "quét không rỗng (chống xanh vô nghĩa)");
        return tep;
    }

    [Fact]
    public void D504_i_Hang_MaXungDotPayloadMessaging_bang_ma_goc_cua_Messaging()
    {
        Assert.Equal(MessagingErrorCodes.PayloadConflict, LoyaltyConsts.MaXungDotPayloadMessaging);
        Assert.Equal("eCommerce:Messaging:0001", LoyaltyConsts.MaXungDotPayloadMessaging);
    }

    [Fact]
    public void D504_ii_Module_Loyalty_0_tep_chua_token_MessagingErrorCodes()
    {
        var vi = TepNguonLoyalty()
            .Where(f => File.ReadAllText(f).Contains("MessagingErrorCodes", StringComparison.Ordinal))
            .Select(f => Path.GetFileName(f))
            .ToList();

        Assert.Empty(vi);
    }

    [Fact]
    public void D504_iii_Chuoi_ma_Messaging_chi_xuat_hien_o_LoyaltyConsts()
    {
        var chua = TepNguonLoyalty()
            .Where(f => File.ReadAllText(f).Contains("\"eCommerce:Messaging:", StringComparison.Ordinal))
            .Select(f => Path.GetFileName(f))
            .ToList();

        Assert.Equal(["LoyaltyConsts.cs"], chua);
    }

    // ═══ TC-55 — nhận diện 23505 theo TÊN index (không tham chiếu Npgsql) ════════════════════════════

    private sealed class PgGia(string? sqlState, string? tenRangBuoc) : Exception("pg gia")
    {
        public string? SqlState { get; } = sqlState;
        public string? ConstraintName { get; } = tenRangBuoc;
    }

    private sealed class KhongCoThuocTinh() : Exception("khong co SqlState/ConstraintName");

    [Theory]
    [InlineData("UX_LoyRedemptions_TenantId_OrderId")]
    [InlineData("UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId")]
    public void TC55_23505_dung_ten_index_o_lop_trong_cung_thi_nhan(string ten)
    {
        var ex = new InvalidOperationException("save", new InvalidOperationException("dbupdate", new PgGia("23505", ten)));

        Assert.True(LoyaltyViPhamRangBuoc.LaTrungTheoTen(ex, ten));
        Assert.True(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("23505", ten), ten)); // ở chính nó
    }

    [Fact]
    public void TC55_Ten_khac_SqlState_khac_hoac_khong_co_thuoc_tinh_thi_KHONG_nhan()
    {
        const string ten = LoyaltyConsts.IndexNames.UxRedemptionOrder;

        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("23505", LoyaltyConsts.IndexNames.UxAdjustmentTicket), ten)); // tên khác
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("23505", "ux_loyredemptions_tenantid_orderid"), ten));       // Ordinal: khác hoa/thường
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("23514", ten), ten));                                         // CHECK, không phải unique
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("40001", ten), ten));
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia(null, ten), ten));
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new PgGia("23505", null), ten));
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(new KhongCoThuocTinh(), ten));
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(null, ten));
    }

    [Fact]
    public void TC55_Chi_duyet_toi_da_10_lop_InnerException()
    {
        Exception ex = new PgGia("23505", LoyaltyConsts.IndexNames.UxRedemptionOrder);
        for (var i = 0; i < 9; i++)
        {
            ex = new InvalidOperationException("lop " + i, ex);
        }

        Assert.True(LoyaltyViPhamRangBuoc.LaTrungTheoTen(ex, LoyaltyConsts.IndexNames.UxRedemptionOrder)); // lớp thứ 10 — vừa đủ

        ex = new InvalidOperationException("lop 10", ex);
        Assert.False(LoyaltyViPhamRangBuoc.LaTrungTheoTen(ex, LoyaltyConsts.IndexNames.UxRedemptionOrder)); // lớp thứ 11 — ngoài trần
    }

    [Fact]
    public void TC55_Hang_ten_index_phia_EF_tro_vao_hang_Domain_mot_noi_go_chuoi()
    {
        Assert.Equal(LoyaltyConsts.IndexNames.UxRedemptionOrder, eCommerce.Loyalty.EntityFrameworkCore.LoyaltyDbContextModelCreatingExtensions.UxRedemptionOrder);
        Assert.Equal(LoyaltyConsts.IndexNames.UxAdjustmentTicket, eCommerce.Loyalty.EntityFrameworkCore.LoyaltyDbContextModelCreatingExtensions.UxAdjustmentTicket);
        Assert.True(LoyaltyConsts.IndexNames.UxAdjustmentTicket.Length <= 63, "tên index PostgreSQL ≤ 63 byte");
    }
}

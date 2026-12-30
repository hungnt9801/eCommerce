using eCommerce.Orders;

namespace eCommerce.Tests.Sales;

/// <summary>`REP-003-arch` §9.1 lát 6 — bảng ánh xạ huỷ/hoàn (§5.5) và hàm thuần <see cref="GhepKetQuaHoan"/> (`D-729` (2)).</summary>
public class Rep003AnhXaVaGhepHoanTests
{
    private static readonly DateTime Goc = new(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc);

    private static OrderStatusHistory Dong(OrderAxis truc, int den)
        => new(Guid.NewGuid(), Guid.NewGuid(), truc.ToString(), 0, den, StatusActorType.SystemJob, null, "X", null, 1, Goc);

    /// <summary>Phủ mọi trục và mọi số mà các enum trục đang dùng.</summary>
    private static List<string> Khop(Func<OrderStatusHistory, bool> luat)
        => (from truc in Enum.GetValues<OrderAxis>()
            from den in Enumerable.Range(0, 31)
            where luat(Dong(truc, den))
            select $"{truc}:{den}").Order(StringComparer.Ordinal).ToList();

    [Fact]
    public void Anh_xa_huy_du_hang_va_khong_thua()
        => Assert.Equal(["Closure:5", "Fulfillment:14", "Fulfillment:15", "Fulfillment:16"], Khop(AnhXaSuKienDon.LaDongHuy.Compile()));

    [Fact]
    public void Anh_xa_hoan_du_hang__PartiallyReturned_khong_tinh()
        => Assert.Equal(["Closure:4", "Fulfillment:8"], Khop(AnhXaSuKienDon.LaDongHoan.Compile()));

    private static Order DonVoi(FulfillmentStatus thucHien = FulfillmentStatus.Pending, ReturnStatus ketThuc = ReturnStatus.Open,
        bool daHuy = false)
    {
        var don = new Order(Guid.NewGuid(), "R6-AX", "web");
        typeof(Order).GetProperty(nameof(Order.FulfillmentStatus))!.SetValue(don, thucHien);
        typeof(Order).GetProperty(nameof(Order.ReturnStatus))!.SetValue(don, ketThuc);
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(don, daHuy);
        return don;
    }

    /// <summary>Vị từ "đơn đang huỷ / hoàn" (để tìm đơn thiếu dòng lịch sử) phải phủ cùng bộ trạng thái với bảng ánh xạ.</summary>
    [Fact]
    public void Don_dang_huy_hoan_du_hang_va_khong_thua()
    {
        var huy = AnhXaSuKienDon.DonDangHuy.Compile();
        var hoan = AnhXaSuKienDon.DonDangHoan.Compile();

        Assert.Equal([14, 15, 16], Enum.GetValues<FulfillmentStatus>().Where(x => huy(DonVoi(thucHien: x))).Select(x => (int)x).Order());
        Assert.Equal([8], Enum.GetValues<FulfillmentStatus>().Where(x => hoan(DonVoi(thucHien: x))).Select(x => (int)x).Order());
        Assert.Equal([5], Enum.GetValues<ReturnStatus>().Where(x => huy(DonVoi(ketThuc: x))).Select(x => (int)x).Order());
        Assert.Equal([4], Enum.GetValues<ReturnStatus>().Where(x => hoan(DonVoi(ketThuc: x))).Select(x => (int)x).Order());
        Assert.True(huy(DonVoi(daHuy: true)));
        Assert.False(hoan(DonVoi(daHuy: true)));
    }

    private static LanHoanCanGhep Lan(int so, OrderRefundStatus trangThai = OrderRefundStatus.Succeeded,
        ReturnRefundMethod cach = ReturnRefundMethod.Original)
        => new(Guid.NewGuid(), so, cach, trangThai);

    private static DongLichSuHoan DongKetQua(long version, ReturnRefundStatus den, int ngay,
        string truc = GhepKetQuaHoan.TrucTien, string lyDo = GhepKetQuaHoan.LyDoKetQuaCong)
        => new(version, truc, lyDo, (int)den, Goc.AddDays(ngay), Goc.AddDays(ngay).AddMinutes(1));

    private static MocHoanQuaCong Moc(LanHoanCanGhep lan, int ngay) => new(lan.RefundId, Goc.AddDays(ngay), Goc.AddDays(ngay).AddMinutes(1));

    /// <summary>`D-729` ⑥ (iv): một phiếu có lần cổng từ chối, một lần hoàn một phần, một lần hoàn nốt ở ba ngày.</summary>
    [Fact]
    public void Tu_choi__mot_phan__hoan_not__moi_khoan_dung_ngay_cua_no()
    {
        var tuChoi = Lan(1, OrderRefundStatus.Failed);
        var motPhan = Lan(2);
        var hoanNot = Lan(3);

        // Cố ý xáo: thứ tự theo AttemptNo và VersionAfter, không theo thứ tự đưa vào.
        var kq = GhepKetQuaHoan.Ghep(
            [hoanNot, tuChoi, motPhan],
            [
                DongKetQua(9, ReturnRefundStatus.Succeeded, 2),
                DongKetQua(5, ReturnRefundStatus.Failed, 0),
                DongKetQua(7, ReturnRefundStatus.Pending, 1),
            ]);

        Assert.Equal([Moc(motPhan, 1), Moc(hoanNot, 2)], kq);
    }

    /// <summary>Hoàn tay, lần chưa rõ, dòng "chốt tiền hoàn" và dòng trục khác không tham gia ghép.</summary>
    [Fact]
    public void Chi_xet_lan_qua_cong_thanh_cong_va_dong_ket_qua_thanh_cong()
    {
        var that = Lan(3);

        var kq = GhepKetQuaHoan.Ghep(
            [Lan(1, cach: ReturnRefundMethod.Manual), Lan(2, OrderRefundStatus.Unknown), that],
            [
                DongKetQua(1, ReturnRefundStatus.Unknown, 0),
                DongKetQua(2, ReturnRefundStatus.Succeeded, 1, lyDo: "CHOT_TIEN_HOAN"),
                DongKetQua(3, ReturnRefundStatus.Succeeded, 1, truc: "Lifecycle"),
                DongKetQua(4, ReturnRefundStatus.Succeeded, 3),
            ]);

        Assert.Equal([Moc(that, 3)], kq);
    }

    [Theory]
    [InlineData(0)] // thiếu dòng lịch sử
    [InlineData(1)]
    [InlineData(3)] // thừa dòng lịch sử
    public void Lech_so_luong__MOI_lan_cua_phieu_co_hai_moc_trong(int soDong)
    {
        var lan = new[] { Lan(1), Lan(2) };

        var kq = GhepKetQuaHoan.Ghep(lan, Enumerable.Range(1, soDong).Select(i => DongKetQua(i, ReturnRefundStatus.Pending, i)));

        Assert.Equal(lan.Select(x => new MocHoanQuaCong(x.RefundId, null, null)), kq);
    }
}

using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-002` lát 2d1 — bao đóng S (`REP-002-arch` §5.4) trên bộ nạp giả: hội tụ, TC-42 ⑪ ca A/ca B, TC-83 (b)–(d).</summary>
public class BaoDongNgayTests
{
    private static readonly DateOnly Ngay28 = new(2026, 11, 28);
    private static readonly DateOnly Ngay29 = new(2026, 11, 29);
    private static readonly DateOnly Ngay30 = new(2026, 11, 30);
    private static readonly DateOnly Ngay01 = new(2026, 12, 1);
    private static readonly DateOnly Ngay05 = new(2026, 12, 5);

    private static KyDaChot Ky(DateOnly tu, DateOnly den) => new(Guid.NewGuid(), tu, den, new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc));

    private static readonly KyDaChot Thang11 = Ky(new(2026, 11, 1), Ngay30);

    private static DateTime Trua(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc);

    private static MocVanDon Moc(DateOnly giao, DateOnly? xacNhan = null) => new(Trua(giao), Trua(xacNhan ?? giao));

    private static DonCanXep Don(MocVanDon? moc, DateOnly[]? ngayCu = null, bool daHuy = false)
        => new(Guid.NewGuid(), daHuy, moc, ngayCu ?? []);

    /// <summary>Bộ nạp giả: ô D trả đơn đang có fact ở D và đơn có mốc giao hoặc xác nhận rơi vào D — đúng hai nguồn ứng viên thật.</summary>
    private sealed class BoNapGia(params DonCanXep[] don)
    {
        public List<DateOnly> DaNap { get; } = [];

        public Task<IReadOnlyList<DonCanXep>> Nap(DateOnly ngay)
        {
            DaNap.Add(ngay);

            return Task.FromResult<IReadOnlyList<DonCanXep>>(don
                .Where(x => x.NgayCu.Contains(ngay)
                            || (x.VanDon is { } m
                                && (NgayKinhDoanh.TuUtc(m.MocGiaoUtc) == ngay || NgayKinhDoanh.TuUtc(m.XacNhanUtc) == ngay)))
                .ToList());
        }
    }

    private static Task<KetQuaBaoDong<DonCanXep>> Chay(
        BoNapGia bo, DateOnly[]? yeuCau = null, DonCanXep[]? mam = null, KyDaChot[]? ky = null)
        => BaoDongNgay.TinhAsync<DonCanXep>(yeuCau ?? [], mam ?? [], bo.Nap, ky ?? [], 7);

    private static (DateOnly, Guid)[] XepVao(KetQuaBaoDong<DonCanXep> kq)
        => kq.DonTheoNgay.SelectMany(x => x.Value.Select(d => (x.Key, d.OrderId))).OrderBy(x => x.Key).ToArray();

    private static async Task<string?> MaLoi(Task viec) => (await Assert.ThrowsAsync<BusinessException>(() => viec)).Code;

    [Fact]
    public async Task Khong_co_ngay_yeu_cau_va_don_mam__S_rong__khong_nap()
    {
        var bo = new BoNapGia();

        var kq = await Chay(bo);

        Assert.Empty(kq.CacNgay);
        Assert.Empty(kq.DonTheoNgay);
        Assert.Empty(bo.DaNap);
    }

    [Fact]
    public async Task Ngay_yeu_cau_khong_co_don__van_thuoc_S_de_o_duoc_lam_rong()
    {
        var bo = new BoNapGia();

        var kq = await Chay(bo, yeuCau: [Ngay30, Ngay29, Ngay30]);

        Assert.Equal([Ngay29, Ngay30], kq.CacNgay);
        Assert.Equal([Ngay29, Ngay30], bo.DaNap);   // ngày nhỏ trước, mỗi ngày một lần
        Assert.Empty(kq.DonTheoNgay);
    }

    /// <summary>TC-83 (b): tháng 11 chốt 17:00 giờ VN ngày 30/11, đơn giao và đối soát 20:00 cùng ngày, chưa có fact.</summary>
    [Fact]
    public async Task TC83b_luot_tu_dong__chot_17h_giao_va_doi_soat_20h__nem_0011()
    {
        var haiMuoiGio = new DateTime(2026, 11, 30, 13, 0, 0, DateTimeKind.Utc);
        var ky = new KyDaChot(Guid.NewGuid(), new(2026, 11, 1), Ngay30, new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc));
        var don = Don(new MocVanDon(haiMuoiGio, haiMuoiGio));

        Assert.Equal(ReportingErrorCodes.KyDaChot, await MaLoi(Chay(new BoNapGia(don), mam: [don], ky: [ky])));
    }

    /// <summary>Đơn bị chặn chỉ lộ ra khi nạp ứng viên của một ngày (rebuild): vẫn ném, không bỏ qua lặng lẽ.</summary>
    [Fact]
    public async Task Don_bi_chan_tim_thay_qua_bo_nap_cua_ngay__nem_0011()
    {
        var don = Don(Moc(Ngay30, Ngay01), [Ngay05]);

        Assert.Equal(
            ReportingErrorCodes.KyDaChot,
            await MaLoi(Chay(new BoNapGia(don), yeuCau: [Ngay05], ky: [Thang11, Ky(Ngay01, Ngay01)])));
    }

    [Fact]
    public async Task Gio_lech_cua_luot_duoc_chuyen_toi_ham_xep_ngay()
    {
        var bayGioToi = new DateTime(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc);
        var don = Don(new MocVanDon(bayGioToi, bayGioToi));

        var kq = await BaoDongNgay.TinhAsync<DonCanXep>([], [don], new BoNapGia().Nap, [], 0);

        Assert.Equal([Ngay29], kq.CacNgay);
    }

    /// <summary>Chuỗi lan hai bước và một vòng quay lại: mỗi ngày nạp đúng một lần, mỗi đơn xếp đúng một lần.</summary>
    [Fact]
    public async Task Hoi_tu__lan_theo_chuoi_va_vong__moi_ngay_nap_mot_lan__moi_don_xep_mot_lan()
    {
        var a = Don(Moc(Ngay29), [Ngay28]);
        var b = Don(Moc(Ngay30), [Ngay29]);
        var c = Don(Moc(Ngay28), [Ngay30]);
        var bo = new BoNapGia(a, b, c);

        var kq = await Chay(bo, yeuCau: [Ngay28]);

        Assert.Equal([Ngay28, Ngay29, Ngay30], kq.CacNgay);
        Assert.Equal(kq.CacNgay.Count, bo.DaNap.Distinct().Count());
        Assert.Equal(kq.CacNgay.Count, bo.DaNap.Count);
        Assert.Equal([(Ngay28, c.OrderId), (Ngay29, a.OrderId), (Ngay30, b.OrderId)], XepVao(kq));
    }

    /// <summary>TC-42 ⑪ ca A: fact dựng kiểu `WP-08` của O và P (chưa giao) ở 28/11; O giao và đối soát 05/12.</summary>
    [Fact]
    public async Task TC42_11_ca_A__o_cu_va_o_moi_cung_vao_S__O_co_dung_mot_cho__P_roi()
    {
        var o = Don(Moc(Ngay05), [Ngay28]);
        var p = Don(null, [Ngay28]);

        var kq = await Chay(new BoNapGia(o, p), mam: [o]);

        Assert.Equal([Ngay28, Ngay05], kq.CacNgay);
        Assert.Equal([(Ngay05, o.OrderId)], XepVao(kq));
    }

    /// <summary>TC-42 ⑪ ca B: L giao 30/11 đã ghi vào 01/12 lúc tháng 11 đóng; mở lại rồi rebuild 30/11.</summary>
    [Fact]
    public async Task TC42_11_ca_B__rebuild_ngay_giao_sau_mo_ky__L_ve_30__o_01_tinh_lai_khong_con_L()
    {
        var l = Don(Moc(Ngay30, Ngay01), [Ngay01]);
        var m = Don(Moc(Ngay01), [Ngay01]);

        var kq = await Chay(new BoNapGia(l, m), yeuCau: [Ngay30]);

        Assert.Equal([Ngay30, Ngay01], kq.CacNgay);
        Assert.Equal([(Ngay30, l.OrderId), (Ngay01, m.OrderId)], XepVao(kq));
    }

    [Fact]
    public async Task Don_huy_co_fact_o_o_mo__o_do_vao_S__don_khong_vao_o_nao()
    {
        var huy = Don(Moc(Ngay30), [Ngay28], daHuy: true);

        var kq = await Chay(new BoNapGia(huy), mam: [huy]);

        Assert.Equal([Ngay28], kq.CacNgay);
        Assert.Empty(kq.DonTheoNgay);
    }

    [Fact]
    public async Task Don_huy_hai_ngay_dich_da_chot__khong_nem()
    {
        var huy = Don(Moc(Ngay30), daHuy: true);

        var kq = await Chay(new BoNapGia(huy), mam: [huy], ky: [Thang11]);

        Assert.Empty(kq.CacNgay);
    }

    [Fact]
    public async Task TC83b_c__luot_tu_dong__ca_hai_ngay_da_chot__nem_0011()
    {
        var ky = new[] { Thang11, Ky(Ngay01, Ngay01) };
        var chuaCoFact = Don(Moc(Ngay30, Ngay01));
        var factOMo = Don(Moc(Ngay30, Ngay01), [Ngay05]);

        Assert.Equal(ReportingErrorCodes.KyDaChot, await MaLoi(Chay(new BoNapGia(chuaCoFact), mam: [chuaCoFact], ky: ky)));
        Assert.Equal(ReportingErrorCodes.KyDaChot, await MaLoi(Chay(new BoNapGia(factOMo), mam: [factOMo], ky: ky)));
    }

    [Fact]
    public async Task TC83d__fact_o_ky_da_chot__giu_nguyen__ngay_do_khong_vao_S__dem_theo_o()
    {
        var a = Don(Moc(Ngay29, Ngay30), [Ngay29]);
        var b = Don(null, [Ngay29]);

        var kq = await Chay(new BoNapGia(a, b), mam: [a, b, a], ky: [Thang11]);

        Assert.Empty(kq.CacNgay);
        Assert.Empty(kq.DonTheoNgay);
        Assert.Equal((Ngay29, 2), Assert.Single(kq.SoDonGiuNguyen.Select(x => (x.Key, x.Value))));
    }

    [Fact]
    public async Task Fact_o_hai_ngay_mot_ngay_da_chot__ap_dong_1__o_mo_van_vao_S()
    {
        var hong = Don(Moc(Ngay05), [Ngay05, Ngay30]);

        var kq = await Chay(new BoNapGia(hong), mam: [hong], ky: [Thang11]);

        Assert.Equal([Ngay05], kq.CacNgay);
        Assert.Empty(kq.DonTheoNgay);
        Assert.Equal(1, kq.SoDonGiuNguyen[Ngay30]);
    }

    [Fact]
    public async Task Fact_o_hai_ngay_deu_mo__ca_hai_vao_S()
    {
        var hong = Don(Moc(Ngay05), [Ngay28, Ngay29]);

        var kq = await Chay(new BoNapGia(hong), mam: [hong]);

        Assert.Equal([Ngay28, Ngay29, Ngay05], kq.CacNgay);
        Assert.Equal([(Ngay05, hong.OrderId)], XepVao(kq));
    }

    /// <summary>Hàng rào cuối: ngày người gọi yêu cầu mà đã chốt thì ném, kể cả khi ô không có đơn nào.</summary>
    [Fact]
    public async Task Ngay_yeu_cau_da_chot__nem_0011()
        => Assert.Equal(ReportingErrorCodes.KyDaChot, await MaLoi(Chay(new BoNapGia(), yeuCau: [Ngay30], ky: [Thang11])));

    [Fact]
    public async Task S_dung_366_ngay_thi_chay__367_thi_nem_0003()
    {
        var dau = new DateOnly(2025, 1, 1);
        var yeuCau = Enumerable.Range(0, KhoangTongHop.SoNgayToiDa).Select(dau.AddDays).ToArray();

        Assert.Equal(366, (await Chay(new BoNapGia(), yeuCau: yeuCau)).CacNgay.Count);

        var lan = Don(Moc(Ngay05), [dau]);   // kéo thêm một ngày ngoài khoảng yêu cầu

        Assert.Equal(ReportingErrorCodes.KhoangQuaDai, await MaLoi(Chay(new BoNapGia(lan), yeuCau: yeuCau)));
    }
}

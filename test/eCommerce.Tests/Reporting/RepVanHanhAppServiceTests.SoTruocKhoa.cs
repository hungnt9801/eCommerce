using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát 8c — so trước khoá, xác nhận dưới khoá (`REP-003-arch` §5.7.4; `D-755`, `D-768`, `D-769`). Dấu vân, khoá và sổ
/// cái đều giả: câu dấu vân và thứ tự khoá thật đo ở `ReportingCongKyChotHostTests.SoTruocKhoa`.
/// </summary>
public partial class RepVanHanhAppServiceTests
{
    private const string LyDoMoLai = "Mở lại kỳ trong lúc chờ khoá";

    private static DauVanO OGop(DateOnly ngay, int bam) => new(BangDauVan.OGop, ngay, 1, bam);

    private static DauVanO OAnhTon(DateOnly ngay, int bam) => new(BangDauVan.AnhTon, ngay, 1, bam);

    private static string LyDo409(BusinessException loi)
    {
        Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        return (string)loi.Data["lyDo"]!;
    }

    // ═════════════════════════ Vòng so lại ═════════════════════════

    [Fact]
    public async Task D769_A_mot_ngay_doi_dau_van_giua_vong_dau__so_van_dung__DaChot_va_BalanceRescanned()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        bo.DauVan.Tra = (lan, _) => [OGop(HomQua, lan == 1 ? 1 : 2)];

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotHomQua)).Status);

        var log = await LogChotAsync(bo);
        Assert.Equal(
            (true, 2, 1),
            ((bool)log["BalanceRescanned"]!, (int)log["CompareRounds"]!, (int)log["RecomparedDays"]!));

        // Dấu vân đọc bốn lần: trước vòng một, sau mỗi vòng, và dưới khoá.
        Assert.Equal((4, 2), (bo.DauVan.SoLanDoc, bo.SoCai.LanQuetSoDu.Count));
    }

    [Fact]
    public async Task D769_B_chi_anh_ton_ngay_TRUOC_ky_doi__chi_so_lai_VongQuay__BalanceRescanned_false()
    {
        var bo = new BoVanHanh();
        var chuNhat = HomQua.AddDays(-1);                           // 13/09/2026: cuối kỳ tuần
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, chuNhat, 1);
        await GieoVongQuayAsync(bo, chuNhat);
        bo.SoCai.LanQuetSoDu.Clear();
        bo.DauVan.Tra = (lan, _) => [OAnhTon(chuNhat.AddDays(-3), lan == 1 ? 1 : 2)];

        var ky = await bo.Admin.ClosePeriodAsync(
            new ClosePeriodInput { FromDate = chuNhat, ToDate = chuNhat, Reason = LyDoDu });

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        var log = await LogChotAsync(bo);
        Assert.Equal(
            (2, 1, false),
            ((int)log["CompareRounds"]!, (int)log["RecomparedDays"]!, (bool)log["BalanceRescanned"]!));
    }

    /// <summary>
    /// Hai ngày không liền nhau cùng đổi: mỗi đoạn một bộ so mới. Dùng chung thì giá vốn nạp cho đoạn đầu không đủ cho đoạn sau.
    /// </summary>
    [Fact]
    public async Task D755_C_ngay_dau_va_ngay_cuoi_doi__moi_doan_mot_bo_so_moi__DaChot()
    {
        var bo = new BoVanHanh();
        var tu = HomQua.AddDays(-2);
        GieoSoDu(bo, 1);

        for (var ngay = tu; ngay <= HomQua; ngay = ngay.AddDays(1))
        {
            GieoAnhNgay(bo, ngay, 1);
        }

        await GieoVongQuayAsync(bo, new DateOnly(2026, 9, 13));
        bo.SoCai.LanQuetSoDu.Clear();

        // Đổi ở ô doanh thu, không phải ảnh tồn hay fact, để không kéo thêm ngày `VongQuay`.
        bo.DauVan.Tra = (lan, _) =>
            [OGop(tu, lan == 1 ? 1 : 2), OGop(tu.AddDays(1), 7), OGop(HomQua, lan == 1 ? 1 : 2)];

        var ky = await bo.Admin.ClosePeriodAsync(new ClosePeriodInput { FromDate = tu, ToDate = HomQua, Reason = LyDoDu });

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        var log = await LogChotAsync(bo);
        Assert.Equal(
            (2, 2, true),
            ((int)log["CompareRounds"]!, (int)log["RecomparedDays"]!, (bool)log["BalanceRescanned"]!));
        Assert.Equal([DauNgayUtc(tu), DauNgayUtc(tu), DauNgayUtc(HomQua)], bo.SoCai.LanQuetSoDu);
    }

    /// <summary>Vòng đầu khớp, nguồn đổi trong lúc so: số của vòng so lại mới là số quyết định (`D-755` (2)).</summary>
    [Fact]
    public async Task D755_vong_dau_khop_vong_so_lai_lech__0014_va_khong_chot()
    {
        var bo = new BoVanHanh();
        GieoAnhNgay(bo, HomQua, 1);
        var lan = 0;
        bo.SoCai.SoDu = _ => [SoDuDong(MaSku(0), ++lan == 1 ? 10m : 11m)];
        bo.DauVan.Tra = (doc, _) => [OGop(HomQua, doc == 1 ? 1 : 2)];

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.DoesNotContain(bo.KyChot.TatCa, x => x.Status == RepPeriodStatus.DaChot);
        Assert.NotEmpty(bo.Lech.TatCa);
    }

    /// <summary>
    /// Bản giả ném ở lần đọc thứ mười: bỏ hẳn trần số vòng thì ca đỏ chứ không treo.
    /// </summary>
    [Fact]
    public async Task D755_E_doi_lien_tuc__sau_ba_vong_409__chua_xin_khoa__khong_co_ky()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        bo.DauVan.Tra = (lan, _) => lan < 10
            ? [OGop(HomQua, lan)]
            : throw new InvalidOperationException("Đọc dấu vân quá mười lần.");

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Contains("đổi liên tục", LyDo409(loi));
        Assert.DoesNotContain("chot", bo.Cong.LoiGoi);
        Assert.Equal((3, 4), (bo.SoCai.LanQuetSoDu.Count, bo.DauVan.SoLanDoc));
        Assert.Empty(bo.KyChot.TatCa);
        Assert.Empty(bo.Lech.TatCa);
    }

    /// <summary>Chưa so vì bước kiểm rẻ không đạt thì KHÔNG phải là không lệch.</summary>
    [Fact]
    public async Task D755_F_ky_chong_lan_duoc_mo_dung_luc_xin_khoa__409__chua_so__bam_lai_thi_chot()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        GieoKyDaChot(bo, HomQua, HomQua);
        var kia = Assert.Single(bo.KyChot.TatCa);
        bo.Cong.KhiChot = () =>
        {
            bo.Cong.KhiChot = null;
            kia.MoLai(Guid.NewGuid(), LyDoMoLai, Luc);
        };

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Contains("Điều kiện chốt vừa đổi", LyDo409(loi));
        Assert.Empty(bo.SoCai.LanQuetSoDu);
        Assert.DoesNotContain(bo.KyChot.TatCa, x => x.Status == RepPeriodStatus.DaChot);
        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotHomQua)).Status);
    }

    // ═════════════════════════ Xác nhận dưới khoá ═════════════════════════

    /// <summary>
    /// Mỗi thứ mà lượt so dựa vào đổi đúng lúc xin khoá ⇒ `409`, 0 dòng ghi, không so lại (`D-755` (2), `D-769`).
    /// </summary>
    [Theory]
    [InlineData("dau-van", "Số báo cáo của kỳ vừa đổi sau khi đối chiếu")]
    [InlineData("so-cai", "Có bút toán kho mới ghi vào kỳ")]
    [InlineData("mo-ky", "Danh sách kỳ đã chốt vừa đổi")]
    [InlineData("mo-roi-chot-lai", "Danh sách kỳ đã chốt vừa đổi")]
    public async Task D755_duoi_khoa_co_gi_doi__409__khong_ghi__khong_so_lai(string gi, string lyDo)
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        var xa = HomQua.AddDays(-60);
        GieoKyDaChot(bo, xa, xa);
        var kia = Assert.Single(bo.KyChot.TatCa);
        var bam = 1;
        bo.DauVan.Tra = (_, _) => [OGop(HomQua, bam)];
        bo.Cong.KhiChot = () =>
        {
            if (gi == "dau-van")
            {
                bam = 2;
            }
            else if (gi == "so-cai")
            {
                bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddHours(-1);
            }
            else
            {
                kia.MoLai(Guid.NewGuid(), LyDoMoLai, Luc);

                if (gi == "mo-roi-chot-lai")
                {
                    // Cùng `Id`, chỉ `ChotLucUtc` khác.
                    kia.BatDauChot(null, LyDoMoLai);
                    kia.Chot(new string('b', 64), null, Luc.AddMinutes(1));
                }
            }
        };

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Contains(lyDo, LyDo409(loi));
        Assert.Equal((0, 1), (bo.Uow.SoLanLuu, bo.KyChot.TatCa.Count));
        Assert.Empty(bo.Lech.TatCa);
        Assert.Single(bo.SoCai.LanQuetSoDu);
    }

    /// <summary>Công tắc `REP-003` tắt: không so tồn kho, nhưng câu hỏi sổ cái vẫn phải chạy (`D-755` (2)).</summary>
    [Fact]
    public async Task D755_cong_tac_tat__van_hoi_so_cai_duoi_khoa__409()
    {
        var bo = new BoVanHanh(congTacRep003: false);
        bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddHours(-1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Contains("bút toán kho", LyDo409(loi));
        Assert.Empty(bo.KyChot.TatCa);
        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    /// <summary>`D-755` (5): dòng lượt khác mở sau vòng so thì giữ mở, được đếm, và không chèn trùng.</summary>
    [Fact]
    public async Task D755_vi_dong_mo_sau_vong_so__khong_dong__khong_chen_trung__0014()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 3);

        foreach (var dong in GieoAnhNgay(bo, HomQua, 3))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        RepConsistencyCheck? trung = null, la = null;
        bo.Cong.KhiDoiChieu = () =>
        {
            trung = RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), HomQua, RepProjection.TonKhoNgay, RepMismatchKind.SoLuong,
                $"{KhoSo:N}:S0000:ClosingOnHand", 10m, 11m, Luc);
            la = RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), HomQua, RepProjection.BanHang, RepMismatchKind.DoanhThu, "khoa-la", 1m, 2m, Luc);
            bo.Lech.Them(trung);
            bo.Lech.Them(la);
        };

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Null(trung!.ResolvedAtUtc);
        Assert.Null(la!.ResolvedAtUtc);

        // Ba SKU lệch, một đã có dòng mở: hai dòng mới, cộng hai dòng lượt khác.
        Assert.Equal(4, bo.Lech.TatCa.Count);
        Assert.Equal(2, (int)Assert.Single(LogLechMoi(bo)).Truong["TongThat"]!);
    }

    /// <summary>
    /// `REP-003-arch` §5.7.4 bước 5: lượt khác đóng đúng các dòng mà lượt này còn thấy lệch ⇒ vẫn `0014`.
    /// </summary>
    [Fact]
    public async Task D755_luot_nay_con_thay_lech_ma_DB_het_dong_mo__van_0014()
    {
        var bo = new BoVanHanh();
        bo.GieoHoaDonChuaTongHop(HomQua);
        var dong = new[] { RepMismatchKind.SoDong, RepMismatchKind.SoChungTu, RepMismatchKind.DoanhThu }
            .Select(k => bo.GieoLechMo(HomQua, k))
            .ToList();
        bo.Cong.KhiDoiChieu = () => dong.ForEach(x => x.DongDoDoiChieuKhop(Luc));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal(3, loi.Data["soDongMo"]);
        Assert.Equal(3, bo.Lech.TatCa.Count);
        Assert.DoesNotContain(bo.KyChot.TatCa, x => x.Status == RepPeriodStatus.DaChot);
    }
}

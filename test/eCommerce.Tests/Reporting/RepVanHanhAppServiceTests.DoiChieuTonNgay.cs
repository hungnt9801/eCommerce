using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát 5a — lõi đối chiếu và bộ so `TonKhoNgay` (`REP-003-arch` §5.6, §9.1; `D-578`, `D-728`, `D-741`). Giờ giả:
/// hôm nay là <c>HomNay</c>. Sổ cái, giá vốn, read-model và cổng kỳ chốt đều giả: khoá, unique index dòng mở và phép dịch EF đo
/// ở `ReportingCongKyChotHostTests.DoiChieuTonNgay`.
/// </summary>
public partial class RepVanHanhAppServiceTests
{
    private static readonly Guid KhoSo = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static string MaSku(int i) => $"S{i:0000}";

    private static StockBalanceDto SoDuDong(string sku, decimal ton)
        => new() { WarehouseId = KhoSo, Sku = sku, OnHand = ton, Reserved = 0m, Holding = 0m, Damaged = 0m };

    private static StockMovementTotalDto NhapTrongNgay(string sku, decimal soLuong) => new()
    {
        WarehouseId = KhoSo, Sku = sku, MovementType = StockMovementType.Receipt, Quantity = soLuong,
        OnHandDelta = soLuong, ReservedDelta = 0m, HoldingDelta = 0m, DamagedDelta = 0m
    };

    private static void GieoSoDu(BoVanHanh bo, int soSku, decimal ton = 10m)
        => bo.SoCai.SoDu = _ => Enumerable.Range(0, soSku).Select(i => SoDuDong(MaSku(i), ton)).ToList();

    /// <summary>Một ô read-model; <paramref name="giaTri"/> là giá trị tồn ĐÃ GHI (trống = lúc tính chưa có giá vốn).</summary>
    private static RptInventoryDailySnapshot ThemAnh(
        BoVanHanh bo, DateOnly ngay, string sku, decimal ton = 10m, decimal? giaTri = null)
    {
        var dong = new RptInventoryDailySnapshot(
            Guid.NewGuid(), null, ngay, new TonNgay(ton, 0, 0, 0, 0, 0, 0, new SoDuKho(KhoSo, sku, ton, 0m, 0m, 0m)),
            giaTri is { } x ? Money.Vnd(x) : null, Luc, Guid.NewGuid());
        bo.AnhNgay.Them(dong);
        return dong;
    }

    private static List<RptInventoryDailySnapshot> GieoAnhNgay(
        BoVanHanh bo, DateOnly ngay, int soSku, decimal ton = 10m, decimal? donGia = null)
        => Enumerable.Range(0, soSku).Select(i => ThemAnh(bo, ngay, MaSku(i), ton, donGia * ton)).ToList();

    /// <summary>
    /// Dòng vòng quay của các kỳ kết thúc ở những ngày đã cho, tính bằng đúng hàm của bộ ghi từ ảnh ngày đã gieo: khoảng chốt
    /// chứa ngày cuối kỳ mà thiếu dòng thì `0014` (`D-723` (3)).
    /// </summary>
    private static async Task GieoVongQuayAsync(BoVanHanh bo, params DateOnly[] ngayCuoi)
    {
        var doc = new DocVongQuay(
            bo.AnhNgay, bo.Fact, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), bo.CaiDat, bo.SoCai,
            Microsoft.Extensions.Options.Options.Create(new ReportingOptions()), NullLogger<DocVongQuay>.Instance);

        foreach (var ngay in ngayCuoi)
        {
            var cacKy = await doc.TinhAsync(ngay);
            Assert.NotEmpty(cacKy);
            Assert.All(cacKy, k => Assert.NotEmpty(k.Dong));

            foreach (var x in cacKy.SelectMany(k => k.Dong.Select(d => (k.Ky, Dong: d))))
            {
                bo.VongQuay.Them(new RptInventoryTurnover(Guid.NewGuid(), null, x.Ky, x.Dong, Guid.NewGuid()));
            }
        }
    }

    /// <summary>Làm lệch đúng MỘT cột của read-model (setter là `protected`).</summary>
    private static void SuaCot(RptInventoryDailySnapshot dong, string cot, decimal giaTri)
        => typeof(RptInventoryDailySnapshot).GetProperty(cot)!.SetValue(dong, giaTri);

    private static void DatGiaVon(BoVanHanh bo, decimal? gia)
        => bo.GiaVon.TraTheoNgay = (_, _) => (gia, gia is null ? null : "VND");

    private static Task<KetQuaDoiChieuDto> DoiChieuTonNgay(BoVanHanh bo, DateOnly? tu = null, DateOnly? den = null)
        => bo.Admin.RunReconciliationAsync(new RunReconciliationInput
        {
            FromDate = tu ?? HomQua, ToDate = den ?? HomQua, Projection = RepProjection.TonKhoNgay
        });

    private static List<RepConsistencyCheck> DongMo(BoVanHanh bo) => bo.Lech.TatCa.Where(x => x.ResolvedAtUtc == null).ToList();

    private static DateTime DauNgayUtc(DateOnly ngay) => NgayKinhDoanh.BatDauUtc(ngay, new ReportingOptions().GioLechUtc);

    // ═════════════════════════ BR-008 — khớp, ngày chưa hết, số dư đầu quét một lần ═════════════════════════

    [Fact]
    public async Task BR008_TonKhoNgay_hai_ngay_khop__0_dong__quet_so_du_mot_lan__hom_nay_khong_so()
    {
        var bo = new BoVanHanh();
        var homKia = HomQua.AddDays(-1);
        GieoSoDu(bo, 1);
        bo.SoCai.PhatSinh = tu => tu == DauNgayUtc(HomQua) ? [NhapTrongNgay(MaSku(0), 5m)] : [];
        ThemAnh(bo, homKia, MaSku(0), 10m);
        SuaCot(ThemAnh(bo, HomQua, MaSku(0), 15m), nameof(RptInventoryDailySnapshot.OpeningQty), 10m);

        var kq = await DoiChieuTonNgay(bo, homKia, HomNay);

        // Hôm nay không so được: hai ngày đã hết được so, không tra giá vốn cho ngày chưa hết.
        Assert.Equal((3, 0, 0), (kq.SoNgayDaSo, kq.SoDongLech, kq.SoDongLechMoi));
        Assert.Equal([DauNgayUtc(homKia)], bo.SoCai.LanQuetSoDu);
        Assert.Equal([homKia, HomQua], bo.GiaVon.LoiGoi.SelectMany(x => x).Select(x => x.Ngay).Order());

        var run = Assert.Single(bo.LanChay.TatCa);
        Assert.Equal((RepProjection.TonKhoNgay, RepRunStatus.Succeeded, 3, 3), (run.Projection, run.Status, run.WindowsTotal, run.WindowsDone));
    }

    [Fact]
    public async Task BR008_bo_so_moi_cho_moi_luot__luot_sau_quet_lai_so_du()
    {
        var bo = new BoVanHanh();

        await DoiChieuTonNgay(bo);
        await DoiChieuTonNgay(bo, HomQua, HomQua);

        Assert.Equal(2, bo.SoCai.LanQuetSoDu.Count);
    }

    // ═════════════════════════ `D-728` — so giá trị tồn ═════════════════════════

    /// <summary>Hai vế trống ⇒ khớp; đúng một vế trống ⇒ lệch, `Delta` trống; giá vốn `0` KHÁC trống.</summary>
    [Theory]
    [InlineData(null, null, false)]
    [InlineData(100, 100, false)]
    [InlineData(0, 0, false)]
    [InlineData(null, 100, true)]
    [InlineData(null, 0, true)]
    [InlineData(100, null, true)]
    [InlineData(0, null, true)]
    [InlineData(100, 120, true)]
    public async Task BR008_D728_gia_tri_ton(int? giaLucTinh, int? giaLucSo, bool lech)
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1, donGia: giaLucTinh);
        DatGiaVon(bo, giaLucSo);

        await DoiChieuTonNgay(bo);

        if (!lech)
        {
            Assert.Empty(bo.Lech.TatCa);
            return;
        }

        var dong = Assert.Single(bo.Lech.TatCa);
        Assert.Equal(
            (RepMismatchKind.GiaTri, RepProjection.TonKhoNgay, $"{KhoSo:N}:S0000:InventoryValueAmount", HomQua),
            (dong.MismatchKind, dong.Projection, dong.FactKey, dong.FactDate));
        Assert.Equal(giaLucSo * 10m, dong.ExpectedValue);
        Assert.Equal(giaLucTinh * 10m, dong.ActualValue);
        Assert.Equal((giaLucTinh - giaLucSo) * 10m, dong.Delta);   // read-model − nguồn; một vế trống ⇒ trống
    }

    /// <summary>So theo đơn vị nhỏ nhất của tiền: 0,5 × 101 = 50,5 ⇒ 51.</summary>
    [Theory]
    [InlineData("51", 0)]
    [InlineData("50.6", 0)]
    [InlineData("50", 1)]
    public async Task BR008_D728_gia_tri_so_theo_don_vi_nho_nhat(string daGhi, int soDong)
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1, 0.5m);
        SuaCot(ThemAnh(bo, HomQua, MaSku(0), 0.5m, giaTri: 1m), nameof(RptInventoryDailySnapshot.InventoryValueAmount),
            decimal.Parse(daGhi, System.Globalization.CultureInfo.InvariantCulture));
        DatGiaVon(bo, 101m);

        await DoiChieuTonNgay(bo);

        Assert.Equal(soDong, bo.Lech.TatCa.Count);
    }

    [Theory]
    [InlineData(nameof(RptInventoryDailySnapshot.ClosingOnHand))]
    [InlineData(nameof(RptInventoryDailySnapshot.ClosingReserved))]
    [InlineData(nameof(RptInventoryDailySnapshot.ClosingAvailable))]
    public async Task BR008_lech_mot_cot_so_luong__dung_mot_dong_cua_cot_do(string cot)
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        SuaCot(ThemAnh(bo, HomQua, MaSku(0)), cot, 7m);

        await DoiChieuTonNgay(bo);

        var dong = Assert.Single(bo.Lech.TatCa);
        Assert.Equal((RepMismatchKind.SoLuong, $"{KhoSo:N}:S0000:{cot}"), (dong.MismatchKind, dong.FactKey));
        Assert.Equal((decimal?)7m, dong.ActualValue);
    }

    [Fact]
    public async Task BR008_thieu_dong_read_model__SoDong_va_ba_cot_so_luong_voi_ve_read_model_trong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 2);
        GieoAnhNgay(bo, HomQua, 1);

        await DoiChieuTonNgay(bo);

        var soDong = Assert.Single(bo.Lech.TatCa, x => x.MismatchKind == RepMismatchKind.SoDong);
        Assert.Equal(($"ton-kho-ngay:{HomQua:yyyy-MM-dd}", (decimal?)2m, (decimal?)1m), (soDong.FactKey, soDong.ExpectedValue, soDong.ActualValue));
        var cot = bo.Lech.TatCa.Where(x => x.MismatchKind == RepMismatchKind.SoLuong).ToList();
        Assert.Equal(3, cot.Count);
        Assert.All(cot, x => Assert.Equal((true, (decimal?)null), (x.FactKey.StartsWith($"{KhoSo:N}:S0001:"), x.ActualValue)));
        Assert.Equal(4, bo.Lech.TatCa.Count);
    }

    /// <summary>Thiếu một dòng, thừa một dòng: số dòng bằng nhau nhưng cả hai vẫn lộ ra, kể cả giá trị của dòng thừa.</summary>
    [Fact]
    public async Task BR008_thieu_mot_dong_thua_mot_dong__so_dong_bang_nhau_van_bat_duoc()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 2);
        GieoAnhNgay(bo, HomQua, 1);
        ThemAnh(bo, HomQua, "THUA", 1m, giaTri: 50m);

        await DoiChieuTonNgay(bo);

        Assert.DoesNotContain(bo.Lech.TatCa, x => x.MismatchKind == RepMismatchKind.SoDong);
        Assert.Equal(3, bo.Lech.TatCa.Count(x => x.FactKey.Contains(":S0001:") && x.ActualValue == null));
        Assert.Equal(3, bo.Lech.TatCa.Count(x => x.FactKey.Contains(":THUA:") && x.MismatchKind == RepMismatchKind.SoLuong && x.ExpectedValue == null));
        var giaTri = Assert.Single(bo.Lech.TatCa, x => x.MismatchKind == RepMismatchKind.GiaTri);
        Assert.Equal(($"{KhoSo:N}:THUA:InventoryValueAmount", (decimal?)null, (decimal?)50m), (giaTri.FactKey, giaTri.ExpectedValue, giaTri.ActualValue));
    }

    // ═════════════════════════ TC-08 (iv)(v)(vi) — giữ mở, không so được, khớp hai lần ═════════════════════════

    [Fact]
    public async Task TC08_iv_vi_lech_con_thi_giu_mo_khong_them_dong__khop_thi_dong_mot_lan()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1, donGia: 101m);
        DatGiaVon(bo, 100m);
        await DoiChieuTonNgay(bo);
        var dong = Assert.Single(bo.Lech.TatCa);
        Assert.Equal((decimal?)10m, dong.Delta);

        DatGiaVon(bo, 102m);                                          // vẫn lệch, số khác
        var lan2 = await DoiChieuTonNgay(bo);
        Assert.Equal((1, 0, 0), (lan2.SoDongLech, lan2.SoDongLechMoi, lan2.SoDongDaDong));
        Assert.Same(dong, Assert.Single(bo.Lech.TatCa));
        Assert.Equal(((DateTime?)null, (decimal?)1000m), (dong.ResolvedAtUtc, dong.ExpectedValue));

        DatGiaVon(bo, 101m);
        var lan3 = await DoiChieuTonNgay(bo);
        Assert.Equal((1, (DateTime?)Luc), (lan3.SoDongDaDong, dong.ResolvedAtUtc));
        Assert.Null(dong.ResolvedBy);

        bo.DongHo.Now = Luc.AddHours(1);
        var lan4 = await DoiChieuTonNgay(bo);
        Assert.Equal((0, (DateTime?)Luc), (lan4.SoDongDaDong, dong.ResolvedAtUtc));
    }

    [Fact]
    public async Task TC08_v_dong_mo_cua_hom_nay_khong_bi_dong_vi_ngay_chua_so_duoc()
    {
        var bo = new BoVanHanh();
        var dong = RepConsistencyCheck.GhiNhan(
            Guid.NewGuid(), HomNay, RepProjection.TonKhoNgay, RepMismatchKind.SoLuong, "k", 1m, 2m, Luc);
        bo.Lech.Them(dong);

        var kq = await DoiChieuTonNgay(bo, HomNay, HomNay);

        Assert.Equal((1, 0), (kq.SoNgayDaSo, kq.SoDongDaDong));
        Assert.Null(dong.ResolvedAtUtc);
        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    // ═════════════════════════ `REP-003-Q28` — trần 200 (TC-08 (xii)) ═════════════════════════

    [Fact]
    public async Task TC08_xii_500_SKU_lech_mot_cot__200_400_500_dong_mo__Warning_500_300_roi_khong__0_dong_bi_dong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 500);
        foreach (var dong in GieoAnhNgay(bo, HomQua, 500))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        var quaTungLan = new List<(int Lech, int Moi, int Dong, int Mo)>();
        var canhBao = new List<(int TongThat, int SoGhi)[]>();

        for (var lan = 0; lan < 3; lan++)
        {
            bo.NhatKyDoiChieu.Dong.Clear();
            var kq = await DoiChieuTonNgay(bo);
            quaTungLan.Add((kq.SoDongLech, kq.SoDongLechMoi, kq.SoDongDaDong, DongMo(bo).Count));
            canhBao.Add(bo.NhatKyDoiChieu.Dong
                .Where(x => x.Muc == LogLevel.Warning)
                .Select(x => ((int)x.Truong["TongThat"]!, (int)x.Truong["SoGhi"]!))
                .ToArray());
        }

        Assert.Equal([(500, 200, 0, 200), (500, 200, 0, 400), (500, 100, 0, 500)], quaTungLan);
        Assert.Equal([(500, 200)], canhBao[0]);
        Assert.Equal([(300, 200)], canhBao[1]);
        Assert.Empty(canhBao[2]);
        Assert.Equal(500, DongMo(bo).Select(x => x.FactKey).Distinct().Count());
    }

    /// <summary>Trần tính theo (ngày, loại): hai loại cùng ngày và ngày thứ hai đều có trần riêng.</summary>
    [Fact]
    public async Task REP003_Q28_tran_200_rieng_cho_moi_loai_va_moi_ngay()
    {
        var bo = new BoVanHanh();
        var homKia = HomQua.AddDays(-1);
        GieoSoDu(bo, 250);
        DatGiaVon(bo, 100m);
        foreach (var dong in GieoAnhNgay(bo, homKia, 250, donGia: 120m).Concat(GieoAnhNgay(bo, HomQua, 250, donGia: 100m)))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        var kq = await DoiChieuTonNgay(bo, homKia, HomQua);

        Assert.Equal((750, 600), (kq.SoDongLech, kq.SoDongLechMoi));
        Assert.Equal(
            [(homKia, RepMismatchKind.SoLuong, 200), (homKia, RepMismatchKind.GiaTri, 200), (HomQua, RepMismatchKind.SoLuong, 200)],
            bo.Lech.TatCa.GroupBy(x => (x.FactDate, x.MismatchKind))
                .Select(x => (x.Key.FactDate, x.Key.MismatchKind, x.Count()))
                .OrderBy(x => x.FactDate).ThenBy(x => x.MismatchKind == RepMismatchKind.GiaTri));
    }

    // ═════════════════════════ tra giá vốn theo lô cho cả khoảng (NFR-013) ═════════════════════════

    /// <summary>
    /// Giá vốn đổi theo ngày và một SKU chỉ xuất hiện từ ngày thứ mười: chốt được tức là mỗi ô lấy đúng giá của đúng ngày.
    /// </summary>
    [Fact]
    public async Task NFR013_chot_ky_31_ngay__moi_SKU_nam_trong_dung_mot_loi_goi_gia_von__quet_so_du_mot_lan()
    {
        var bo = new BoVanHanh();
        var tu = HomQua.AddDays(-30);
        var ngayMoi = tu.AddDays(9);
        static decimal Gia(DateOnly ngay) => 100m + ngay.DayNumber - HomQua.DayNumber + 30;
        GieoSoDu(bo, 3);
        bo.SoCai.PhatSinh = dau => dau == DauNgayUtc(ngayMoi) ? [NhapTrongNgay("MOI", 4m)] : [];
        bo.GiaVon.TraTheoNgay = (_, ngay) => (Gia(ngay), "VND");

        for (var ngay = tu; ngay <= HomQua; ngay = ngay.AddDays(1))
        {
            GieoAnhNgay(bo, ngay, 3, donGia: Gia(ngay));

            if (ngay >= ngayMoi)
            {
                var dong = ThemAnh(bo, ngay, "MOI", 4m, giaTri: 4m * Gia(ngay));

                if (ngay == ngayMoi)
                {
                    SuaCot(dong, nameof(RptInventoryDailySnapshot.OpeningQty), 0m);
                }
            }
        }

        // Năm Chủ nhật và ngày 31/08 là ngày cuối kỳ nằm trong khoảng.
        var cuoiKy = Enumerable.Range(0, 31).Select(tu.AddDays).Where(x => KyVongQuay.KetThucTai(x).Count > 0).ToArray();
        Assert.Equal(6, cuoiKy.Length);
        await GieoVongQuayAsync(bo, cuoiKy);

        var ky = await bo.Admin.ClosePeriodAsync(new ClosePeriodInput { FromDate = tu, ToDate = HomQua, Reason = LyDoDu });

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        Assert.Empty(bo.Lech.TatCa);
        Assert.Equal([DauNgayUtc(tu)], bo.SoCai.LanQuetSoDu);

        var loiCuaSku = bo.GiaVon.LoiGoi
            .SelectMany((loi, i) => loi.Select(x => (x.Sku, Loi: i)))
            .Distinct()
            .GroupBy(x => x.Sku)
            .ToDictionary(x => x.Key, x => x.Count());
        Assert.Equal(["MOI", "S0000", "S0001", "S0002"], loiCuaSku.Keys.Order(StringComparer.Ordinal));
        Assert.All(loiCuaSku.Values, x => Assert.Equal(1, x));
        Assert.Equal([3 * 31, 22], bo.GiaVon.LoiGoi.Select(x => x.Count));
    }

    [Fact]
    public async Task NFR013_2001_SKU_31_ngay__lo_2000_SKU__khong_qua_62000_muc()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 2001);

        await DoiChieuTonNgay(bo, HomQua.AddDays(-30), HomQua);

        Assert.Equal([2000 * 31, 31], bo.GiaVon.LoiGoi.Select(x => x.Count));
        Assert.Equal(2001 * 31, bo.GiaVon.LoiGoi.SelectMany(x => x).Distinct().Count());
    }

    [Fact]
    public async Task Gia_von_tra_ve_lech_thu_tu__NEM__khong_ghi_gia_cua_SKU_khac()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 2);
        GieoAnhNgay(bo, HomQua, 2);
        bo.GiaVon.SuaKetQua = x => x.AsEnumerable().Reverse().ToList();

        await Assert.ThrowsAsync<InvalidOperationException>(() => DoiChieuTonNgay(bo));

        Assert.Empty(bo.Lech.TatCa);
    }

    // ═════════════════════════ R4, R10, TC-46 (iii) — chốt kỳ và danh sách mặc định ═════════════════════════

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC46_doi_chieu_khong_chi_dinh__cong_tac_quyet_dinh_co_TonKhoNgay(bool bat)
    {
        var bo = new BoVanHanh(congTacRep003: bat);
        GieoSoDu(bo, 1);                                              // sổ cái có số, read-model trống

        await bo.Admin.RunReconciliationAsync(new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua });

        Assert.Equal(
            bat
                ? [RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,
                    RepProjection.HieuSuatKenh]
                : new[] { RepProjection.BanHang, RepProjection.TonKho },
            bo.LanChay.TatCa.Select(x => x.Projection));
        Assert.Equal(bat, bo.Lech.TatCa.Any(x => x.Projection == RepProjection.TonKhoNgay));
        Assert.Equal(bat ? 1 : 0, bo.SoCai.LanQuetSoDu.Count);
    }

    /// <summary>Ô kênh còn doanh thu mà nguồn không có.</summary>
    private static void GieoOKenhThua(BoVanHanh bo)
        => bo.OKenh.Them(new RptChannelDailyPerformance(
            Guid.NewGuid(), null, HomQua,
            new SoOKenh("web", null, 0, 0, 0, 0m, 0, 0m, 0m, 0m, 0m, null, 9m, 0m, null, null, null, 0, 0, true, false, false, 0),
            Luc, Guid.NewGuid()));

    /// <summary>R3: đối chiếu chỉ định `HieuSuatKenh` chạy bộ so thật (lát 7b), ô thừa ra dòng lệch của đúng phép chiếu đó.</summary>
    [Fact]
    public async Task REP003_doi_chieu_chi_dinh_HieuSuatKenh__o_thua_ra_lech()
    {
        var bo = new BoVanHanh();
        GieoOKenhThua(bo);

        await bo.Admin.RunReconciliationAsync(
            new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua, Projection = RepProjection.HieuSuatKenh });

        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(bo.LanChay.TatCa).Status);
        Assert.All(bo.Lech.TatCa, x => Assert.Equal(RepProjection.HieuSuatKenh, x.Projection));
        Assert.Equal(
            ["agg:NetRevenueAmount", "web:-:CostMissing", "web:-:NetRevenueAmount"],
            bo.Lech.TatCa.Select(x => x.FactKey).Order(StringComparer.Ordinal));
    }

    /// <summary>R4: kỳ chưa có số `TonKhoNgay` thì không chốt được; có số rồi thì chốt được.</summary>
    [Fact]
    public async Task TC46_iii_chot_ky_doi_chieu_lai_TonKhoNgay__chua_co_so_thi_0014__co_so_thi_chot()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.DoesNotContain(bo.KyChot.TatCa, x => x.Status == RepPeriodStatus.DaChot);
        Assert.Contains(bo.Lech.TatCa, x => x.Projection == RepProjection.TonKhoNgay);

        // Repo giả không lùi giao dịch nên nửa "có số" dùng bộ mới.
        var co = new BoVanHanh();
        GieoSoDu(co, 1);
        GieoAnhNgay(co, HomQua, 1);

        Assert.Equal(RepPeriodStatus.DaChot, (await co.Admin.ClosePeriodAsync(ChotHomQua)).Status);
    }

    /// <summary>`TC-46` (viii), `R10`: công tắc tắt ⇒ dòng lệch mở của phép chiếu `REP-003` không chặn chốt kỳ.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay, true)]
    [InlineData(RepProjection.VongQuay, true)]
    [InlineData(RepProjection.HieuSuatKenh, true)]
    [InlineData(RepProjection.TonKhoNgay, false)]
    [InlineData(RepProjection.VongQuay, false)]
    [InlineData(RepProjection.HieuSuatKenh, false)]
    public async Task TC46_viii_dong_lech_mo_cua_REP003__bat_thi_0014__tat_thi_chot_duoc(RepProjection p, bool bat)
    {
        var bo = new BoVanHanh(congTacRep003: bat);
        // Mỗi phép chiếu còn lệch thật nên dòng không tự đóng. Bộ so `VongQuay` chỉ so ở ngày cuối kỳ, nên ca đó chốt Chủ nhật
        // 13/09 và thiếu dòng tuần; ảnh tồn khớp sổ cái để chỉ còn đúng lệch của vòng quay.
        var (ngay, loai, khoa) = p switch
        {
            RepProjection.HieuSuatKenh => (HomQua, RepMismatchKind.DoanhThu, "web:-:NetRevenueAmount"),
            RepProjection.VongQuay => (HomQua.AddDays(-1), RepMismatchKind.SoDong, "T"),
            _ => (HomQua, RepMismatchKind.SoLuong, $"{KhoSo:N}:S0000:ClosingOnHand")
        };
        var seed = RepConsistencyCheck.GhiNhan(Guid.NewGuid(), ngay, p, loai, khoa, 1m, 0m, Luc);
        bo.Lech.Them(seed);

        if (p == RepProjection.HieuSuatKenh)
        {
            GieoOKenhThua(bo);
        }

        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, ngay, 1, ton: p == RepProjection.VongQuay ? 10m : 9m);
        var chot = new ClosePeriodInput { FromDate = ngay, ToDate = ngay, Reason = LyDoDu };

        if (bat)
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(chot));
            Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
            Assert.Null(seed.ResolvedAtUtc);

            if (p == RepProjection.VongQuay)
            {
                Assert.Same(seed, Assert.Single(bo.Lech.TatCa));
            }

            return;
        }

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(chot)).Status);
        Assert.Null(Assert.Single(bo.Lech.TatCa).ResolvedAtUtc);
        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    /// <summary>`R10` chỉ bỏ phép chiếu `REP-003`: hai phép chiếu có trước vẫn chặn khi công tắc tắt.</summary>
    [Theory]
    [InlineData(RepProjection.BanHang, RepMismatchKind.SuKienTre)]
    [InlineData(RepProjection.TonKho, RepMismatchKind.AnhTonKho)]
    public async Task TC46_viii_cong_tac_tat__dong_lech_mo_cua_REP002_van_0014(RepProjection p, RepMismatchKind loai)
    {
        var bo = new BoVanHanh(congTacRep003: false);
        bo.Lech.Them(RepConsistencyCheck.GhiNhan(Guid.NewGuid(), HomQua, p, loai, "k", 1m, 0m, Luc));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
    }

    // ═════════════════════════ `D-741` ⑥ — công tắc tắt thì không đối chiếu chỉ định `REP-003` ═════════════════════════

    [Theory]
    [InlineData(RepProjection.TonKhoNgay)]
    [InlineData(RepProjection.VongQuay)]
    [InlineData(RepProjection.HieuSuatKenh)]
    public async Task D741_i_cong_tac_tat__doi_chieu_chi_dinh_REP003__0013__khong_xin_khoa_khong_luot_dong_cu_giu_nguyen(RepProjection p)
    {
        var bo = new BoVanHanh(congTacRep003: false);
        var cu = RepConsistencyCheck.GhiNhan(Guid.NewGuid(), HomQua, p, RepMismatchKind.SoLuong, "k", 1m, 2m, Luc);
        bo.Lech.Them(cu);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.RunReconciliationAsync(
            new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua, Projection = p }));

        Assert.Equal(ReportingErrorCodes.KhongHoTroRebuild, loi.Code);
        Assert.Contains("đang tắt", (string)loi.Data["lyDo"]!);
        Assert.Equal((0, 0), (bo.Khoa.SoLanThu, bo.Cong.LoiGoi.Count));
        Assert.Empty(bo.LanChay.TatCa);
        Assert.Same(cu, Assert.Single(bo.Lech.TatCa));
        Assert.Null(cu.ResolvedAtUtc);
    }

    [Fact]
    public async Task D741_ii_cong_tac_tat__khong_chi_dinh__chi_co_luot_BanHang_va_TonKho()
    {
        var bo = new BoVanHanh(congTacRep003: false);
        GieoSoDu(bo, 1);

        var kq = await bo.Admin.RunReconciliationAsync(new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua });

        Assert.Equal(2, kq.SoNgayDaSo);
        Assert.Equal([RepProjection.BanHang, RepProjection.TonKho], bo.LanChay.TatCa.Select(x => x.Projection));
        Assert.All(bo.LanChay.TatCa, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
    }

    // ═════════════════════════ `D-744` B1, `D-755` — so trước khoá, dưới khoá hỏi lại sổ cái ═════════════════════════

    private static void GieoKyDaChot(BoVanHanh bo, DateOnly tu, DateOnly den)
    {
        var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "Lý do đóng kỳ đủ dài", "b1-" + Guid.NewGuid());
        ky.BatDauChot(Guid.NewGuid(), "Lý do đóng kỳ đủ dài");
        ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
        bo.KyChot.Them(ky);
    }

    private static async Task<IReadOnlyDictionary<string, object?>> LogChotAsync(BoVanHanh bo)
    {
        await bo.Uow.CompleteAsync();
        return Assert.Single(bo.NhatKy.Dong, x => x.Truong.ContainsKey("DurationMs")).Truong;
    }

    /// <summary>Lượt quét xong trước khi xin khoá; dưới khoá chỉ hỏi bút toán ghi từ (lúc quét − 15 phút).</summary>
    [Fact]
    public async Task B1_quet_so_du_TRUOC_khoa__duoi_khoa_chi_kiem_lai_tu_luc_GUI_cau_quet_tru_15_phut()
    {
        var bo = new BoVanHanh();
        GieoAnhNgay(bo, HomQua, 1);
        bo.SoCai.SoDu = _ =>
        {
            bo.DongHo.Now = Luc.AddMinutes(1);      // câu quét mất 1 phút: mốc phải là lúc GỬI, không phải lúc xong
            return [SoDuDong(MaSku(0), 10m)];
        };
        var (quetLucKhoa, hoiLucKhoa) = (-1, -1);
        bo.Cong.KhiChot = () =>
        {
            if (quetLucKhoa < 0)        // lần xin khoá ĐẦU TIÊN
            {
                (quetLucKhoa, hoiLucKhoa) = (bo.SoCai.LanQuetSoDu.Count, bo.SoCai.LanHoiSom.Count);
            }
        };

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotHomQua)).Status);

        Assert.Equal((1, 0), (quetLucKhoa, hoiLucKhoa));
        Assert.Equal([DauNgayUtc(HomQua)], bo.SoCai.LanQuetSoDu);
        var hoi = Assert.Single(bo.SoCai.LanHoiSom);
        Assert.Equal((Luc.AddMinutes(-15), (DateTime?)DauNgayUtc(HomNay)), (hoi.GhiTu, hoi.TruocMoc));
        Assert.False((bool)(await LogChotAsync(bo))["BalanceRescanned"]!);
    }

    [Fact]
    public async Task B1_but_toan_lui_sau_luc_quet__quet_lai_duoi_khoa__0014()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        bo.Cong.KhiChot = () =>
        {
            GieoSoDu(bo, 1, 11m);
            bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddHours(-1);
        };

        // `D-755` (2), `D-768` (1): lần đầu không so lại dưới khoá, chỉ báo bấm lại.
        var doi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Contains("bút toán kho", LyDo409(doi));
        Assert.Empty(bo.KyChot.TatCa);
        Assert.Empty(bo.Lech.TatCa);

        // Bấm lại khi bút toán đã cũ hơn 15 phút: lượt này so trên sổ cái mới.
        bo.Cong.KhiChot = null;
        bo.SoCai.SomNhat = (_, _) => null;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        Assert.Equal(2, bo.SoCai.LanQuetSoDu.Count);
    }

    /// <summary>Bấm lại mà số không đổi: chốt được; `BalanceMs` là của lượt bấm lại, không vòng nào đọc lại số dư (`D-769`).</summary>
    [Fact]
    public async Task B1_bam_lai_sau_but_toan_lui__log_BalanceRescanned_false__BalanceMs_cua_luot_bam_lai()
    {
        var bo = new BoVanHanh();
        GieoAnhNgay(bo, HomQua, 1);
        var lan = 0;
        bo.SoCai.SoDu = _ =>
        {
            if (++lan == 2)
            {
                Thread.Sleep(220);
            }

            return [SoDuDong(MaSku(0), 10m)];
        };
        bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddHours(-1);

        var doi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));
        Assert.Contains("bút toán kho", LyDo409(doi));
        Assert.Empty(bo.KyChot.TatCa);
        bo.SoCai.SomNhat = (_, _) => null;

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotHomQua)).Status);

        var log = await LogChotAsync(bo);
        Assert.False((bool)log["BalanceRescanned"]!);
        Assert.True((long)log["BalanceMs"]! >= 180, $"BalanceMs {log["BalanceMs"]}");
    }

    /// <summary>
    /// `DurationMs` là thời gian GIỮ khoá (NFR-013) nên không gồm phần so trước khoá. Chặn trên so với chính lượt quét: phần dưới
    /// khoá của ca này chỉ tốn vài mili giây, lượt quét ngủ 1,5 giây (`D-770`).
    /// </summary>
    [Fact]
    public async Task B1_DurationMs_khong_gom_phan_so_truoc_khoa()
    {
        var bo = new BoVanHanh();
        GieoAnhNgay(bo, HomQua, 1);
        bo.SoCai.SoDu = _ =>
        {
            Thread.Sleep(1_500);
            return [SoDuDong(MaSku(0), 10m)];
        };

        await bo.Admin.ClosePeriodAsync(ChotHomQua);

        var log = await LogChotAsync(bo);
        var (soTruoc, giuKhoa, soDu) = ((long)log["PreLockCompareMs"]!, (long)log["DurationMs"]!, (long)log["BalanceMs"]!);
        Assert.True(soDu >= 1_400, $"BalanceMs {soDu}");
        Assert.True(giuKhoa < soDu, $"DurationMs {giuKhoa} >= BalanceMs {soDu}");
        Assert.True(soTruoc >= soDu, $"PreLockCompareMs {soTruoc} < BalanceMs {soDu}");
    }

    /// <summary>Kỳ hai ngày: một lượt quét, một câu kiểm lại ở ngày đầu; ngày sau dùng số cuối ngày trước.</summary>
    [Fact]
    public async Task B1_ky_hai_ngay__mot_luot_quet__mot_cau_kiem_lai_o_ngay_dau()
    {
        var bo = new BoVanHanh();
        var homKia = HomQua.AddDays(-1);
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, homKia, 1);
        GieoAnhNgay(bo, HomQua, 1);
        await GieoVongQuayAsync(bo, homKia);       // hôm kia là Chủ nhật: cuối kỳ tuần

        await bo.Admin.ClosePeriodAsync(new ClosePeriodInput { FromDate = homKia, ToDate = HomQua, Reason = LyDoDu });

        Assert.Equal([DauNgayUtc(homKia)], bo.SoCai.LanQuetSoDu);
        Assert.Equal((DateTime?)DauNgayUtc(HomNay), Assert.Single(bo.SoCai.LanHoiSom).TruocMoc);
    }

    private static BoSoTonKhoNgay BoSoRieng(BoVanHanh bo)
        => new(bo.SoCai, bo.GiaVon, new CongDocAnhGia(bo.AnhNgay), bo.DongHo,
            Microsoft.Extensions.Options.Options.Create(new ReportingOptions()));

    // `D-768` (5): mỗi vòng so đọc số dư mới, không dùng số của vòng trước.

    [Fact]
    public async Task B1_bo_so__so_lai_cung_ngay__doc_so_du_moi_va_khong_hoi_so_cai()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1, 11m);
        GieoAnhNgay(bo, HomQua, 1);
        var boSo = BoSoRieng(bo);

        var truoc = await boSo.SoNgayAsync(HomQua, HomQua, []);
        GieoSoDu(bo, 1);
        var sau = await boSo.SoNgayAsync(HomQua, HomQua, []);

        Assert.Equal((TrangThaiSo.Lech, TrangThaiSo.Khop), (truoc.TrangThai, sau.TrangThai));
        Assert.Equal([DauNgayUtc(HomQua), DauNgayUtc(HomQua)], bo.SoCai.LanQuetSoDu);
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    [Fact]
    public async Task B1_moi_vong_so_doc_so_du_moi__khong_dung_so_cua_vong_truoc()
    {
        var bo = new BoVanHanh();
        GieoAnhNgay(bo, HomQua, 1);
        var lan = 0;

        // Vòng đầu thấy số dư 11 (lệch), dấu vân đổi, vòng so lại thấy 10 (khớp).
        bo.SoCai.SoDu = _ => [SoDuDong(MaSku(0), ++lan == 1 ? 11m : 10m)];
        bo.DauVan.Tra = (doc, _) => [OGop(HomQua, doc == 1 ? 1 : 2)];

        Assert.Equal(RepPeriodStatus.DaChot, (await bo.Admin.ClosePeriodAsync(ChotHomQua)).Status);

        Assert.Equal(2, bo.SoCai.LanQuetSoDu.Count);
        Assert.Empty(bo.Lech.TatCa);
    }

    [Fact]
    public async Task B1_cau_quet_truoc_loi__nem_ra_ngoai__chua_xin_khoa__khong_co_ky()
    {
        var bo = new BoVanHanh();
        bo.SoCai.SoDu = _ => throw new InvalidOperationException("quét hỏng");

        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Empty(bo.Cong.LoiGoi);
        Assert.Empty(bo.KyChot.TatCa);
    }

    // Công tắc tắt đã có `TC46_viii` (`LanQuetSoDu` rỗng).
    [Fact]
    public async Task B1_khong_quet_truoc__co_moc_giao_tat__loi_van_do_phep_kiem_duoi_khoa()
    {
        var bo = new BoVanHanh(theoMocGiao: false);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ChotKyKhiCoMocGiaoTat, loi.Code);
        Assert.Equal(["chot"], bo.Cong.LoiGoi);
        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    [Fact]
    public async Task B1_khong_quet_truoc__ky_chua_ket_thuc()
    {
        var bo = new BoVanHanh();

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(
            new ClosePeriodInput { FromDate = HomQua, ToDate = HomNay, Reason = LyDoDu }));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Equal(["chot"], bo.Cong.LoiGoi);
        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    /// <summary>Kỳ `DaChot` giao khoảng (tính cả hai đầu mút) ⇒ không quét; kỳ liền trước hoặc liền sau ⇒ vẫn quét.</summary>
    [Theory]
    [InlineData(-3, -1, false)]     // chung đúng ngày đầu kỳ xin chốt
    [InlineData(0, 0, false)]       // chung đúng ngày cuối
    [InlineData(-4, -2, true)]      // liền trước
    [InlineData(1, 2, true)]        // liền sau
    public async Task B1_ky_da_chot_giao_khoang_thi_khong_quet_truoc(int tuLech, int denLech, bool quet)
    {
        var bo = new BoVanHanh();
        var tu = HomQua.AddDays(-1);
        GieoKyDaChot(bo, HomQua.AddDays(tuLech), HomQua.AddDays(denLech));
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, tu, 1);
        GieoAnhNgay(bo, HomQua, 1);
        await GieoVongQuayAsync(bo, tu);           // `tu` là Chủ nhật: cuối kỳ tuần
        var input = new ClosePeriodInput { FromDate = tu, ToDate = HomQua, Reason = LyDoDu };

        if (quet)
        {
            await bo.Admin.ClosePeriodAsync(input);
        }
        else
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(input));
            Assert.Equal(ReportingErrorCodes.KyChongLan, loi.Code);
        }

        Assert.Equal(quet ? 1 : 0, bo.SoCai.LanQuetSoDu.Count);
    }

    [Fact]
    public async Task B1_goi_lai_ky_DaChot__AlreadyClosed__khong_quet_them()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);
        await bo.Admin.ClosePeriodAsync(ChotHomQua);
        bo.SoCai.LanQuetSoDu.Clear();

        Assert.True((await bo.Admin.ClosePeriodAsync(ChotHomQua)).AlreadyClosed);

        Assert.Empty(bo.SoCai.LanQuetSoDu);
    }

    [Fact]
    public async Task B1_doi_chieu_tay_khong_quet_truoc__khong_hoi_but_toan_ghi_lui()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        GieoAnhNgay(bo, HomQua, 1);

        await bo.Admin.RunReconciliationAsync(new RunReconciliationInput { FromDate = HomQua, ToDate = HomQua });

        Assert.Single(bo.SoCai.LanQuetSoDu);
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    // ═════════════════════════ NFR-013 — log chốt kỳ ═════════════════════════

    /// <summary>
    /// `DurationMs` gồm cả commit nên chỉ ghi sau commit; bốn phần đo đúng chỗ của bộ so. Cả bốn phần nằm trước khoá
    /// (`D-755`), trong `PreLockCompareMs`, không thuộc `DurationMs`.
    /// </summary>
    [Fact]
    public async Task NFR013_log_chot_ky_xong__chi_sau_commit__du_truong_va_dung_phan()
    {
        var bo = new BoVanHanh();
        bo.SoCai.SoDu = _ =>
        {
            Thread.Sleep(220);
            return [SoDuDong(MaSku(0), 10m)];
        };
        bo.SoCai.PhatSinh = _ =>
        {
            Thread.Sleep(90);
            return [];
        };
        bo.GiaVon.TraTheoNgay = (_, _) =>
        {
            Thread.Sleep(20);
            return (null, null);
        };
        GieoAnhNgay(bo, HomQua, 1);

        await bo.Admin.ClosePeriodAsync(ChotHomQua);

        Assert.DoesNotContain(bo.NhatKy.Dong, x => x.Truong.ContainsKey("DurationMs"));

        await bo.Uow.CompleteAsync();

        var log = Assert.Single(bo.NhatKy.Dong, x => x.Truong.ContainsKey("DurationMs"));
        Assert.Equal((LogLevel.Information, HomQua, HomQua), (log.Muc, (DateOnly)log.Truong["FromDate"]!, (DateOnly)log.Truong["ToDate"]!));

        long Ms(string ten) => (long)log.Truong[ten]!;

        // Chỉ chặn dưới: đồng hồ hệ thống cho phép ngủ lâu hơn, không cho chặn trên mà không chập chờn.
        Assert.True(Ms("BalanceMs") >= 180, $"BalanceMs {Ms("BalanceMs")}");
        Assert.False((bool)log.Truong["BalanceRescanned"]!);
        Assert.True(Ms("MovementMs") >= 60, $"MovementMs {Ms("MovementMs")}");
        Assert.True(Ms("CostMs") >= 5, $"CostMs {Ms("CostMs")}");
        Assert.True(Ms("ReadModelMs") >= 0);
        Assert.True(Ms("PreLockCompareMs") >= Ms("BalanceMs") + Ms("MovementMs") + Ms("CostMs") + Ms("ReadModelMs"));
    }

    [Fact]
    public async Task NFR013_chot_ky_bi_0014__khong_log_chot_ky_xong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);

        await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));
        await bo.Uow.CompleteAsync();

        Assert.DoesNotContain(bo.NhatKy.Dong, x => x.Truong.ContainsKey("DurationMs"));
    }

    // ═════════════════════════ `D-742` — log lệch mới ═════════════════════════

    /// <summary>`Warning` vượt trần cũng có `TongThat` nên lọc theo mức.</summary>
    private static List<(string Noi, Dictionary<string, object?> Truong)> LogLechMoi(BoVanHanh bo)
        => bo.NhatKyDoiChieu.Dong.Where(x => x.Muc == LogLevel.Error).Select(x => (x.NoiDung, x.Truong)).ToList();

    /// <summary>`D-742` ⑥ (i): ba SKU lệch cả số lượng lẫn giá trị ⇒ đúng hai `Error`, mỗi loại một, đủ trường.</summary>
    [Fact]
    public async Task D742_i_ba_SKU_lech_so_luong_va_gia_tri__dung_hai_Error_du_truong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 3);
        DatGiaVon(bo, 100m);
        foreach (var dong in GieoAnhNgay(bo, HomQua, 3, donGia: 120m))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        await DoiChieuTonNgay(bo);

        var loi = LogLechMoi(bo);
        var run = Assert.Single(bo.LanChay.TatCa);
        Assert.Equal(6, bo.Lech.TatCa.Count);
        Assert.Equal(
            [RepMismatchKind.SoLuong, RepMismatchKind.GiaTri],
            loi.Select(x => (RepMismatchKind)x.Truong["MismatchKind"]!).OrderBy(x => x == RepMismatchKind.GiaTri));
        Assert.All(loi, x =>
        {
            Assert.Equal(
                ((Guid?)run.Id, RepProjection.TonKhoNgay.MaChuoi(), HomQua, 3),
                ((Guid?)x.Truong["RunId"], (string)x.Truong["Projection"]!, (DateOnly)x.Truong["FactDate"]!, (int)x.Truong["TongThat"]!));

            // `FactKey` và `Delta` là của một dòng thật cùng loại.
            var dong = Assert.Single(bo.Lech.TatCa, y => y.MismatchKind == (RepMismatchKind)x.Truong["MismatchKind"]!
                                                         && y.FactKey == (string)x.Truong["FactKey"]!);
            Assert.Equal(dong.Delta, (decimal?)x.Truong["Delta"]);
            Assert.NotNull(dong.Delta);
        });
    }

    /// <summary>`D-742` (1): đúng một vế trống thì `Delta` trong log cũng trống.</summary>
    [Fact]
    public async Task D742_mot_ve_trong__Error_co_Delta_trong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);
        DatGiaVon(bo, 100m);
        GieoAnhNgay(bo, HomQua, 1);

        await DoiChieuTonNgay(bo);

        var log = Assert.Single(LogLechMoi(bo));
        Assert.Equal(RepMismatchKind.GiaTri, log.Truong["MismatchKind"]);
        Assert.Null(log.Truong["Delta"]);
    }

    /// <summary>`D-742` ⑥ (ii): lệch đã mở không log lại; có thêm một dòng mới thì `Error` chỉ đếm dòng mới.</summary>
    [Fact]
    public async Task D742_ii_doi_chieu_lai_khong_doi__0_Error__them_mot_lech_moi_thi_chi_dem_dong_moi()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 4);
        var anh = GieoAnhNgay(bo, HomQua, 4);
        foreach (var dong in anh.Take(3))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        await DoiChieuTonNgay(bo);
        Assert.Single(LogLechMoi(bo));

        bo.NhatKyDoiChieu.Dong.Clear();
        await DoiChieuTonNgay(bo);
        Assert.Empty(LogLechMoi(bo));
        Assert.Equal(3, DongMo(bo).Count);

        SuaCot(anh[3], nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        await DoiChieuTonNgay(bo);

        var moi = Assert.Single(LogLechMoi(bo));
        Assert.Equal((1, $"{KhoSo:N}:S0003:ClosingOnHand"), ((int)moi.Truong["TongThat"]!, (string)moi.Truong["FactKey"]!));
    }

    /// <summary>`D-742` ⑥ (iii): vượt trần ⇒ một `Error` mang tổng thật, và một `Warning` vượt trần.</summary>
    [Fact]
    public async Task D742_iii_500_SKU_cung_loai__mot_Error_ghi_500__mot_Warning_vuot_tran()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 500);
        foreach (var dong in GieoAnhNgay(bo, HomQua, 500))
        {
            SuaCot(dong, nameof(RptInventoryDailySnapshot.ClosingOnHand), 11m);
        }

        await DoiChieuTonNgay(bo);

        Assert.Equal(500, (int)Assert.Single(LogLechMoi(bo)).Truong["TongThat"]!);
        Assert.Single(bo.NhatKyDoiChieu.Dong, x => x.Muc == LogLevel.Warning);
    }

    /// <summary>`D-742` ⑥ (iv), (3): chốt kỳ có lệch ⇒ `0014` và `Error` ra ngay, không đợi commit, `RunId` trống.</summary>
    [Fact]
    public async Task D742_iv_chot_ky_co_lech__0014_va_co_Error_RunId_trong()
    {
        var bo = new BoVanHanh();
        GieoSoDu(bo, 1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.ClosePeriodAsync(ChotHomQua));

        Assert.Equal(ReportingErrorCodes.ConLechChuaXuLy, loi.Code);
        var log = LogLechMoi(bo);
        Assert.NotEmpty(log);
        Assert.All(log, x => Assert.Null(x.Truong["RunId"]));
    }
}

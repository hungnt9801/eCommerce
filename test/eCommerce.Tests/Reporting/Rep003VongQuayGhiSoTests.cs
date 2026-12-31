using System.Globalization;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát 8 — đọc nguồn, bộ ghi và bộ so vòng quay trên repo giả (`REP-003-arch` §5.4, §5.6). Khoá, `DELETE` thật, unique
/// index và phép dịch EF đo trên PostgreSQL ở `eCommerce.IntegrationTests`. BR-REP-003-002, BR-REP-003-003, BR-REP-003-008,
/// BR-REP-003-009; `D-723`, `D-724`, `D-728`, `D-752`, `D-753`; TC-54, TC-55.
/// </summary>
public class Rep003VongQuayGhiSoTests
{
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Tenant = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly DateOnly DauThang = new(2026, 8, 1);

    /// <summary>Thứ Hai 31/08/2026: chỉ là cuối kỳ tháng.</summary>
    private static readonly DateOnly CuoiThang = new(2026, 8, 31);

    private static DateOnly T8(int ngay) => new(2026, 8, ngay);

    private sealed class CongGhiVongQuayGia(RepoBaoCaoGia<RptInventoryTurnover> bang, List<string> nhatKy) : ICongGhiVongQuay
    {
        public Task ChenAsync(IReadOnlyList<RptInventoryTurnover> dong, CancellationToken ct = default)
        {
            nhatKy.Add($"chen {dong.Count}");

            foreach (var x in dong)
            {
                bang.Them(x);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class KhoaOGia(List<string> nhatKy) : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default)
        {
            nhatKy.Add($"khoa {projection} {ngay:yyyy-MM-dd}");
            return Task.CompletedTask;
        }

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptInventoryTurnover> Bang { get; } = new();
        public SoCaiBaoCaoGia SoCai { get; } = new();
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public TenantBaoCaoGia TenantHienTai { get; } = new() { Id = Tenant };
        public DongHoBaoCaoGia DongHo { get; } = new(new DateTime(2027, 1, 20, 3, 0, 0, DateTimeKind.Utc));
        public LogGhi<DocVongQuay> NhatKyDoc { get; } = new();

        /// <summary>Thứ tự lời gọi khoá ô và chèn.</summary>
        public List<string> LoiGoi { get; } = [];

        private static AsyncQueryableExecuter Chay() => new(Array.Empty<IAsyncQueryableProvider>());

        private static IOptions<ReportingOptions> TuyChon => Options.Create(new ReportingOptions());

        public DocVongQuay Doc() => new(Anh, Fact, Chay(), CaiDat, SoCai, TuyChon, NhatKyDoc);

        public BoGhiVongQuay BoGhi() => new(
            Doc(), Bang, new CongGhiVongQuayGia(Bang, LoiGoi), new KhoaOGia(LoiGoi), new GuidBaoCaoGia(), TenantHienTai);

        public Task<long> GhiAsync(DateOnly ngay, params KyDaChot[] chot)
            => BoGhi().GhiNgayAsync(ngay, chot, Guid.NewGuid(), CancellationToken.None);

        public Task<KetQuaSoNgay> SoAsync(DateOnly ngay)
            => new BoSoVongQuay(Doc(), Bang, Chay(), DongHo, TuyChon).SoNgayAsync(ngay, ngay, []);

        /// <summary>Một dòng ảnh ngày; giá trị trống ⇒ lúc tính chưa có giá vốn.</summary>
        public void GieoAnh(
            DateOnly ngay, string sku, decimal dau = 10m, decimal cuoi = 10m, decimal ban = 0m, decimal? giaTri = 1000m,
            Guid? kho = null)
            => Anh.Them(new RptInventoryDailySnapshot(
                Guid.NewGuid(), Tenant, ngay, new TonNgay(dau, 0, ban, 0, 0, 0, 0, new SoDuKho(kho ?? Kho, sku, cuoi, 0, 0, 0)),
                giaTri is { } x ? Money.Vnd(x) : null, DateTime.UtcNow, Guid.NewGuid()));

        public void GieoBan(DateOnly ngay, string sku, decimal soLuong, decimal? donGiaVon, Guid? kho, bool khongKho = false)
            => Fact.Them(RptFactSalesLine.TuSuKien(Guid.NewGuid(), new DongSuKienBanHang(
                ngay, NguonBaoCao.DonHang, Guid.NewGuid(), Guid.NewGuid(), "DH-1", khongKho ? null : kho ?? Kho, null, null, sku,
                null, soLuong, 100m, 0m, soLuong * 100m, null, 0m, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc))
            {
                DonGiaVon = donGiaVon
            }));

        /// <summary>SKU bán đều: ảnh ngày trước kỳ và ngày cuối kỳ, một dòng bán trong kỳ ⇒ đủ số.</summary>
        public void GieoSkuDuSo(string sku = "S", decimal ban = 5m)
        {
            GieoAnh(DauThang.AddDays(-1), sku);
            GieoAnh(CuoiThang, sku, ban: ban);
            GieoBan(T8(10), sku, ban, 100m, Kho);
        }

        public async Task<DongVongQuay> DongAsync(string sku, DateOnly? ngayCuoi = null)
        {
            var ky = Assert.Single(await Doc().TinhAsync(ngayCuoi ?? CuoiThang));
            return Assert.Single(ky.Dong, x => x.Sku == sku);
        }

        public RptInventoryTurnover DongLuu(string sku) => Assert.Single(Bang.TatCa, x => x.Sku == sku);
    }

    private static void Sua(RptInventoryTurnover dong, string cot, object? giaTri)
        => typeof(RptInventoryTurnover).GetProperty(cot)!.SetValue(dong, giaTri);

    // ═════════════════════════ Đọc nguồn (`REP-003-arch` §5.4) ═════════════════════════

    [Fact]
    public async Task D723_ngay_khong_la_cuoi_ky__khong_doc_nguon_khong_co_ky()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();

        Assert.Empty(await bo.Doc().TinhAsync(T8(13)));
    }

    [Fact]
    public async Task D576_2_so_du_hai_dau_chep_tu_anh_truoc_ky_va_anh_cuoi_ky()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang.AddDays(-1), "S", dau: 1m, cuoi: 8m, giaTri: 800m);
        bo.GieoAnh(T8(1), "S", dau: 99m, cuoi: 99m, ban: 2m, giaTri: 9999m);
        bo.GieoAnh(CuoiThang, "S", dau: 5m, cuoi: 4m, ban: 3m, giaTri: 400m);
        bo.GieoBan(T8(1), "S", 2m, 100m, Kho);
        bo.GieoBan(CuoiThang, "S", 3m, 100m, Kho);
        // Ngoài kỳ, cả hai phía: không được cộng.
        bo.GieoBan(DauThang.AddDays(-1), "S", 50m, 100m, Kho);
        bo.GieoBan(CuoiThang.AddDays(1), "S", 60m, 100m, Kho);

        var x = await bo.DongAsync("S");

        Assert.Equal(
            (8m, 4m, 6m, (decimal?)500m, (decimal?)800m, (decimal?)400m, 2),
            (x.OpeningQty, x.ClosingQty, x.AverageQty, x.CogsAmount, x.OpeningValueAmount, x.ClosingValueAmount, x.CoveredDays));
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    /// <summary>Cặp thiếu ảnh ở đầu nào thì lấy số của ngày đầu (cuối) có ảnh TRONG kỳ: `OpeningQty` đầu ngày, `Closing` cuối ngày.</summary>
    [Fact]
    public async Task D576_thieu_anh_hai_dau__lay_ngay_dau_va_ngay_cuoi_co_anh_trong_ky()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang.AddDays(-1), "KHAC");     // tenant đã có ảnh trước kỳ: không phải ca `D-753`
        bo.GieoAnh(T8(10), "S", dau: 7m, cuoi: 12m, giaTri: 1200m);
        bo.GieoAnh(T8(20), "S", dau: 12m, cuoi: 3m, giaTri: 300m);

        var x = await bo.DongAsync("S");

        Assert.Equal((7m, 3m, true, 2), (x.OpeningQty, x.ClosingQty, x.CostMissing, x.CoveredDays));
    }

    [Fact]
    public async Task TC55_D724_fact_trong_kho_trong_ky_lam_thieu_gia_von_ca_SKU()
    {
        var bo = new Bo();
        var khoB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
        bo.GieoSkuDuSo(ban: 3m);
        bo.GieoAnh(DauThang.AddDays(-1), "S", kho: khoB);
        bo.GieoAnh(CuoiThang, "S", kho: khoB);
        bo.GieoBan(T8(11), "S", 5m, 100m, null, khongKho: true);

        var ky = Assert.Single(await bo.Doc().TinhAsync(CuoiThang));

        Assert.Equal(2, ky.Dong.Count);
        Assert.All(ky.Dong, x => Assert.Equal((true, (decimal?)null), (x.CostMissing, x.CogsAmount)));
    }

    // ═════════════════════════ `D-753` — ảnh tồn bắt đầu giữa kỳ ═════════════════════════

    private static readonly DateOnly F = new(2026, 8, 10);

    /// <summary>SKU A nhập trước kỳ, bán hết trước F: `OpeningQty` ngày F bằng `0`, giá trị đủ.</summary>
    private static void GieoBanHetTruocF(Bo bo)
    {
        bo.GieoAnh(F, "A", dau: 0m, cuoi: 5m, ban: 1m, giaTri: 500m);
        bo.GieoAnh(CuoiThang, "A", dau: 5m, cuoi: 5m, giaTri: 500m);
        bo.GieoBan(F, "A", 1m, 100m, Kho);
    }

    private static void AssertThieuNamSo(DongVongQuay x)
    {
        Assert.True(x.CostMissing);
        Assert.Equal(
            ((decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null, (int?)null),
            (x.CogsAmount, x.OpeningValueAmount, x.ClosingValueAmount, x.TurnoverRatio, x.DaysOfInventory));
    }

    /// <summary>⑥ (i), ca còn SKU khác có tồn đầu ngày F: không cần hỏi sổ cái.</summary>
    [Fact]
    public async Task D753_i_ban_het_truoc_F__co_SKU_khac_con_ton__CostMissing_khong_hoi_so_cai()
    {
        var bo = new Bo();
        GieoBanHetTruocF(bo);
        bo.GieoAnh(F, "B", dau: 4m, cuoi: 4m);
        bo.GieoAnh(CuoiThang, "B", dau: 4m, cuoi: 4m);

        var a = await bo.DongAsync("A");

        AssertThieuNamSo(a);
        Assert.Equal(0m, a.OpeningQty);
        AssertThieuNamSo(await bo.DongAsync("B"));
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    /// <summary>⑥ (i), ca mọi tồn đầu ngày F bằng `0`: chỉ sổ cái biết đã có hàng trước đó.</summary>
    [Fact]
    public async Task D753_i_moi_ton_dau_ngay_F_bang_0__so_cai_co_but_toan_truoc_do__CostMissing()
    {
        var bo = new Bo();
        GieoBanHetTruocF(bo);
        bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddDays(-20);

        AssertThieuNamSo(await bo.DongAsync("A"));

        // Dò toàn bộ sổ cái ghi từ đầu, xảy ra trước đầu ngày F theo giờ Việt Nam.
        Assert.Equal(
            (DateTime.UnixEpoch, (DateTime?)NgayKinhDoanh.BatDauUtc(F, new ReportingOptions().GioLechUtc)),
            Assert.Single(bo.SoCai.LanHoiSom));
    }

    /// <summary>⑥ (iii): bút toán đầu tiên của tenant đúng ngày F ⇒ tồn đầu `0` là số thật.</summary>
    [Fact]
    public async Task D753_iii_but_toan_dau_tien_dung_ngay_F__khong_CostMissing()
    {
        var bo = new Bo();
        GieoBanHetTruocF(bo);      // sổ cái giả không có gì trước F

        var x = await bo.DongAsync("A");

        Assert.Equal((false, (decimal?)0m, (decimal?)100m), (x.CostMissing, x.OpeningValueAmount, x.CogsAmount));
        Assert.Single(bo.SoCai.LanHoiSom);
    }

    /// <summary>⑥ (ii): SKU có ảnh đầu tiên SAU F là hàng mới, giá trị đầu `0` và có vòng quay.</summary>
    [Fact]
    public async Task D753_ii_SKU_xuat_hien_sau_F__gia_tri_dau_0__co_vong_quay()
    {
        var bo = new Bo();
        GieoBanHetTruocF(bo);
        bo.GieoAnh(F, "B", dau: 4m, cuoi: 4m);
        bo.GieoAnh(T8(20), "MOI", dau: 0m, cuoi: 10m, giaTri: 1000m);
        bo.GieoAnh(CuoiThang, "MOI", dau: 10m, cuoi: 8m, ban: 2m, giaTri: 800m);
        bo.GieoBan(CuoiThang, "MOI", 2m, 100m, Kho);

        var x = await bo.DongAsync("MOI");

        Assert.Equal((false, (decimal?)0m, (decimal?)0.5m), (x.CostMissing, x.OpeningValueAmount, x.TurnoverRatio));
        AssertThieuNamSo(await bo.DongAsync("A"));
    }

    /// <summary>⑥ (iv): F trùng `PeriodStart` thì không phải "bắt đầu giữa kỳ", dù sổ cái có bút toán cũ.</summary>
    [Fact]
    public async Task D753_iv_F_bang_PeriodStart__khong_CostMissing_khong_hoi_so_cai()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang, "A", dau: 0m, cuoi: 5m, giaTri: 500m);
        bo.GieoAnh(CuoiThang, "A", dau: 5m, cuoi: 5m, giaTri: 500m);
        bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddDays(-20);

        Assert.False((await bo.DongAsync("A")).CostMissing);
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    /// <summary>⑥ (iv): tenant có ảnh `PeriodStart − 1` mà SKU không có ⇒ trước đó chưa từng có hàng.</summary>
    [Fact]
    public async Task D753_iv_tenant_co_anh_truoc_ky__SKU_moi_khong_CostMissing()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang.AddDays(-1), "KHAC");
        bo.GieoAnh(F, "A", dau: 0m, cuoi: 5m, giaTri: 500m);
        bo.GieoAnh(CuoiThang, "A", dau: 5m, cuoi: 5m, giaTri: 500m);
        bo.SoCai.SomNhat = (_, truoc) => truoc!.Value.AddDays(-20);

        var x = await bo.DongAsync("A");

        Assert.Equal((false, (decimal?)0m), (x.CostMissing, x.OpeningValueAmount));
        Assert.Empty(bo.SoCai.LanHoiSom);
    }

    // ═════════════════════════ Ngưỡng từ Setting ═════════════════════════

    [Fact]
    public async Task D752_bo_ghi_doc_nguong_tu_Setting_cua_tenant()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo(ban: 10m);   // vòng quay 1 ⇒ ngày tồn 31
        Assert.Equal((31, MovementClass.Moving), Lop(await bo.DongAsync("S")));

        bo.CaiDat.GiaTri[ReportingSettingNames.MovementClassThresholds] = "31,90,180";

        Assert.Equal((31, MovementClass.Fast), Lop(await bo.DongAsync("S")));

        static (int?, MovementClass) Lop(DongVongQuay x) => (x.DaysOfInventory, x.MovementClass);
    }

    [Fact]
    public async Task D752_Setting_sai__dung_mac_dinh_va_mot_Warning()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo(ban: 10m);
        bo.CaiDat.GiaTri[ReportingSettingNames.MovementClassThresholds] = "90,30";

        Assert.Equal(MovementClass.Moving, (await bo.DongAsync("S")).MovementClass);

        var canhBao = Assert.Single(bo.NhatKyDoc.Dong, x => x.Muc == LogLevel.Warning);
        Assert.Equal("90,30", canhBao.Truong["GiaTri"]);
    }

    // ═════════════════════════ Bộ ghi — ô theo `PeriodEnd` (`D-723`) ═════════════════════════

    private static RptInventoryTurnover DongCu(DateOnly tu, DateOnly den, string sku)
        => new(
            Guid.NewGuid(), Tenant, new KyVongQuay(LoaiKyVongQuay.Thang, tu, den),
            new DongVongQuay(Kho, sku, 1m, 1m, 1m, null, null, null, null, null, MovementClass.Unclassified, 1), Guid.NewGuid());

    /// <summary>
    /// TC-54 (i): ô 31/12 gồm tháng 12 và quý 4. Dòng tháng 10 cùng `PeriodStart` với quý 4 nhưng khác ô ⇒ phải còn nguyên; dòng
    /// cũ của ô 31/12 bị thay.
    /// </summary>
    [Fact]
    public async Task TC54_i_D723_2_o_theo_PeriodEnd__dong_thang_10_giu_nguyen__dong_cu_cua_o_bi_thay()
    {
        var bo = new Bo();
        var (cuoiNam, dau10) = (new DateOnly(2026, 12, 31), new DateOnly(2026, 10, 1));
        var thang10 = DongCu(dau10, new DateOnly(2026, 10, 31), "S");
        var cuTrongO = DongCu(new DateOnly(2026, 12, 1), cuoiNam, "DA-HET");
        bo.Bang.Them(thang10);
        bo.Bang.Them(cuTrongO);
        bo.GieoAnh(cuoiNam, "S");

        Assert.Equal(2L, await bo.GhiAsync(cuoiNam));

        Assert.Contains(bo.Bang.TatCa, x => x.Id == thang10.Id);
        Assert.DoesNotContain(bo.Bang.TatCa, x => x.Id == cuTrongO.Id);
        Assert.Equal(
            [(new DateOnly(2026, 10, 1), cuoiNam), (new DateOnly(2026, 12, 1), cuoiNam)],
            bo.Bang.TatCa.Where(x => x.PeriodEnd == cuoiNam).Select(x => (x.PeriodStart, x.PeriodEnd)).Order());
        Assert.Equal(["khoa VongQuay 2026-12-31", "chen 2"], bo.LoiGoi);
    }

    [Fact]
    public async Task D723_dong_ghi_ra_mang_tenant_runId_VND_va_CostMissing_khop_cac_cot()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo("S");
        bo.GieoAnh(CuoiThang, "THIEU", giaTri: null);
        var runId = Guid.NewGuid();

        await bo.BoGhi().GhiNgayAsync(CuoiThang, [], runId, CancellationToken.None);

        Assert.All(bo.Bang.TatCa, x => Assert.Equal(((Guid?)Tenant, runId, "VND"), (x.TenantId, x.RunId, x.Currency)));
        Assert.Equal((false, (decimal?)500m), (bo.DongLuu("S").CostMissing, bo.DongLuu("S").CogsAmount));
        Assert.Equal((true, (decimal?)null), (bo.DongLuu("THIEU").CostMissing, bo.DongLuu("THIEU").CogsAmount));
    }

    /// <summary>TC-54 (ii), BR-002: ô có `PeriodEnd` thuộc kỳ `DaChot` ⇒ `0011`, không xoá không chèn.</summary>
    [Fact]
    public async Task TC54_ii_BR002_PeriodEnd_da_chot__0011__khong_xoa_khong_chen()
    {
        var bo = new Bo();
        var cu = DongCu(DauThang, CuoiThang, "CU");
        bo.Bang.Them(cu);
        bo.GieoSkuDuSo();

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.GhiAsync(CuoiThang, new KyDaChot(Guid.NewGuid(), CuoiThang, CuoiThang, DateTime.UtcNow)));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Same(cu, Assert.Single(bo.Bang.TatCa));
        Assert.Equal(["khoa VongQuay 2026-08-31"], bo.LoiGoi);
    }

    /// <summary>`D-723` (1): ngày đầu hay giữa kỳ đã chốt thì vẫn ghi.</summary>
    [Fact]
    public async Task D723_1_ngay_dau_va_giua_ky_da_chot_van_ghi_duoc()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();

        Assert.Equal(1L, await bo.GhiAsync(CuoiThang, new KyDaChot(Guid.NewGuid(), DauThang, T8(30), DateTime.UtcNow)));
    }

    // ═════════════════════════ Bộ so (`REP-003-arch` §5.6) ═════════════════════════

    [Fact]
    public async Task D723_4_bo_so_hom_nay_khong_so_duoc()
    {
        var bo = new Bo();
        bo.DongHo.Now = new DateTime(2026, 8, 31, 3, 0, 0, DateTimeKind.Utc);
        bo.GieoSkuDuSo();

        Assert.Equal(TrangThaiSo.KhongSoDuoc, (await bo.SoAsync(CuoiThang)).TrangThai);
    }

    [Fact]
    public async Task D723_bo_so_ngay_khong_la_cuoi_ky__khop()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();

        Assert.Equal(TrangThaiSo.Khop, (await bo.SoAsync(T8(13))).TrangThai);
    }

    [Fact]
    public async Task BR008_ghi_xong_doi_chieu_khop_0_dong()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo("S");
        bo.GieoAnh(CuoiThang, "THIEU", giaTri: null);
        await bo.GhiAsync(CuoiThang);

        var kq = await bo.SoAsync(CuoiThang);

        Assert.Equal((TrangThaiSo.Khop, 0), (kq.TrangThai, kq.DongLech.Count));
        Assert.Equal(
            [RepMismatchKind.SoLuong, RepMismatchKind.SoDong, RepMismatchKind.GiaTri],
            new[] { RepMismatchKind.SoLuong, RepMismatchKind.SoDong, RepMismatchKind.GiaTri }.Where(kq.LoaiDaKiem.Contains));
        Assert.Equal(3, kq.LoaiDaKiem.Count);
    }

    /// <summary>TC-54 (iii)(v): kỳ thiếu dòng là lệch `SoDong`, một dòng mỗi kỳ, khoá mang tiền tố loại kỳ.</summary>
    [Fact]
    public async Task TC54_v_D723_3_thieu_dong__moi_ky_mot_dong_SoDong_co_tien_to_rieng()
    {
        var bo = new Bo();
        var cuoi = new DateOnly(2024, 6, 30);   // Chủ nhật, cuối tháng, cuối quý
        bo.GieoAnh(cuoi, "S");
        bo.GieoAnh(cuoi, "K");

        var kq = await bo.SoAsync(cuoi);

        Assert.Equal(
            [("H", (decimal?)2m, (decimal?)0m), ("Q", (decimal?)2m, (decimal?)0m), ("T", (decimal?)2m, (decimal?)0m)],
            kq.DongLech.Select(x => (x.FactKey, x.ExpectedValue, x.ActualValue)).OrderBy(x => x.FactKey, StringComparer.Ordinal));
        Assert.All(kq.DongLech, x => Assert.Equal((RepProjection.VongQuay, RepMismatchKind.SoDong), (x.Projection, x.Kind)));
    }

    [Fact]
    public async Task D723_3_thieu_mot_cap__SoDong_dem_so_cap_da_co_dong()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo("S");
        bo.GieoSkuDuSo("K");
        await bo.GhiAsync(CuoiThang);
        await bo.Bang.DeleteDirectAsync(x => x.Sku == "K");

        var x = Assert.Single((await bo.SoAsync(CuoiThang)).DongLech);

        Assert.Equal(("H", (decimal?)2m, (decimal?)1m), (x.FactKey, x.ExpectedValue, x.ActualValue));
    }

    [Theory]
    [InlineData(nameof(RptInventoryTurnover.OpeningQty), RepMismatchKind.SoLuong)]
    [InlineData(nameof(RptInventoryTurnover.ClosingQty), RepMismatchKind.SoLuong)]
    [InlineData(nameof(RptInventoryTurnover.AverageQty), RepMismatchKind.SoLuong)]
    [InlineData(nameof(RptInventoryTurnover.CoveredDays), RepMismatchKind.SoLuong)]
    [InlineData(nameof(RptInventoryTurnover.CogsAmount), RepMismatchKind.GiaTri)]
    [InlineData(nameof(RptInventoryTurnover.OpeningValueAmount), RepMismatchKind.GiaTri)]
    [InlineData(nameof(RptInventoryTurnover.ClosingValueAmount), RepMismatchKind.GiaTri)]
    [InlineData(nameof(RptInventoryTurnover.TurnoverRatio), RepMismatchKind.GiaTri)]
    [InlineData(nameof(RptInventoryTurnover.DaysOfInventory), RepMismatchKind.GiaTri)]
    public async Task BR008_D752_iv_sua_mot_cot_so__dung_mot_dong_lech_cua_cot_do(string cot, RepMismatchKind loai)
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();
        await bo.GhiAsync(CuoiThang);
        var dong = bo.DongLuu("S");
        var thuoc = typeof(RptInventoryTurnover).GetProperty(cot)!;
        var cu = Convert.ToDecimal(thuoc.GetValue(dong), CultureInfo.InvariantCulture);
        Sua(dong, cot, Convert.ChangeType(
            cu + 1m, Nullable.GetUnderlyingType(thuoc.PropertyType) ?? thuoc.PropertyType, CultureInfo.InvariantCulture));

        var x = Assert.Single((await bo.SoAsync(CuoiThang)).DongLech);

        Assert.Equal(
            (loai, $"H:{Kho:N}:S:{cot}", (decimal?)cu, (decimal?)(cu + 1m)),
            (x.Kind, x.FactKey, x.ExpectedValue, x.ActualValue));
    }

    /// <summary>Đúng một vế trống ⇒ lệch, không đổi vế trống thành `0` (`D-728`).</summary>
    [Fact]
    public async Task BR009_D728_mot_ve_trong_la_lech__hai_ve_trong_la_khop()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();
        await bo.GhiAsync(CuoiThang);
        Sua(bo.DongLuu("S"), nameof(RptInventoryTurnover.CogsAmount), null);

        var x = Assert.Single((await bo.SoAsync(CuoiThang)).DongLech);

        Assert.Equal(((decimal?)500m, (decimal?)null, (decimal?)null), (x.ExpectedValue, x.ActualValue, x.Delta));
    }

    /// <summary>TC-55/`D-728` ⑥ (i): giá trị cuối kỳ được tính sau lúc ghi ⇒ đối chiếu thấy lệch, ghi lại thì khớp.</summary>
    [Fact]
    public async Task D728_i_anh_co_gia_sau_luc_ghi__lech__ghi_lai_thi_khop()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang.AddDays(-1), "S");
        bo.GieoBan(T8(10), "S", 5m, 100m, Kho);
        bo.GieoAnh(CuoiThang, "S", ban: 5m, giaTri: null);
        await bo.GhiAsync(CuoiThang);

        await bo.Anh.DeleteDirectAsync(x => x.BusinessDate == CuoiThang);
        bo.GieoAnh(CuoiThang, "S", ban: 5m);

        Assert.Contains((await bo.SoAsync(CuoiThang)).DongLech, x => x.FactKey.EndsWith(":CogsAmount", StringComparison.Ordinal));
        await bo.GhiAsync(CuoiThang);
        Assert.Empty((await bo.SoAsync(CuoiThang)).DongLech);
    }

    /// <summary>Dòng thừa hiện ở từng cột có số, vế nguồn trống; không vào `SoDong`, không so `MovementClass`.</summary>
    [Fact]
    public async Task D723_dong_thua_la_lech_o_tung_cot__khong_vao_SoDong_khong_so_lop()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo();
        await bo.GhiAsync(CuoiThang);
        bo.Bang.Them(DongCu(DauThang, CuoiThang, "THUA"));

        var lech = (await bo.SoAsync(CuoiThang)).DongLech;

        Assert.Equal(
            ["AverageQty", "ClosingQty", "CoveredDays", "OpeningQty"],
            lech.Select(x => x.FactKey.Split(':')[^1]).Order(StringComparer.Ordinal));
        Assert.All(lech, x => Assert.Equal(($"H:{Kho:N}:THUA", (decimal?)null), (x.FactKey[..x.FactKey.LastIndexOf(':')], x.ExpectedValue)));
    }

    /// <summary>`D-752` (2), ⑥ (ii): dòng có số ngày tồn thì lớp phụ thuộc ngưỡng ⇒ không so.</summary>
    [Fact]
    public async Task D752_ii_doi_Setting_nguong__0_dong_lech__ghi_lai_thi_nhan_moi()
    {
        var bo = new Bo();
        bo.GieoSkuDuSo(ban: 10m);
        await bo.GhiAsync(CuoiThang);
        Assert.Equal(MovementClass.Moving, bo.DongLuu("S").MovementClass);

        bo.CaiDat.GiaTri[ReportingSettingNames.MovementClassThresholds] = "31,90,180";

        Assert.Empty((await bo.SoAsync(CuoiThang)).DongLech);
        await bo.GhiAsync(CuoiThang);
        Assert.Equal(MovementClass.Fast, bo.DongLuu("S").MovementClass);
    }

    /// <summary>`D-752` ⑥ (iii): số ngày tồn trống thì lớp chỉ phụ thuộc số lượng ⇒ vẫn so.</summary>
    [Fact]
    public async Task D752_iii_Dead_theo_so_luong_sua_thanh_Unclassified__mot_dong_GiaTri_MovementClass()
    {
        var bo = new Bo();
        bo.GieoAnh(DauThang.AddDays(-1), "S");
        bo.GieoAnh(CuoiThang, "S");          // còn tồn, không bán
        await bo.GhiAsync(CuoiThang);
        var dong = bo.DongLuu("S");
        Assert.Equal((MovementClass.Dead, (int?)null), (dong.MovementClass, dong.DaysOfInventory));

        Sua(dong, nameof(RptInventoryTurnover.MovementClass), MovementClass.Unclassified);

        var x = Assert.Single((await bo.SoAsync(CuoiThang)).DongLech);
        Assert.Equal(
            (RepMismatchKind.GiaTri, $"H:{Kho:N}:S:MovementClass", (decimal?)3m, (decimal?)4m),
            (x.Kind, x.FactKey, x.ExpectedValue, x.ActualValue));
    }
}

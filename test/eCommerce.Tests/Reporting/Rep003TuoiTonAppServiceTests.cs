using System.Data;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Reporting.Inventory;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát `9c` — `GetAgingAsync` trên repo giả (TC-56, `BR-REP-003-001`, `BR-REP-003-012`, `BR-REP-003-013`, `D-762`).
/// LINQ chạy trong bộ nhớ nên không chứng minh câu SQL; cùng các ca trên PostgreSQL: `ReportingCongKyChotHostTests.TuoiTon`.
/// </summary>
public class Rep003TuoiTonAppServiceTests
{
    private static readonly DateTime Luc = new(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc); // 10:00 ngày 10/12 giờ VN
    private static readonly DateOnly D = new(2026, 12, 9);                               // hôm qua
    private static readonly Guid KhoA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid KhoB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private sealed class KyGia : ICongKyChot
    {
        public List<KyDaChot> Ky { get; } = [];

        public Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<KyDaChot>>(Ky);

        public Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeChotAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeGhiDonHangAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDeDoiChieuAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Bo
    {
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public RepoBaoCaoGia<RepConsistencyCheck> Lech { get; } = new();
        public KyGia Ky { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc);
        private readonly InventoryTurnoverReportAppService _doc;

        public Bo()
        {
            _doc = new InventoryTurnoverReportAppService(
                null!, Anh, null!, null!, Lech, new RepoBaoCaoGia<RepRunLog>(), Ky, Options.Create(new ReportingOptions()), null!)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddSingleton<IClock>(DongHo)
                        .AddSingleton<IUnitOfWorkManager>(Uow)
                        .AddSingleton<IAsyncQueryableExecuter>(new AsyncQueryableExecuter([]))
                        .BuildServiceProvider())
            };
        }

        public void Dong(
            DateOnly ngay, string sku, Guid kho, decimal ton, decimal nhap = 0m, decimal chuyenDen = 0m, decimal khachTra = 0m)
            => Anh.Them(new RptInventoryDailySnapshot(
                Guid.NewGuid(), null, ngay,
                new TonNgay(0m, nhap, 99m, khachTra, 98m, chuyenDen, 97m, new SoDuKho(kho, sku, ton, 0m, 0m, 0m)),
                null, Luc, Guid.NewGuid()));

        /// <summary>Một dòng mỗi ngày trong `[D − soNgayLui, D]`; `nhapTheoTuoi` là (tuổi, lượng).</summary>
        public void Lich(string sku, Guid kho, decimal ton, int soNgayLui, params (int Tuoi, decimal Luong)[] nhapTheoTuoi)
        {
            for (var tuoi = soNgayLui; tuoi >= 0; tuoi--)
            {
                Dong(D.AddDays(-tuoi), sku, kho, ton, nhap: nhapTheoTuoi.Where(x => x.Tuoi == tuoi).Sum(x => x.Luong));
            }
        }

        public void GieoLech(DateOnly ngay, RepProjection phepChieu = RepProjection.TonKhoNgay, bool daDong = false)
        {
            var dong = RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), ngay, phepChieu, RepMismatchKind.SoDong, "QA-" + Guid.NewGuid().ToString("N"), 1m, 0m, Luc);

            if (daDong)
            {
                dong.DanhDauDaXuLy(Guid.NewGuid(), Luc);
            }

            Lech.Them(dong);
        }

        public Task<InventoryAgingDto> DocAsync(DateOnly? ngay = null, Guid? kho = null, string? sku = null)
            => _doc.GetAgingAsync(new GetInventoryAgingInput { Ngay = ngay, WarehouseId = kho, Sku = sku });
    }

    /// <summary>`(tồn, 0–30, 31–60, 61–90, 91–180, > 180, không rõ)`, kiểm luôn tổng sáu nhóm bằng tồn.</summary>
    private static (decimal, decimal, decimal, decimal, decimal, decimal, decimal) Bay(InventoryAgingDto kq)
    {
        var t = Assert.IsType<InventoryAgingTotalDto>(kq.Total);
        Assert.Equal(
            t.ClosingOnHand,
            t.Age0To30Qty + t.Age31To60Qty + t.Age61To90Qty + t.Age91To180Qty + t.AgeOver180Qty + t.UnknownAgeQty);

        return (t.ClosingOnHand, t.Age0To30Qty, t.Age31To60Qty, t.Age61To90Qty, t.Age91To180Qty, t.AgeOver180Qty, t.UnknownAgeQty);
    }

    // ═════════════════════════ TC-56 (i)–(iv) ═════════════════════════

    [Fact]
    public async Task TC56_i_het_lich_su__phan_du_la_khong_ro_tuoi__khong_don_vao_tren_180()
    {
        var bo = new Bo();
        bo.Lich("A", KhoA, ton: 10m, soNgayLui: 40, (5, 4m), (40, 3m));

        var kq = await bo.DocAsync();

        Assert.Equal((10m, 4m, 3m, 0m, 0m, 0m, 3m), Bay(kq));
        Assert.Equal((D.AddDays(-40), D, false), (kq.TuNgay, kq.DenNgay, kq.PeriodNotEnded));
    }

    /// <summary>Mỗi mép một ca: tồn 1, nhập 1 ở đúng tuổi đó. Số trả về là vị trí của nhóm (1…5).</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(60, 2)]
    [InlineData(61, 3)]
    [InlineData(90, 3)]
    [InlineData(91, 4)]
    [InlineData(180, 4)]
    [InlineData(181, 5)]
    public async Task TC56_ii_bien_nhom_tuoi(int tuoi, int nhom)
    {
        var bo = new Bo();
        bo.Lich("A", KhoA, ton: 1m, soNgayLui: 200, (tuoi, 1m));

        var bay = Bay(await bo.DocAsync());

        Assert.Equal(
            (1m, nhom == 1 ? 1m : 0m, nhom == 2 ? 1m : 0m, nhom == 3 ? 1m : 0m, nhom == 4 ? 1m : 0m, nhom == 5 ? 1m : 0m, 0m), bay);
    }

    [Fact]
    public async Task TC56_ii_chin_muc_cung_luc__2_2_2_2_1()
    {
        var bo = new Bo();
        bo.Lich("A", KhoA, ton: 9m, soNgayLui: 200, [.. new[] { 0, 30, 31, 60, 61, 90, 91, 180, 181 }.Select(x => (x, 1m))]);

        Assert.Equal((9m, 2m, 2m, 2m, 2m, 1m, 0m), Bay(await bo.DocAsync()));
    }

    [Fact]
    public async Task TC56_iii_chia_theo_tung_cap_roi_moi_cong__nhap_cua_cap_khac_khong_che_tuoi()
    {
        var bo = new Bo();
        bo.Dong(D, "A", KhoA, ton: 10m);
        bo.Dong(D, "B", KhoA, ton: 0m, nhap: 10m);

        Assert.Equal((10m, 0m, 0m, 0m, 0m, 0m, 10m), Bay(await bo.DocAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC56_iv_thieu_anh_mot_ngay__lich_su_dung_o_do(bool thieu)
    {
        var bo = new Bo();

        for (var tuoi = 45; tuoi >= 0; tuoi--)
        {
            if (!thieu || tuoi != 20)
            {
                bo.Dong(D.AddDays(-tuoi), "A", KhoA, ton: 5m, nhap: tuoi == 40 ? 5m : 0m);
            }
        }

        var kq = await bo.DocAsync();

        Assert.Equal(thieu ? (5m, 0m, 0m, 0m, 0m, 0m, 5m) : (5m, 0m, 5m, 0m, 0m, 0m, 0m), Bay(kq));
        Assert.Equal(D.AddDays(thieu ? -19 : -45), kq.TuNgay);
    }

    [Fact]
    public async Task D762_4_hai_khoang_trong__dung_o_khoang_gan_ngay_xem_nhat()
    {
        var bo = new Bo();

        for (var tuoi = 100; tuoi >= 0; tuoi--)
        {
            if (tuoi is not (50 or 80))
            {
                bo.Dong(D.AddDays(-tuoi), "A", KhoA, ton: 1m);
            }
        }

        Assert.Equal(D.AddDays(-49), (await bo.DocAsync()).TuNgay);
    }

    // ═════════════════════════ TC-56 (x) ═════════════════════════

    /// <summary>Cặp đứng đầu index ở ngày ảnh đầu tiên thiếu dòng, tenant vẫn có ảnh ⇒ không coi là hết lịch sử.</summary>
    [Fact]
    public async Task TC56_x_cap_mau_thieu_dong__hoi_lai_ca_tenant__TuNgay_la_D0()
    {
        var bo = new Bo();
        var d0 = D.AddDays(-40);

        for (var ngay = d0; ngay <= D; ngay = ngay.AddDays(1))
        {
            if (ngay == d0 || ngay > D.AddDays(-10))
            {
                bo.Dong(ngay, "A-MAU", KhoA, ton: 0m);
            }

            bo.Dong(ngay, "B", KhoB, ton: 2m, nhap: ngay == D.AddDays(-35) ? 2m : 0m);
        }

        var kq = await bo.DocAsync();

        Assert.Equal(d0, kq.TuNgay);
        Assert.Equal((2m, 0m, 2m, 0m, 0m, 0m, 0m), Bay(kq));
    }

    // ═════════════════════════ TC-56 (vi), (vii) ═════════════════════════

    [Fact]
    public async Task TC56_vi_hom_nay__chua_ket_thuc__khong_so__khong_tinh_co()
    {
        var bo = new Bo();
        var homNay = D.AddDays(1);
        bo.Dong(D, "A", KhoA, ton: 5m);
        bo.Dong(homNay, "A", KhoA, ton: 5m);
        bo.Ky.Ky.Add(new KyDaChot(Guid.NewGuid(), homNay, homNay, Luc));
        bo.GieoLech(homNay);

        var kq = await bo.DocAsync(homNay);

        Assert.True(kq.PeriodNotEnded);
        Assert.Null(kq.Total);
        Assert.Equal((homNay, homNay, false, false), (kq.TuNgay, kq.DenNgay, kq.HasOpenMismatch, kq.ReadModelBeforeChannelReport));
    }

    [Theory]
    [InlineData(-100)] // trước ảnh đầu tiên (bảng có dữ liệu ở các ngày sau)
    [InlineData(-5)]   // khoảng trống ở giữa
    public async Task TC56_vi_ngay_qua_khu_khong_co_anh__Total_trong__TuNgay_bang_DenNgay(int lech)
    {
        var bo = new Bo();

        for (var tuoi = 20; tuoi >= 0; tuoi--)
        {
            if (tuoi != 5)
            {
                bo.Dong(D.AddDays(-tuoi), "A", KhoA, ton: 5m);
            }
        }

        var ngay = D.AddDays(lech);
        var kq = await bo.DocAsync(ngay);

        Assert.Null(kq.Total);
        Assert.Equal((ngay, ngay, false), (kq.TuNgay, kq.DenNgay, kq.PeriodNotEnded));
    }

    [Fact]
    public async Task TC56_vi_bang_trong__200_khong_so()
    {
        var kq = await new Bo().DocAsync();

        Assert.Null(kq.Total);
        Assert.Equal((D, D, false), (kq.TuNgay, kq.DenNgay, kq.PeriodNotEnded));
    }

    [Fact]
    public async Task TC56_vi_SKU_la_va_SKU_moi_va_ton_0__TuNgay_tinh_tren_ca_tenant()
    {
        var bo = new Bo();
        bo.Lich("CU", KhoA, ton: 4m, soNgayLui: 60);
        bo.Dong(D, "MOI", KhoB, ton: 3m, nhap: 3m);
        bo.Dong(D, "HET", KhoA, ton: 0m, nhap: 7m);

        var tatCa = await bo.DocAsync();
        var la = await bo.DocAsync(sku: "KHONG-CO");
        var moi = await bo.DocAsync(sku: "MOI");
        var het = await bo.DocAsync(sku: "HET");

        Assert.Equal(D.AddDays(-60), tatCa.TuNgay);
        Assert.Null(la.Total);
        Assert.Equal((tatCa.TuNgay, tatCa.TuNgay, tatCa.TuNgay), (la.TuNgay, moi.TuNgay, het.TuNgay));
        Assert.Equal((3m, 3m, 0m, 0m, 0m, 0m, 0m), Bay(moi));
        Assert.Equal((0m, 0m, 0m, 0m, 0m, 0m, 0m), Bay(het));
    }

    [Fact]
    public async Task TC56_vii_ngay_mai__0002()
    {
        var loi = await Assert.ThrowsAsync<BusinessException>(() => new Bo().DocAsync(D.AddDays(2)));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
    }

    /// <summary>`D-762` (1): trống ⇒ hôm qua theo giờ Việt Nam, không tự lùi về ngày có ảnh.</summary>
    [Theory]
    [InlineData("2026-12-09T16:59:00", "2026-12-08")] // 23:59 ngày 09 giờ VN
    [InlineData("2026-12-09T17:00:00", "2026-12-09")] // 00:00 ngày 10 giờ VN
    public async Task D762_1_khong_chon_ngay__hom_qua_gio_Viet_Nam(string lucUtc, string ngayXem)
    {
        var bo = new Bo();
        bo.DongHo.Now = DateTime.SpecifyKind(DateTime.Parse(lucUtc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        bo.Dong(new DateOnly(2026, 12, 1), "A", KhoA, ton: 5m);

        var kq = await bo.DocAsync();

        Assert.Equal(DateOnly.ParseExact(ngayXem, "yyyy-MM-dd"), kq.DenNgay);
        Assert.Null(kq.Total);
    }

    // ═════════════════════════ Cờ ═════════════════════════

    /// <summary>TC-56 (viii): chuỗi ngày là `[D − 10, D]` vì thiếu ảnh ngày `D − 11`.</summary>
    [Theory]
    [InlineData(0, RepProjection.TonKhoNgay, false, true)]
    [InlineData(-10, RepProjection.TonKhoNgay, false, true)]
    [InlineData(-11, RepProjection.TonKhoNgay, false, false)]
    [InlineData(1, RepProjection.TonKhoNgay, false, false)]
    [InlineData(-5, RepProjection.VongQuay, false, false)]
    [InlineData(-5, RepProjection.BanHang, false, false)]
    [InlineData(-5, RepProjection.HieuSuatKenh, false, false)]
    [InlineData(-5, RepProjection.TonKhoNgay, true, false)]
    public async Task TC56_viii_HasOpenMismatch__chi_TonKhoNgay_trong_TuNgay_DenNgay__khong_theo_bo_loc(
        int lech, RepProjection phepChieu, bool daDong, bool mong)
    {
        var bo = new Bo();
        bo.Lich("A", KhoA, ton: 1m, soNgayLui: 10);
        bo.Dong(D.AddDays(-12), "A", KhoA, ton: 1m);
        bo.GieoLech(D.AddDays(lech), phepChieu, daDong);

        var kq = await bo.DocAsync(kho: KhoB, sku: "KHONG-CO");

        Assert.Equal((D.AddDays(-10), mong), (kq.TuNgay, kq.HasOpenMismatch));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public async Task D762_3_ngay_xem_khong_co_anh__HasOpenMismatch_chi_xet_ngay_xem(int lech, bool mong)
    {
        var bo = new Bo();
        bo.Dong(D.AddDays(-1), "A", KhoA, ton: 1m);
        bo.GieoLech(D.AddDays(lech));

        Assert.Equal(mong, (await bo.DocAsync()).HasOpenMismatch);
    }

    /// <summary>docreview vòng 12 #1: cờ kỳ chốt chỉ xét NGÀY XEM và cả tenant, không theo bộ lọc.</summary>
    [Theory]
    [InlineData(true, false, true)]   // kỳ chốt, không có ảnh
    [InlineData(true, true, false)]   // kỳ chốt, có ảnh, lọc SKU lạ
    [InlineData(false, false, false)] // kỳ mở, không có ảnh
    public async Task TC56_viii_ReadModelBeforeChannelReport(bool daChot, bool coAnh, bool mong)
    {
        var bo = new Bo();
        var ngay = D.AddDays(-3);
        bo.Dong(D, "A", KhoA, ton: 1m);

        if (daChot)
        {
            bo.Ky.Ky.Add(new KyDaChot(Guid.NewGuid(), ngay, ngay, Luc));
        }

        if (coAnh)
        {
            bo.Dong(ngay, "A", KhoA, ton: 1m);
        }

        var kq = await bo.DocAsync(ngay, sku: "KHONG-CO");

        Assert.Null(kq.Total);
        Assert.Equal(mong, kq.ReadModelBeforeChannelReport);
    }

    /// <summary>docreview vòng 12 #1: ngày khác trong chuỗi thuộc kỳ chốt không bật cờ.</summary>
    [Fact]
    public async Task TC56_viii_ky_chot_phu_ngay_truoc_ngay_xem__co_tat()
    {
        var bo = new Bo();
        bo.Lich("A", KhoA, ton: 1m, soNgayLui: 10);
        bo.Ky.Ky.Add(new KyDaChot(Guid.NewGuid(), D.AddDays(-10), D.AddDays(-1), Luc));

        Assert.False((await bo.DocAsync()).ReadModelBeforeChannelReport);
    }

    // ═════════════════════════ Lọc, đọc chung một ảnh ═════════════════════════

    [Fact]
    public async Task D762_1_loc_kho_va_SKU_cat_khoang_trang__nhap_cua_kho_khac_khong_lot_vao()
    {
        var bo = new Bo();
        // Chung SKU "S": kho A nhập gần, kho B nhập trên 180 ngày.
        bo.Lich("S", KhoA, ton: 3m, soNgayLui: 200, (10, 2m), (190, 10m));
        bo.Lich("S", KhoB, ton: 7m, soNgayLui: 200, (45, 1m), (195, 4m));
        bo.Dong(D, "T", KhoA, ton: 100m);

        Assert.Equal((110m, 2m, 1m, 0m, 0m, 5m, 102m), Bay(await bo.DocAsync()));
        Assert.Equal((10m, 2m, 1m, 0m, 0m, 5m, 2m), Bay(await bo.DocAsync(sku: "  S ")));
        Assert.Equal((103m, 2m, 0m, 0m, 0m, 1m, 100m), Bay(await bo.DocAsync(kho: KhoA)));
        Assert.Equal((7m, 0m, 1m, 0m, 0m, 4m, 2m), Bay(await bo.DocAsync(kho: KhoB, sku: "S")));
        Assert.Null((await bo.DocAsync(kho: KhoB, sku: "T")).Total);
        Assert.Equal((110m, 2m, 1m, 0m, 0m, 5m, 102m), Bay(await bo.DocAsync(sku: "   ")));
    }

    [Fact]
    public async Task D762_6_moi_cau_doc_trong_MOT_giao_dich_RepeatableRead()
    {
        var bo = new Bo();
        bo.Dong(D, "A", KhoA, ton: 1m);

        await bo.DocAsync();

        Assert.Equal((true, true), Assert.Single(bo.Uow.LanBegin));
        Assert.Equal(IsolationLevel.RepeatableRead, Assert.Single(bo.Uow.Uows).Options.IsolationLevel);
    }
}

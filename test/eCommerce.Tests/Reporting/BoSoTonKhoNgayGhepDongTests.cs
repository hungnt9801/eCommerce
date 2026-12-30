using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Options;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §5.6 việc A4 (lát 5c): bộ so tồn ngày ghép dòng theo vị trí, lệch một vị trí thì theo khoá. Hai đường phải ra
/// cùng danh sách lệch, cùng thứ tự, cùng `FactKey`, nên mọi ca ở đây khẳng định **cả danh sách**.
/// </summary>
public class BoSoTonKhoNgayGhepDongTests
{
    private static readonly DateOnly Ngay = new(2026, 12, 1);
    private static readonly Guid K1 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid K2 = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private sealed record Lech(RepMismatchKind Loai, string Khoa, decimal? Nguon, decimal? ReadModel);

    /// <summary>Số dư đầu cho sẵn, không phát sinh: dòng nguồn = số dư.</summary>
    private sealed class SoCai((Guid Kho, string Sku, decimal OnHand)[] dong) : IStockLedgerReportReader
    {
        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockBalanceDto>>(dong
                .Select(x => new StockBalanceDto
                {
                    WarehouseId = x.Kho, Sku = x.Sku, OnHand = x.OnHand, Reserved = 1m, Holding = 0m, Damaged = 0m
                })
                .ToList());

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(DateTime f, DateTime t, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockMovementTotalDto>>([]);

        public Task<DateTime?> GetEarliestOccurredAsync(DateTime f, DateTime? t = null, CancellationToken ct = default)
            => Task.FromResult<DateTime?>(null);
    }

    private sealed class Doc(IReadOnlyList<DongAnhTon> dong) : ICongDocAnhTon
    {
        public Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default) => Task.FromResult(dong);
    }

    /// <summary>Dòng read-model đúng với nguồn khi không truyền gì thêm: giữ 1, giá vốn 100.</summary>
    private static DongAnhTon Dong(
        Guid kho, string sku, decimal ton, decimal? giu = null, decimal? khaDung = null, decimal? giaTri = null)
        => new(kho, sku, ton, giu ?? 1m, khaDung ?? ton - 1m, giaTri ?? ton * 100m);

    private static async Task<List<Lech>> SoAsync((Guid, string, decimal)[] nguon, params DongAnhTon[] daLuu)
    {
        var giaVon = new GiaVonGia { TraTheoNgay = (_, _) => (100m, "VND") };
        var boSo = new BoSoTonKhoNgay(
            new SoCai(nguon), giaVon, new Doc(daLuu), new DongHoBaoCaoGia(new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc)),
            Options.Create(new ReportingOptions()));

        var kq = await boSo.SoNgayAsync(Ngay, Ngay, []);

        return kq.DongLech.Select(x => new Lech(x.Kind, x.FactKey, x.ExpectedValue, x.ActualValue)).ToList();
    }

    private static string Khoa(Guid kho, string sku, string cot) => $"{kho:N}:{sku}:{cot}";

    private static Lech SoLuong(Guid kho, string sku, string cot, decimal? nguon, decimal? readModel)
        => new(RepMismatchKind.SoLuong, Khoa(kho, sku, cot), nguon, readModel);

    private static Lech GiaTri(Guid kho, string sku, decimal? nguon, decimal? readModel)
        => new(RepMismatchKind.GiaTri, Khoa(kho, sku, "InventoryValueAmount"), nguon, readModel);

    private static Lech[] ThieuDong(Guid kho, string sku, decimal ton) =>
    [
        SoLuong(kho, sku, "ClosingOnHand", ton, null),
        SoLuong(kho, sku, "ClosingReserved", 1m, null),
        SoLuong(kho, sku, "ClosingAvailable", ton - 1m, null),
        GiaTri(kho, sku, ton * 100m, null)
    ];

    private static Lech[] ThuaDong(Guid kho, string sku, decimal ton, decimal giaTri) =>
    [
        SoLuong(kho, sku, "ClosingOnHand", null, ton),
        SoLuong(kho, sku, "ClosingReserved", null, 1m),
        SoLuong(kho, sku, "ClosingAvailable", null, ton - 1m),
        GiaTri(kho, sku, null, giaTri)
    ];

    [Theory]
    [InlineData(false)]     // read-model cùng thứ tự với nguồn: ghép theo vị trí
    [InlineData(true)]      // đảo thứ tự: ghép theo khoá
    public async Task A4_hai_duong_ghep_ra_dung_cung_danh_sach_lech(bool daoThuTu)
    {
        DongAnhTon[] daLuu =
        [
            Dong(K1, "A", 5),
            Dong(K1, "B", 6, giu: 2, khaDung: 4, giaTri: 501),
            new(K1, "C", 5, 1, 4, null)
        ];

        var lech = await SoAsync(
            [(K1, "A", 5), (K1, "B", 5), (K1, "C", 5)], daoThuTu ? daLuu.Reverse().ToArray() : daLuu);

        Assert.Equal(
            [
                SoLuong(K1, "B", "ClosingOnHand", 5, 6),
                SoLuong(K1, "B", "ClosingReserved", 1, 2),
                GiaTri(K1, "B", 500, 501),
                GiaTri(K1, "C", 500, null)
            ],
            lech);
    }

    [Fact]
    public async Task A4_cung_SKU_o_hai_kho_dao_thu_tu__khong_lech()
        => Assert.Empty(await SoAsync([(K1, "A", 5), (K2, "A", 7)], Dong(K2, "A", 7), Dong(K1, "A", 5)));

    [Fact]
    public async Task A4_read_model_thua_dong_sau_phan_dau_trung_khoa__van_bao_dong_thua()
    {
        var lech = await SoAsync([(K1, "A", 5), (K1, "B", 5)], Dong(K1, "A", 5), Dong(K1, "B", 5), Dong(K1, "C", 9));

        Assert.Equal(
            [new(RepMismatchKind.SoDong, $"{RepProjection.TonKhoNgay.MaChuoi()}:2026-12-01", 2, 3), .. ThuaDong(K1, "C", 9, 900)],
            lech);
    }

    [Fact]
    public async Task A4_read_model_thieu_dong_cuoi__bao_so_dong_va_dong_thieu()
    {
        var lech = await SoAsync([(K1, "A", 5), (K1, "B", 5)], Dong(K1, "A", 5));

        Assert.Equal(
            [new(RepMismatchKind.SoDong, $"{RepProjection.TonKhoNgay.MaChuoi()}:2026-12-01", 2, 1), .. ThieuDong(K1, "B", 5)],
            lech);
    }

    [Fact]
    public async Task A4_cung_so_dong_khac_khoa__dong_thieu_truoc__dong_thua_xep_theo_kho_SKU()
    {
        // Read-model: E, A, D (dòng thừa nạp ngược thứ tự); nguồn: A, B, C.
        var lech = await SoAsync(
            [(K1, "A", 5), (K1, "B", 5), (K1, "C", 5)], Dong(K1, "E", 5), Dong(K1, "A", 5), Dong(K1, "D", 5, giaTri: 7.5m));

        Assert.Equal(
            [.. ThieuDong(K1, "B", 5), .. ThieuDong(K1, "C", 5), .. ThuaDong(K1, "D", 5, 8), .. ThuaDong(K1, "E", 5, 500)],
            lech);
    }

    /// <summary>`D-728`: so theo đơn vị nhỏ nhất của tiền, làm tròn nửa ra xa `0`. Nguồn luôn là `500`.</summary>
    [Theory]
    [InlineData("500.00", null)]
    [InlineData("499.5", null)]
    [InlineData("500.4", null)]
    [InlineData("499.4", 499)]
    [InlineData("500.5", 501)]
    public async Task A4_gia_tri_luu_le__lam_tron_roi_moi_so(string daLuu, int? lechRa)
    {
        var giaTri = decimal.Parse(daLuu, System.Globalization.CultureInfo.InvariantCulture);

        var lech = await SoAsync([(K1, "A", 5)], Dong(K1, "A", 5, giaTri: giaTri));

        Assert.Equal(lechRa is { } x ? [GiaTri(K1, "A", 500, x)] : Array.Empty<Lech>(), lech);
    }
}

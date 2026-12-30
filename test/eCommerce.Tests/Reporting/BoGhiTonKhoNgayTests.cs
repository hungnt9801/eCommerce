using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// Bộ ghi tồn ngày (lát 4a) trên sổ cái giả theo hợp đồng <see cref="IStockLedgerReportReader"/>: khi nào quét lại số dư,
/// thứ tự khoá, cổng `0011`, thay cả ô. Số đo trên PostgreSQL ở `ReportingCongKyChotHostTests.TonKhoNgay.cs`.
/// </summary>
public class BoGhiTonKhoNgayTests
{
    private static readonly DateOnly N1 = new(2026, 12, 1);
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private sealed record ButToan(string Sku, StockMovementType Loai, decimal SoLuong, DateTime XayRaUtc, DateTime GhiUtc);

    private sealed class SoCaiGia(List<string> nhatKy) : IStockLedgerReportReader
    {
        public List<ButToan> Dong { get; } = [];

        public int SoLanQuetSoDu => nhatKy.Count(x => x == "so-du");

        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
        {
            nhatKy.Add("so-du");

            return Task.FromResult<IReadOnlyList<StockBalanceDto>>(Dong.Where(x => x.XayRaUtc < beforeUtc)
                .GroupBy(x => x.Sku)
                .Select(g => new StockBalanceDto
                {
                    WarehouseId = Kho,
                    Sku = g.Key,
                    OnHand = g.Sum(x => x.SoLuong * StockMovementEffect.Of(x.Loai).OnHand),
                    Reserved = g.Sum(x => x.SoLuong * StockMovementEffect.Of(x.Loai).Reserved),
                    Holding = g.Sum(x => x.SoLuong * StockMovementEffect.Of(x.Loai).Holding),
                    Damaged = g.Sum(x => x.SoLuong * StockMovementEffect.Of(x.Loai).Damaged)
                })
                .ToList());
        }

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        {
            nhatKy.Add("phat-sinh");

            return Task.FromResult<IReadOnlyList<StockMovementTotalDto>>(Dong
                .Where(x => x.XayRaUtc >= fromUtc && x.XayRaUtc < toUtc)
                .GroupBy(x => (x.Sku, x.Loai))
                .Select(g =>
                {
                    var dau = StockMovementEffect.Of(g.Key.Loai);
                    var tong = g.Sum(x => x.SoLuong);

                    return new StockMovementTotalDto
                    {
                        WarehouseId = Kho,
                        Sku = g.Key.Sku,
                        MovementType = g.Key.Loai,
                        Quantity = tong,
                        OnHandDelta = tong * dau.OnHand,
                        ReservedDelta = tong * dau.Reserved,
                        HoldingDelta = tong * dau.Holding,
                        DamagedDelta = tong * dau.Damaged
                    };
                })
                .ToList());
        }

        public Task<DateTime?> GetEarliestOccurredAsync(
            DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
        {
            nhatKy.Add("som-nhat");

            return Task.FromResult(Dong
                .Where(x => x.GhiUtc >= recordedFromUtc && (occurredBeforeUtc is null || x.XayRaUtc < occurredBeforeUtc))
                .Select(x => (DateTime?)x.XayRaUtc)
                .Min());
        }
    }

    private sealed class KhoaGhiLai(List<string> nhatKy) : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default)
        {
            nhatKy.Add($"o:{projection}:{ngay:yyyy-MM-dd}");
            return Task.CompletedTask;
        }

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class GomLog : ILogger<BoGhiTonKhoNgay>
    {
        public List<(LogLevel Muc, string Noi)> Dong { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, formatter(state, exception)));
    }

    private sealed class Bo
    {
        public List<string> NhatKy { get; } = [];
        public SoCaiGia SoCai { get; }
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public GiaVonGia GiaVon { get; } = new();
        public GomLog Log { get; } = new();

        public Bo() => SoCai = new SoCaiGia(NhatKy);

        /// <summary>Một thể hiện mới = một lượt mới.</summary>
        public BoGhiTonKhoNgay Luot() => new(
            SoCai, GiaVon, Anh, new CongGhiAnhGia(Anh), new KhoaGhiLai(NhatKy), new GuidBaoCaoGia(), new TenantBaoCaoGia(), new DongHoBaoCaoGia(Luc),
            Options.Create(new ReportingOptions()), Log);

        /// <summary>10:00 giờ VN của ngày; ghi sổ từ lâu trước lượt, trừ khi truyền <paramref name="ghiUtc"/>.</summary>
        public void Ghi(string sku, StockMovementType loai, decimal soLuong, DateOnly ngay, DateTime? ghiUtc = null)
            => SoCai.Dong.Add(new ButToan(
                sku, loai, soLuong, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc), ghiUtc ?? Luc.AddDays(-1)));

        public decimal Mo(DateOnly ngay) => Assert.Single(Anh.TatCa, x => x.BusinessDate == ngay).OpeningQty;

        public decimal Dong(DateOnly ngay) => Assert.Single(Anh.TatCa, x => x.BusinessDate == ngay).ClosingOnHand;
    }

    private static Task<long> GhiNgayAsync(BoGhiTonKhoNgay boGhi, DateOnly ngay, params KyDaChot[] ky)
        => boGhi.GhiNgayAsync(ngay, ky, Guid.NewGuid(), CancellationToken.None);

    [Fact]
    public async Task Ba_ngay_lien__quet_so_du_dung_mot_lan()
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 10, N1.AddDays(-5));
        bo.Ghi("A", StockMovementType.Sale, 2, N1);
        bo.Ghi("A", StockMovementType.Sale, 3, N1.AddDays(1));
        var boGhi = bo.Luot();

        foreach (var i in Enumerable.Range(0, 3))
        {
            Assert.Equal(1, await GhiNgayAsync(boGhi, N1.AddDays(i)));
        }

        Assert.Equal(1, bo.SoCai.SoLanQuetSoDu);
        Assert.Equal((10m, 8m, 8m, 5m, 5m, 5m),
            (bo.Mo(N1), bo.Dong(N1), bo.Mo(N1.AddDays(1)), bo.Dong(N1.AddDays(1)), bo.Mo(N1.AddDays(2)), bo.Dong(N1.AddDays(2))));
    }

    [Theory]
    [InlineData(0, 2)]      // ghi ngay lúc lượt đang chạy
    [InlineData(-4, 2)]     // giờ ghi trước lúc quét 4 phút, commit sau: vẫn trong cửa sổ chồng
    [InlineData(-6, 1)]     // ngoài cửa sổ chồng: coi như lần quét đã thấy
    public async Task But_toan_lui_chen_giua_hai_ngay__quet_lai(int phutSoVoiLucQuet, int soLanQuet)
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 10, N1.AddDays(-5));
        var boGhi = bo.Luot();
        await GhiNgayAsync(boGhi, N1);

        bo.Ghi("A", StockMovementType.Receipt, 7, N1.AddDays(-1), Luc.AddMinutes(phutSoVoiLucQuet));
        await GhiNgayAsync(boGhi, N1.AddDays(1));

        Assert.Equal(soLanQuet, bo.SoCai.SoLanQuetSoDu);
        Assert.Equal(soLanQuet == 2 ? 17m : 10m, bo.Mo(N1.AddDays(1)));
    }

    [Fact]
    public async Task Tap_ngay_co_ky_chot_o_giua__ngay_mo_sau_khoang_trong_lay_ton_dau_tu_so_cai()
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 10, N1);
        bo.Ghi("A", StockMovementType.Sale, 4, N1.AddDays(1));   // ngày thuộc kỳ chốt, không tính lại
        var ky = new KyDaChot(Guid.NewGuid(), N1.AddDays(1), N1.AddDays(1), Luc);
        var tap = TapNgayTonKho.Tinh(N1.AddDays(3), N1, N1, N1, [ky]);
        var boGhi = bo.Luot();

        foreach (var ngay in tap.CacNgay)
        {
            await GhiNgayAsync(boGhi, ngay, ky);
        }

        Assert.Equal([N1, N1.AddDays(2)], tap.CacNgay);
        Assert.Equal(2, bo.SoCai.SoLanQuetSoDu);
        Assert.Equal(6m, bo.Mo(N1.AddDays(2)));
    }

    [Fact]
    public async Task Khoa_o_truoc_roi_moi_doc_nguon()
    {
        var bo = new Bo();

        await GhiNgayAsync(bo.Luot(), N1);

        Assert.Equal(["o:TonKhoNgay:2026-12-01", "so-du", "phat-sinh"], bo.NhatKy);
    }

    [Fact]
    public async Task Ngay_thuoc_ky_DaChot__NEM_0011_truoc_khi_doc_va_xoa()
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 10, N1);
        await GhiNgayAsync(bo.Luot(), N1);
        bo.NhatKy.Clear();

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => GhiNgayAsync(bo.Luot(), N1, new KyDaChot(Guid.NewGuid(), N1, N1, Luc)));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(["o:TonKhoNgay:2026-12-01"], bo.NhatKy);
        Assert.Single(bo.Anh.TatCa);
    }

    [Fact]
    public async Task Chay_lai__thay_ca_o__khong_nhan_ban__khoa_da_roi_o_khong_con_dong()
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 10, N1);
        bo.Ghi("B", StockMovementType.Receipt, 1, N1);
        await GhiNgayAsync(bo.Luot(), N1);
        await GhiNgayAsync(bo.Luot(), N1.AddDays(1));

        bo.SoCai.Dong.RemoveAll(x => x.Sku == "B");
        bo.Ghi("A", StockMovementType.Sale, 3, N1);
        Assert.Equal(1, await GhiNgayAsync(bo.Luot(), N1));

        Assert.Equal(7m, bo.Dong(N1));
        Assert.Equal(2, bo.Anh.TatCa.Count(x => x.BusinessDate == N1.AddDays(1)));   // ô ngày khác không đổi
    }

    [Fact]
    public async Task TC13_gia_von_tra_mot_lan_theo_SKU__thieu_hoac_USD_thi_trong_va_co_CostMissing()
    {
        var bo = new Bo();
        bo.Ghi("CO", StockMovementType.Receipt, 3, N1);
        bo.Ghi("KHONG", StockMovementType.Receipt, 3, N1);
        bo.Ghi("USD", StockMovementType.Receipt, 3, N1);
        bo.GiaVon.Gia["CO"] = (100m, "VND");
        bo.GiaVon.Gia["USD"] = (1m, "USD");

        await GhiNgayAsync(bo.Luot(), N1);

        Assert.Equal([("CO", N1), ("KHONG", N1), ("USD", N1)], Assert.Single(bo.GiaVon.LoiGoi));
        Assert.Equal(
            [("CO", (decimal?)300m, false, "VND"), ("KHONG", null, true, "VND"), ("USD", null, true, "VND")],
            bo.Anh.TatCa.OrderBy(x => x.Sku).Select(x => (x.Sku, x.InventoryValueAmount, x.CostMissing, x.Currency)));
    }

    [Fact]
    public async Task So_am__NEM_0006__log_Error_neu_kho_va_SKU__o_cu_con_nguyen()
    {
        var bo = new Bo();
        bo.Ghi("A", StockMovementType.Receipt, 1, N1);
        await GhiNgayAsync(bo.Luot(), N1);
        bo.Ghi("A", StockMovementType.ReservationRelease, 5, N1);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => GhiNgayAsync(bo.Luot(), N1));

        Assert.Equal(ReportingErrorCodes.TonKhoAm, loi.Code);
        Assert.Equal(1m, bo.Dong(N1));
        var log = Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Error);
        Assert.Contains(Kho.ToString(), log.Noi);
        Assert.Contains("SKU A", log.Noi);
    }
}

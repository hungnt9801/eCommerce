using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §5.6 việc A4 (lát 5c): ánh xạ DTO sổ cái (`AnhXaSoCai`, nội bộ) giữ đúng từng trường và từng dòng, đo qua
/// bộ ghi. Mỗi trường một số khác nhau; các delta là số tổng hợp, không theo luật của loại bút toán, để đổi chỗ trường thì lộ.
/// </summary>
public class AnhXaSoCaiTests
{
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private sealed class SoCai : IStockLedgerReportReader
    {
        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockBalanceDto>>(
            [
                new() { WarehouseId = Kho, Sku = "A", OnHand = 100, Reserved = 10, Holding = 5, Damaged = 2 },
                new() { WarehouseId = Kho, Sku = "B", OnHand = 200, Reserved = 20, Holding = 3, Damaged = 1 }
            ]);

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(DateTime f, DateTime t, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockMovementTotalDto>>(
            [
                new()
                {
                    WarehouseId = Kho, Sku = "A", MovementType = StockMovementType.Receipt, Quantity = 7,
                    OnHandDelta = 11, ReservedDelta = 3, HoldingDelta = 1, DamagedDelta = 0.5m
                },
                new()
                {
                    WarehouseId = Kho, Sku = "B", MovementType = StockMovementType.Sale, Quantity = 9,
                    OnHandDelta = -13, ReservedDelta = -4, HoldingDelta = -1, DamagedDelta = -0.5m
                }
            ]);

        public Task<DateTime?> GetEarliestOccurredAsync(DateTime f, DateTime? t = null, CancellationToken ct = default)
            => Task.FromResult<DateTime?>(null);
    }

    private sealed class Khoa : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task A4_moi_truong_va_moi_dong_cua_so_du_va_phat_sinh_vao_dung_cot()
    {
        var anh = new RepoBaoCaoGia<RptInventoryDailySnapshot>();
        var boGhi = new BoGhiTonKhoNgay(
            new SoCai(), new GiaVonGia(), anh, new CongGhiAnhGia(anh), new Khoa(), new GuidBaoCaoGia(), new TenantBaoCaoGia(),
            new DongHoBaoCaoGia(new DateTime(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc)),
            Options.Create(new ReportingOptions()), NullLogger<BoGhiTonKhoNgay>.Instance);

        await boGhi.GhiNgayAsync(new DateOnly(2026, 12, 1), [], Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(
            [
                (Kho, "A", 100m, 7m, 0m, 111m, 13m, 89.5m),
                (Kho, "B", 200m, 0m, 9m, 187m, 16m, 168.5m)
            ],
            anh.TatCa.OrderBy(x => x.Sku, StringComparer.Ordinal).Select(x => (
                x.WarehouseId, x.Sku, x.OpeningQty, x.ReceiptQty, x.SaleQty,
                x.ClosingOnHand, x.ClosingReserved, x.ClosingAvailable)));
    }
}

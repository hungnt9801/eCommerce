using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Linq;

namespace eCommerce.Tests.Inventory;

/// <summary>
/// `REP-003-arch` §6.2, lát 3 — cổng đọc sổ cái kho: hàm dấu (`D-721` ⑥ (i), `rep-003` TC-51), cách cộng, ranh giới mốc giờ,
/// kiểm đầu vào và log thời gian. SQL thật, DI của Host và `TC-52` (iii) nằm ở `InventoryStockLedgerReportHostTests`.
/// </summary>
public class StockLedgerReportReaderTests
{
    private static readonly DateTime Moc = new(2026, 12, 20, 17, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Kho1 = Guid.NewGuid();
    private static readonly Guid Kho2 = Guid.NewGuid();

    private readonly RepoGia<StockLedgerEntry> _soCai = new();
    private readonly LogGom _log = new();

    private StockLedgerReportReader Cong()
        => new(_soCai, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), _log);

    private void But(Guid kho, string sku, StockMovementType loai, decimal soLuong, DateTime occurred, DateTime? ghiLuc = null)
    {
        var but = new StockLedgerEntry(Guid.NewGuid(), kho, sku, loai, soLuong, 0m, occurred);
        typeof(StockLedgerEntry).GetProperty(nameof(StockLedgerEntry.CreationTime))!.SetValue(but, ghiLuc ?? occurred);
        _soCai.Them(but);
    }

    // ═════════════════════════ TC-51 / D-721 ⑥ (i) ═════════════════════════

    private static InventoryItem TonCoSanMoiChieu()
    {
        var ton = new InventoryItem(Guid.NewGuid(), Kho1, "A");
        ton.ApplyMovement(StockMovementType.Receipt, 100m);
        ton.ApplyMovement(StockMovementType.Reservation, 10m);
        ton.ApplyMovement(StockMovementType.ShippingOut, 6m);
        ton.ApplyMovement(StockMovementType.DamagedIn, 7m);
        ton.ApplyMovement(StockMovementType.WarrantyHold, 8m);
        ton.ApplyMovement(StockMovementType.Hold, 9m);
        // Không loại bút toán nào đổi `Transferring` ⇒ đặt thẳng để chiều này cũng có số.
        typeof(InventoryItem).GetProperty(nameof(InventoryItem.Transferring))!.SetValue(ton, 5m);
        return ton;
    }

    private static decimal[] CacChieu(InventoryItem t)
        => [t.OnHand, t.Reserved, t.Transferring, t.Shipping, t.Holding, t.Damaged, t.Warranty];

    [Fact]
    public void TC51_dau_cua_MOI_loai_bang_do_lech_that_cua_ApplyMovement()
    {
        foreach (var loai in Enum.GetValues<StockMovementType>())
        {
            var ton = TonCoSanMoiChieu();
            var truoc = CacChieu(ton);
            Assert.All(truoc, x => Assert.True(x > 0m));

            ton.ApplyMovement(loai, 1m);

            var that = CacChieu(ton).Zip(truoc, (sau, cu) => sau - cu).ToArray();
            var e = StockMovementEffect.Of(loai);
            decimal[] ham = [e.OnHand, e.Reserved, e.Transferring, e.Shipping, e.Holding, e.Damaged, e.Warranty];

            Assert.True(that.SequenceEqual(ham), $"{loai}: ApplyMovement = [{string.Join(",", that)}], hàm dấu = [{string.Join(",", ham)}]");
        }
    }

    [Fact]
    public void TC51_loai_la_thi_NEM()
        => Assert.Throws<ArgumentOutOfRangeException>(() => StockMovementEffect.Of((StockMovementType)99));

    // ═════════════════════════ Số dư ═════════════════════════

    [Fact]
    public async Task So_du_cong_theo_kho_SKU__khop_InventoryItem_qua_du_moi_loai_but_toan()
    {
        var ton = new InventoryItem(Guid.NewGuid(), Kho1, "A");
        var gio = 0;
        void Ghi(StockMovementType loai, decimal soLuong)
        {
            ton.ApplyMovement(loai, soLuong);
            But(Kho1, "A", loai, soLuong, Moc.AddHours(-100 + gio++));
        }

        Ghi(StockMovementType.Receipt, 200m);
        var soLuong = 1m;
        foreach (var loai in Enum.GetValues<StockMovementType>())
        {
            // Loại làm GIẢM một chiều thì nạp chiều đó trước.
            if (loai == StockMovementType.ReservationRelease) Ghi(StockMovementType.Reservation, 20m);
            if (loai == StockMovementType.ShippingReturn) Ghi(StockMovementType.ShippingOut, 20m);
            if (loai == StockMovementType.DamagedOut) Ghi(StockMovementType.DamagedIn, 30m);
            if (loai == StockMovementType.WarrantyRelease) Ghi(StockMovementType.WarrantyHold, 20m);
            if (loai == StockMovementType.HoldRelease) Ghi(StockMovementType.Hold, 25m);
            Ghi(loai, soLuong += 0.125m);
        }

        var dong = Assert.Single(await Cong().GetBalancesAsync(Moc));

        Assert.Equal((Kho1, "A"), (dong.WarehouseId, dong.Sku));
        Assert.Equal((ton.OnHand, ton.Reserved, ton.Holding, ton.Damaged), (dong.OnHand, dong.Reserved, dong.Holding, dong.Damaged));
        Assert.True(dong.Reserved > 0m && dong.Holding > 0m && dong.Damaged > 0m); // ca phải thực sự chạm ba chiều này
        // Bốn số khác nhau từng đôi: gán lẫn chiều này sang chiều kia thì phép so ở trên đỏ.
        Assert.Equal(4, new HashSet<decimal> { dong.OnHand, dong.Reserved, dong.Holding, dong.Damaged }.Count);
    }

    [Fact]
    public async Task So_du__khong_gom_dung_moc__tach_kho_va_SKU__giu_cap_ve_0__so_am_tra_nguyen()
    {
        But(Kho1, "A", StockMovementType.Receipt, 5m, Moc.AddDays(-30));
        But(Kho1, "A", StockMovementType.Receipt, 100m, Moc);                       // đúng mốc ⇒ KHÔNG tính
        But(Kho2, "A", StockMovementType.Receipt, 3m, Moc.AddDays(-1));
        But(Kho1, "B", StockMovementType.Receipt, 2m, Moc.AddDays(-2));
        But(Kho1, "B", StockMovementType.Sale, 2m, Moc.AddDays(-1));
        But(Kho2, "C", StockMovementType.ReservationRelease, 4m, Moc.AddTicks(-10)); // nhả ghi lùi trước lúc giữ

        var soDu = (await Cong().GetBalancesAsync(Moc)).ToDictionary(x => (x.WarehouseId, x.Sku));

        Assert.Equal(4, soDu.Count);
        Assert.Equal(5m, soDu[(Kho1, "A")].OnHand);
        Assert.Equal(3m, soDu[(Kho2, "A")].OnHand);
        Assert.Equal(0m, soDu[(Kho1, "B")].OnHand);
        Assert.Equal(-4m, soDu[(Kho2, "C")].Reserved);
    }

    // ═════════════════════════ Phát sinh ═════════════════════════

    [Fact]
    public async Task Phat_sinh_nua_khoang__nhom_theo_loai__Delta_nhan_dau()
    {
        var den = Moc.AddHours(24);
        But(Kho1, "A", StockMovementType.DamagedOut, 2m, Moc);                  // đúng fromUtc ⇒ tính
        But(Kho1, "A", StockMovementType.DamagedOut, 1.5m, Moc.AddHours(5));
        But(Kho1, "A", StockMovementType.Reservation, 4m, Moc.AddHours(6));
        But(Kho1, "A", StockMovementType.HoldRelease, 1m, den.AddTicks(-10));
        But(Kho1, "A", StockMovementType.Receipt, 99m, den);                    // đúng toUtc ⇒ KHÔNG
        But(Kho1, "A", StockMovementType.Receipt, 99m, Moc.AddTicks(-10));

        var phatSinh = (await Cong().GetMovementTotalsAsync(Moc, den)).ToDictionary(x => x.MovementType);

        Assert.Equal(3, phatSinh.Count);
        static (decimal, decimal, decimal, decimal, decimal) So(StockMovementTotalDto x)
            => (x.Quantity, x.OnHandDelta, x.ReservedDelta, x.HoldingDelta, x.DamagedDelta);
        Assert.Equal((3.5m, -3.5m, 0m, 0m, -3.5m), So(phatSinh[StockMovementType.DamagedOut]));
        Assert.Equal((4m, 0m, 4m, 0m, 0m), So(phatSinh[StockMovementType.Reservation]));
        Assert.Equal((1m, 0m, 0m, -1m, 0m), So(phatSinh[StockMovementType.HoldRelease]));
        Assert.All(phatSinh.Values, x => Assert.Equal((Kho1, "A"), (x.WarehouseId, x.Sku)));
    }

    // ═════════════════════════ Giờ nghiệp vụ sớm nhất ═════════════════════════

    [Fact]
    public async Task Som_nhat__loc_theo_gio_GHI_lay_gio_NGHIEP_VU()
    {
        var cuaSo = Moc.AddDays(-3);
        // Bút toán sớm nhất KHÔNG được chèn đầu: lấy dòng đầu thay vì `Min` thì đỏ.
        But(Kho1, "A", StockMovementType.Receipt, 1m, Moc.AddDays(-1), Moc);
        But(Kho1, "A", StockMovementType.Receipt, 1m, Moc.AddDays(-200), cuaSo.AddTicks(-10)); // ghi trước cửa sổ
        But(Kho1, "A", StockMovementType.Receipt, 1m, Moc.AddDays(-40), cuaSo);                // đúng mốc ghi ⇒ tính

        Assert.Equal(Moc.AddDays(-40), await Cong().GetEarliestOccurredAsync(cuaSo));
        Assert.Equal(Moc.AddDays(-40), await Cong().GetEarliestOccurredAsync(cuaSo, Moc.AddDays(-39)));
        Assert.Null(await Cong().GetEarliestOccurredAsync(cuaSo, Moc.AddDays(-40)));          // occurredBefore KHÔNG gồm
        Assert.Null(await Cong().GetEarliestOccurredAsync(Moc.AddTicks(10)));
    }

    // ═════════════════════════ Đầu vào, log ═════════════════════════

    [Fact]
    public async Task Dau_vao_sai_thi_NEM_TRUOC_moi_truy_van()
    {
        // Kho và bộ thực thi `null`: chạm tới truy vấn là NullReferenceException, không phải ArgumentException.
        var cong = new StockLedgerReportReader(null!, null!, NullLogger<StockLedgerReportReader>.Instance);
        var diaPhuong = DateTime.SpecifyKind(Moc, DateTimeKind.Unspecified);

        Func<Task>[] sai =
        [
            () => cong.GetBalancesAsync(diaPhuong),
            () => cong.GetMovementTotalsAsync(diaPhuong, Moc.AddHours(1)),
            () => cong.GetMovementTotalsAsync(Moc, DateTime.SpecifyKind(Moc.AddHours(1), DateTimeKind.Local)),
            () => cong.GetMovementTotalsAsync(Moc, Moc),
            () => cong.GetMovementTotalsAsync(Moc, Moc.AddTicks(-10)),
            () => cong.GetMovementTotalsAsync(Moc, Moc.AddHours(24).AddTicks(10)),
            () => cong.GetEarliestOccurredAsync(diaPhuong),
            () => cong.GetEarliestOccurredAsync(Moc, diaPhuong),
        ];

        foreach (var goi in sai)
            await Assert.ThrowsAnyAsync<ArgumentException>(goi);
    }

    [Fact]
    public async Task Moi_cau_doc_ghi_log_DurationMs_va_so_nhom()
    {
        But(Kho1, "A", StockMovementType.Receipt, 1m, Moc.AddHours(-2));
        But(Kho1, "A", StockMovementType.Receipt, 1m, Moc.AddHours(-1));
        But(Kho1, "A", StockMovementType.Sale, 1m, Moc.AddHours(-1));
        But(Kho2, "A", StockMovementType.Receipt, 1m, Moc.AddHours(-1));

        await Cong().GetBalancesAsync(Moc);
        await Cong().GetMovementTotalsAsync(Moc.AddHours(-24), Moc);
        await Cong().GetEarliestOccurredAsync(Moc.AddDays(-1));
        await Cong().GetEarliestOccurredAsync(Moc.AddDays(1));          // không có bút toán ⇒ 0 nhóm

        Assert.Equal(["so-du", "phat-sinh", "som-nhat", "som-nhat"], _log.Dong.Select(x => (string)x.Truong["Cau"]!));
        Assert.Equal([3, 3, 1, 0], _log.Dong.Select(x => (int)x.Truong["SoNhom"]!));
        Assert.All(_log.Dong, x =>
        {
            Assert.InRange((long)x.Truong["DurationMs"]!, 0L, 10_000L);
            Assert.Equal(LogLevel.Information, x.Muc);
        });
    }

    [Theory]
    [InlineData(0, LogLevel.Information)]
    [InlineData(10_000, LogLevel.Information)]
    [InlineData(10_001, LogLevel.Warning)]
    public void Qua_10_giay_thi_Warning(long durationMs, LogLevel mong)
        => Assert.Equal(mong, StockLedgerReportReader.MucLog(durationMs));

    private sealed class LogGom : ILogger<StockLedgerReportReader>
    {
        public List<(LogLevel Muc, Dictionary<string, object?> Truong)> Dong { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(x => x.Key, x => x.Value)));
    }
}

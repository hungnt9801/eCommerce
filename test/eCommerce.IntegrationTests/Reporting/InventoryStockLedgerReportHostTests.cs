using System.Collections.Concurrent;
using System.Diagnostics;
using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests.Reporting;

/// <summary>
/// `REP-003-arch` §6.2, lát 3 — <see cref="IStockLedgerReportReader"/> lấy từ DI của Host trên PostgreSQL thật: `D-721` ⑥ (iii)
/// (`rep-003` TC-52 (iii)) qua đúng các dịch vụ ghi kho, và hai câu SQL đi đúng hai index mới của lát 2.
/// </summary>
[Collection("loyalty-host")]
public class InventoryStockLedgerReportHostTests(LoyaltyHostFixture ha)
{
    private async Task<T> TrongUowAsync<T>(Guid tenant, Func<IServiceProvider, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using (sp.GetRequiredService<ICurrentTenant>().Change(tenant))
        using (var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true))
        {
            var kq = await viec(sp);
            await uow.CompleteAsync();
            return kq;
        }
    }

    private Task<T> DocAsync<T>(Guid tenant, Func<IStockLedgerReportReader, Task<T>> viec)
        => TrongUowAsync(tenant, sp => viec(sp.GetRequiredService<IStockLedgerReportReader>()));

    private Task GhiAsync(Guid tenant, Func<IServiceProvider, Task> viec)
        => TrongUowAsync(tenant, async sp => { await viec(sp); return true; });

    private async Task<Guid> KhoMoiAsync(Guid tenant)
    {
        var id = Guid.NewGuid();
        await GhiAsync(tenant, sp => sp.GetRequiredService<IRepository<Warehouse, Guid>>()
            .InsertAsync(new Warehouse(id, "R3-" + id.ToString("N")[..16], "Kho kiểm thử cổng sổ cái"), autoSave: true));
        return id;
    }

    private Task ChungTuAsync(Guid tenant, Guid kho, string sku, StockDocumentType loai, decimal soLuong, bool hangLoi = false)
        => GhiAsync(tenant, async sp =>
        {
            var at = DateTime.UtcNow;
            var ct = new StockDocument(Guid.NewGuid(), loai, "R3-" + Guid.NewGuid().ToString("N")[..16], kho, at);
            await sp.GetRequiredService<IRepository<StockDocument, Guid>>().InsertAsync(ct, autoSave: true);
            await sp.GetRequiredService<IRepository<StockDocumentLine, Guid>>()
                .InsertAsync(new StockDocumentLine(Guid.NewGuid(), ct.Id, sku, soLuong), autoSave: true);
            await sp.GetRequiredService<StockPostingService>().GhiSoAsync(ct.Id, at, hangLoi);
        });

    /// <summary>Tạm giữ chưa có luồng nghiệp vụ nào ghi: làm đúng cặp mà mọi bên ghi làm (`ApplyMovement` + bút toán, một UoW).</summary>
    private Task TamGiuAsync(Guid tenant, Guid kho, string sku, StockMovementType loai, decimal soLuong)
        => GhiAsync(tenant, async sp =>
        {
            var tonRepo = sp.GetRequiredService<IRepository<InventoryItem, Guid>>();
            var ton = await tonRepo.GetAsync(x => x.WarehouseId == kho && x.Sku == sku);
            ton.ApplyMovement(loai, soLuong);
            await tonRepo.UpdateAsync(ton, autoSave: true);
            await sp.GetRequiredService<IRepository<StockLedgerEntry, Guid>>().InsertAsync(
                new StockLedgerEntry(Guid.NewGuid(), kho, sku, loai, soLuong, ton.OnHand, DateTime.UtcNow), autoSave: true);
        });

    private Task GiuAsync(Guid tenant, Guid kho, string sku, int soLuong, string nguon)
        => GhiAsync(tenant, sp => sp.GetRequiredService<StockReservationService>()
            .GiuChoAsync(kho, sku, soLuong, DateTime.UtcNow, TimeSpan.FromMinutes(60), "Test", nguon, null));

    [Fact]
    public async Task Resolve_tu_DI_cua_Host()
        => Assert.Equal(
            "eCommerce.Inventory.Reporting.StockLedgerReportReader",
            await TrongUowAsync(Guid.NewGuid(), sp => Task.FromResult(
                Volo.Abp.DynamicProxy.ProxyHelper.UnProxy(sp.GetRequiredService<IStockLedgerReportReader>()).GetType().FullName)));

    [Fact]
    public async Task TC52_iii_chuoi_giu_chot_tam_giu_hang_loi__so_cong_don_bang_InvItems()
    {
        var tenant = Guid.NewGuid();
        var khac = Guid.NewGuid();
        var kho = await KhoMoiAsync(tenant);
        var sku = "R3-" + Guid.NewGuid().ToString("N")[..12];

        await ChungTuAsync(tenant, kho, sku, StockDocumentType.GoodsReceipt, 100m);
        await GiuAsync(tenant, kho, sku, 10, "R1-" + sku);
        await GiuAsync(tenant, kho, sku, 7, "R2-" + sku);
        await GhiAsync(tenant, sp => sp.GetRequiredService<ChotGiuChoService>().ChotTheoNguonAsync("R1-" + sku, DateTime.UtcNow));
        await ChungTuAsync(tenant, kho, sku, StockDocumentType.CustomerReturn, 3m, hangLoi: true);
        await TamGiuAsync(tenant, kho, sku, StockMovementType.Hold, 5m);
        await TamGiuAsync(tenant, kho, sku, StockMovementType.HoldRelease, 1m);
        var khoKhac = await KhoMoiAsync(khac);
        await ChungTuAsync(khac, khoKhac, sku, StockDocumentType.GoodsReceipt, 500m);

        var ton = await TrongUowAsync(tenant, sp => sp.GetRequiredService<IRepository<InventoryItem, Guid>>()
            .GetAsync(x => x.WarehouseId == kho && x.Sku == sku));
        Assert.Equal((93m, 7m, 4m, 3m, 79m), (ton.OnHand, ton.Reserved, ton.Holding, ton.Damaged, ton.Available));

        var mocSau = DateTime.UtcNow.AddMinutes(5);
        var dong = Assert.Single(await DocAsync(tenant, c => c.GetBalancesAsync(mocSau)));   // tenant khác không lọt vào

        Assert.Equal((kho, sku), (dong.WarehouseId, dong.Sku));
        Assert.Equal(ton.Reserved, dong.Reserved);
        Assert.Equal(ton.Available, dong.OnHand - dong.Reserved - dong.Holding - dong.Damaged);
        Assert.Equal((ton.OnHand, ton.Holding, ton.Damaged), (dong.OnHand, dong.Holding, dong.Damaged));

        var phatSinh = await DocAsync(tenant, c => c.GetMovementTotalsAsync(mocSau.AddHours(-24), mocSau));
        Assert.Equal(
            (dong.OnHand, dong.Reserved, dong.Holding, dong.Damaged),
            (phatSinh.Sum(x => x.OnHandDelta), phatSinh.Sum(x => x.ReservedDelta), phatSinh.Sum(x => x.HoldingDelta), phatSinh.Sum(x => x.DamagedDelta)));
    }

    /// <summary>
    /// Hai tenant ghi cùng (kho, SKU). Mỗi câu đọc của <c>A</c> chỉ được thấy bút toán của <c>A</c>: tắt data filter
    /// <c>IMultiTenant</c> ở BẤT KỲ câu nào thì số của <c>B</c> lọt vào.
    /// </summary>
    [Fact]
    public async Task Cach_ly_tenant__ca_ba_cau_doc_chi_thay_but_toan_cua_minh()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var kho = Guid.NewGuid();
        var sku = "R3-" + Guid.NewGuid().ToString("N")[..12];
        var gio = DateTime.UtcNow;
        var bayGio = new DateTime(gio.Ticks - gio.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

        Task ButAsync(Guid tenant, decimal soLuong, DateTime occurred)
            => GhiAsync(tenant, sp => sp.GetRequiredService<IRepository<StockLedgerEntry, Guid>>().InsertAsync(
                new StockLedgerEntry(Guid.NewGuid(), kho, sku, StockMovementType.Receipt, soLuong, soLuong, occurred), autoSave: true));

        try
        {
            await ButAsync(a, 5m, bayGio.AddHours(-1));
            await ButAsync(b, 500m, bayGio.AddHours(-2));      // trong cửa sổ phát sinh
            await ButAsync(b, 700m, bayGio.AddDays(-4000));    // sớm hơn mọi bút toán của A

            var soDu = await DocAsync(a, c => c.GetBalancesAsync(bayGio.AddMinutes(5)));
            var phatSinh = await DocAsync(a, c => c.GetMovementTotalsAsync(bayGio.AddHours(-23), bayGio.AddMinutes(5)));
            var somNhat = await DocAsync(a, c => c.GetEarliestOccurredAsync(bayGio.AddMinutes(-5)));

            Assert.Equal(5m, Assert.Single(soDu, x => x.WarehouseId == kho).OnHand);
            Assert.Equal(5m, Assert.Single(phatSinh, x => x.WarehouseId == kho).Quantity);
            Assert.Equal(bayGio.AddHours(-1), somNhat);
        }
        finally
        {
            await ChayAsync("""delete from "InvStockLedger" where "TenantId" in ($1, $2)""", a, b);
        }
    }

    // ═════════════════════════ EXPLAIN ═════════════════════════

    /// <summary>Bắt đúng câu EF gửi đi (kèm tham số thật) của một tenant, để EXPLAIN chính nó.</summary>
    private sealed class BatLenh : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly Guid _tenant;
        private readonly ConcurrentBag<IDisposable> _dangKy = [];

        public ConcurrentQueue<(string Sql, NpgsqlParameter[] ThamSo)> Lenh { get; } = new();

        public BatLenh(Guid tenant)
        {
            _tenant = tenant;
            _dangKy.Add(DiagnosticListener.AllListeners.Subscribe(this));
        }

        public void OnNext(DiagnosticListener nguon)
        {
            if (nguon.Name == DbLoggerCategory.Name)
                _dangKy.Add(nguon.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> suKien)
        {
            if (suKien.Key == RelationalEventId.CommandExecuting.Name
                && suKien.Value is CommandEventData { Command: NpgsqlCommand lenh }
                && lenh.CommandText.Contains("\"InvStockLedger\"")
                && lenh.Parameters.Any(x => _tenant.Equals(x.Value)))
            {
                Lenh.Enqueue((lenh.CommandText, lenh.Parameters.Select(x => ((ICloneable)x).Clone()).Cast<NpgsqlParameter>().ToArray()));
            }
        }

        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void Dispose()
        {
            foreach (var d in _dangKy)
                d.Dispose();
        }
    }

    private async Task ChayAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<string> KeHoachAsync(Guid tenant, Func<IStockLedgerReportReader, Task> goi)
    {
        using var bat = new BatLenh(tenant);
        await DocAsync(tenant, async c => { await goi(c); return true; });
        var (sql, thamSo) = Assert.Single(bat.Lenh);

        await using var cmd = ha.Nguon.CreateCommand("EXPLAIN " + sql);
        cmd.Parameters.AddRange(thamSo);
        await using var doc = await cmd.ExecuteReaderAsync();
        var dong = new List<string>();
        while (await doc.ReadAsync())
            dong.Add(doc.GetString(0));
        return string.Join("\n", dong);
    }

    [Fact]
    public async Task EXPLAIN_phat_sinh_va_som_nhat_di_dung_index_moi()
    {
        const string TheoGioGhi = "IX_InvStockLedger_TenantId_CreationTime";
        const string TheoGioNghiepVu = "IX_InvStockLedger_TenantId_OccurredAt";
        var tenant = Guid.NewGuid();
        var kho = Guid.NewGuid();
        var gio = DateTime.UtcNow;
        var bayGio = new DateTime(gio.Ticks - gio.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        const string Gieo = """
            insert into "InvStockLedger"
                ("Id", "TenantId", "WarehouseId", "Sku", "MovementType", "QuantityDelta", "BalanceAfter", "OccurredAtUtc", "CreationTime", "IsDeleted")
            select gen_random_uuid(), $1, $2, 'SKU-' || (g % 500), 0, 1, 1, $3 - (g % $4) * interval '1 day', $5, false
            from generate_series(1, $6) g
            """;
        try
        {
            // 400 ngày lịch sử (giờ ghi cũ) + một nhúm vừa ghi, lùi giờ nghiệp vụ 2 ngày.
            await ChayAsync(Gieo, tenant, kho, bayGio.AddDays(-10), 400, bayGio.AddDays(-10), 200_000);
            await ChayAsync(Gieo, tenant, kho, bayGio.AddDays(-2), 1, bayGio, 500);
            await ChayAsync("""analyze "InvStockLedger" """);

            // Ngày gần hiện tại: riêng cận dưới đã đủ chọn lọc để planner dùng index, nên cận trên rơi khỏi `Index Cond`
            // (thành `Filter`) thì khẳng định bên dưới đỏ.
            var den = bayGio.AddDays(-12);
            var phatSinh = await KeHoachAsync(tenant, c => c.GetMovementTotalsAsync(den.AddDays(-1), den));
            Assert.True(phatSinh.Contains(TheoGioNghiepVu), phatSinh);
            Assert.Matches("""Index Cond: \(.*"OccurredAtUtc" >=.*"OccurredAtUtc" <""", phatSinh);     // khoảng ngày nằm ở điều kiện index

            var cuaSo = bayGio.AddDays(-3);
            foreach (DateTime? truoc in new DateTime?[] { null, bayGio })
            {
                var somNhat = await KeHoachAsync(tenant, c => c.GetEarliestOccurredAsync(cuaSo, truoc));
                Assert.True(somNhat.Contains(TheoGioGhi), somNhat);
                Assert.Matches("""Index Cond: \(.*"CreationTime" >=""", somNhat);
                Assert.DoesNotContain(TheoGioNghiepVu, somNhat);
                Assert.Equal(bayGio.AddDays(-2), await DocAsync(tenant, c => c.GetEarliestOccurredAsync(cuaSo, truoc)));
            }
        }
        finally
        {
            await ChayAsync("""delete from "InvStockLedger" where "TenantId" = $1""", tenant);
            await ChayAsync("""analyze "InvStockLedger" """);
        }
    }
}

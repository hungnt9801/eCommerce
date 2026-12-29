using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace eCommerce.IntegrationTests.Reporting;

/// <summary>
/// `REP-003-arch` §7.2 — migration `Wp33_BaoCao_TonKho_Kenh`: bốn bảng mới, nới ba CHECK, bốn index trên bảng nguồn.
/// `rep-003` TC-39 (ii)(iii), TC-46 (v).
/// </summary>
[Collection("postgres")]
public class PostgreSqlWp33TonKhoKenhSchemaTests(PostgreSqlSchemaFixture fixture)
{
    private const string MigrationTruoc = "20261229011604_Wp33_LuotChay_AttemptNo";
    private const string MigrationNay = "20261229120019_Wp33_BaoCao_TonKho_Kenh";

    private static string SqlMigration()
    {
        var options = new DbContextOptionsBuilder<eCommerceDbContext>().UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi").Options;
        using var db = new eCommerceDbContext(options);
        return db.GetService<IMigrator>().GenerateScript(MigrationTruoc, MigrationNay);
    }

    /// <summary>Cắt theo MÃ migration (`D-558`): phần đứng trước, và đúng khối của migration này.</summary>
    private static (string Truoc, string Khoi) TachSchema()
    {
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "schema.sql"));

        int HetKhoi(string ma)
        {
            var i = sql.IndexOf($"'{ma}'", StringComparison.Ordinal);
            Assert.True(i > 0, $"schema.sql thiếu migration {ma}");
            return sql.IndexOf("COMMIT;", i, StringComparison.Ordinal) + "COMMIT;".Length;
        }

        var dau = HetKhoi(MigrationTruoc);
        return (sql[..dau], sql[dau..HetKhoi(MigrationNay)]);
    }

    private static string[] DongCoChu(string sql)
        => sql.Replace("\uFEFF", string.Empty).Split('\n').Select(x => x.TrimEnd()).Where(x => x.Length > 0).ToArray();

    [Fact]
    public void Khoi_trong_schema_sql_trung_script_EF__chi_mo_rong()
    {
        var sql = SqlMigration();

        Assert.Equal(DongCoChu(sql), DongCoChu(TachSchema().Khoi));
        Assert.DoesNotMatch(@"(?i)\b(DROP TABLE|DROP COLUMN|DROP INDEX|TRUNCATE|DELETE\s+FROM|UPDATE\s+""|ALTER\s+COLUMN|RENAME)\b", sql);

        // Ba CHECK được gỡ rồi thêm lại rộng hơn; không gỡ gì khác, không thêm cột vào bảng cũ.
        string[] noi =
        [
            "CK_RepConsistencyChecks_MismatchKind_HopLe", "CK_RepConsistencyChecks_Projection_HopLe", "CK_RepRunLogs_Projection_HopLe"
        ];
        Assert.Equal(noi, Regex.Matches(sql, "DROP CONSTRAINT \"(\\w+)\"").Select(x => x.Groups[1].Value).Order());
        Assert.Equal(noi, Regex.Matches(sql, "ADD CONSTRAINT \"(\\w+)\"").Select(x => x.Groups[1].Value).Order());
        Assert.DoesNotMatch("ALTER TABLE \"\\w+\" ADD \"", sql);
    }

    /// <summary>TC-46 (v): dòng cũ sống qua migration; giá trị mới trước đó bị `23514`, sau đó ghi được; ngoài miền vẫn `23514`.</summary>
    [Fact]
    public async Task TC46_v_ba_CHECK_duoc_noi_tren_bang_da_co_du_lieu()
    {
        var tenDb = "wp33_kenh_" + Guid.NewGuid().ToString("N")[..10];
        await ChayAsync(fixture.DataSource, $"create database \"{tenDb}\"");

        try
        {
            await using var ds = NpgsqlDataSource.Create(
                new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = tenDb, Pooling = false }.ConnectionString);
            await ChayAsync(ds, TachSchema().Truoc);

            await ChayAsync(ds, Luot(1));
            await ChayAsync(ds, Lech(1, 4));
            await KiemViPhamAsync(ds, Luot(2), "CK_RepRunLogs_Projection_HopLe");
            await KiemViPhamAsync(ds, Lech(2, 0), "CK_RepConsistencyChecks_Projection_HopLe");
            await KiemViPhamAsync(ds, Lech(0, 5), "CK_RepConsistencyChecks_MismatchKind_HopLe");

            await ChayAsync(ds, SqlMigration());

            foreach (var p in new[] { 2, 3, 4 })
            {
                await ChayAsync(ds, Luot(p));
                await ChayAsync(ds, Lech(p, 5));
                await ChayAsync(ds, Lech(p, 6));
            }

            await KiemViPhamAsync(ds, Luot(5), "CK_RepRunLogs_Projection_HopLe");
            await KiemViPhamAsync(ds, Lech(5, 0), "CK_RepConsistencyChecks_Projection_HopLe");
            await KiemViPhamAsync(ds, Lech(0, 7), "CK_RepConsistencyChecks_MismatchKind_HopLe");
        }
        finally
        {
            await ChayAsync(fixture.DataSource, $"drop database if exists \"{tenDb}\" with (force)");
        }
    }

    /// <summary>
    /// TC-39 (ii): ba lệnh chèn tay đi ngược "cờ ⇔ trống" đều `23514`; hai dòng đúng luật thì chèn được. Thêm chiều ngược
    /// (thiếu mà vẫn có số) và vế giá trị đầu kỳ: mỗi vế của CHECK ba cột phải tự đỏ được.
    /// </summary>
    [Fact]
    public async Task TC39_ii_co_va_so_khong_duoc_noi_nguoc_nhau()
    {
        var ds = fixture.DataSource;
        const string vongQuay = "CK_RptInventoryTurnover_GiaVon_CoCo";
        const string tonNgay = "CK_RptInventoryDailySnapshots_GiaTri_CoCo";

        await ChayAsync(ds, VongQuay(thieu: false, cogs: "0"));
        await ChayAsync(ds, VongQuay(thieu: true, cogs: "null", dau: "null", cuoi: "null"));
        await ChayAsync(ds, TonNgay(thieu: true, giaTri: "null"));

        await KiemViPhamAsync(ds, VongQuay(thieu: false, cogs: "null"), vongQuay);
        await KiemViPhamAsync(ds, TonNgay(thieu: true, giaTri: "0"), tonNgay);
        await KiemViPhamAsync(ds, VongQuay(thieu: false, cogs: "1", cuoi: "null"), vongQuay);

        await KiemViPhamAsync(ds, VongQuay(thieu: false, cogs: "1", dau: "null"), vongQuay);
        await KiemViPhamAsync(ds, VongQuay(thieu: true, cogs: "1", dau: "null", cuoi: "null"), vongQuay);
        await KiemViPhamAsync(ds, VongQuay(thieu: true, cogs: "null", dau: "1", cuoi: "null"), vongQuay);
        await KiemViPhamAsync(ds, VongQuay(thieu: true, cogs: "null", dau: "null", cuoi: "1"), vongQuay);
        await KiemViPhamAsync(ds, TonNgay(thieu: false, giaTri: "null"), tonNgay);
    }

    [Fact]
    public async Task CHECK_con_lai_cua_bon_bang_moi_co_hieu_luc()
    {
        var ds = fixture.DataSource;
        const string tonCuoi = "CK_RptInventoryDailySnapshots_TonCuoi_KhongAm";
        const string khaDung = "CK_RptInventoryDailySnapshots_KhaDung_TrongKhoang";
        const string thieuGiaVon = "CK_RptInventoryTurnover_ThieuGiaVon_KhongVongQuay";

        // Mỗi dòng sai chỉ phạm ĐÚNG MỘT CHECK, để bỏ CHECK đó thì dòng lọt.
        await ChayAsync(ds, TonNgay(onHand: "5", reserved: "2", available: "3"));
        await KiemViPhamAsync(ds, TonNgay(onHand: "-1", reserved: "-5", available: "0"), tonCuoi);
        await KiemViPhamAsync(ds, TonNgay(reserved: "-1"), tonCuoi);
        await KiemViPhamAsync(ds, TonNgay(onHand: "5", reserved: "2", available: "4"), khaDung);
        await KiemViPhamAsync(ds, TonNgay(onHand: "5", available: "-1"), khaDung);

        await KiemViPhamAsync(ds, VongQuay(thieu: true, cogs: "null", dau: "null", cuoi: "null", ratio: "1"), thieuGiaVon);
        await KiemViPhamAsync(ds, VongQuay(thieu: true, cogs: "null", dau: "null", cuoi: "null", ngayTon: "30"), thieuGiaVon);
        await ChayAsync(ds, VongQuay(ratio: "1", ngayTon: "30", lop: 0));
        await KiemViPhamAsync(ds, VongQuay(lop: 5), "CK_RptInventoryTurnover_MovementClass_HopLe");
        await KiemViPhamAsync(ds, VongQuay(lop: -1), "CK_RptInventoryTurnover_MovementClass_HopLe");

        await ChayAsync(ds, Kenh());
        await ChayAsync(ds, Kenh(cho: true, phiThuc: "1"));
        await ChayAsync(ds, Kenh(cho: false));
        await ChayAsync(ds, Kenh(thieu: true, gm1: "null", gm2: "null"));
        await KiemViPhamAsync(ds, Kenh(thieu: false, gm1: "null", gm2: "null"), "CK_RptChannelDailyPerformance_LaiGop1_CoCo");
        await KiemViPhamAsync(ds, Kenh(thieu: true), "CK_RptChannelDailyPerformance_LaiGop1_CoCo");
        await KiemViPhamAsync(ds, Kenh(gm2: "null"), "CK_RptChannelDailyPerformance_LaiGop2_CungTrong");
        await KiemViPhamAsync(ds, Kenh(thieu: true, gm1: "null"), "CK_RptChannelDailyPerformance_LaiGop2_CungTrong");
        await KiemViPhamAsync(ds, Kenh(cho: false, phiThuc: "1"), "CK_RptChannelDailyPerformance_PhiSanThucTe_ChoDoiSoat");

        foreach (var phepChieu in new[] { 0, 1, 5 })
        {
            await KiemViPhamAsync(ds, Moc(phepChieu), "CK_RptLaneMarks_Projection_HopLe");
        }

        foreach (var phepChieu in new[] { 3, 4 })
        {
            await ChayAsync(ds, Moc(phepChieu, $"'{Guid.NewGuid()}'"));
        }
    }

    /// <summary>`REP-003-arch` §7.2: số lượng `numeric(18,3)`, tiền `numeric(18,4)`, tỉ số vòng quay `numeric(18,6)`.</summary>
    [Fact]
    public async Task Cot_so_cua_bon_bang_dung_do_chinh_xac()
    {
        const string bang = "('RptInventoryDailySnapshots','RptInventoryTurnover','RptChannelDailyPerformance','RptLaneMarks')";

        // Vế đầu chống lưới rỗng: đếm đủ số cột thuộc ba nhóm đuôi tên.
        Assert.Equal("30|0", await MotAsync(
            $"""
            select count(*)::text || '|' || count(*) filter (where numeric_precision <> 18 or numeric_scale <>
                       case when column_name like '%Amount' then 4 when column_name = 'TurnoverRatio' then 6 else 3 end)::text
            from information_schema.columns
            where table_name in {bang} and data_type = 'numeric'
            """));
    }

    /// <summary>`rep-003` §5.2: cột `bool` mới không `DEFAULT`, không trống — thiếu gán là lỗi, không thành `false` im lặng.</summary>
    [Fact]
    public async Task Moi_cot_bool_cua_bon_bang_NOT_NULL_khong_DEFAULT()
        => Assert.Equal("5|0", await MotAsync(
            """
            select count(*)::text || '|' || count(*) filter (where is_nullable <> 'NO' or column_default is not null)::text
            from information_schema.columns
            where table_name in ('RptInventoryDailySnapshots','RptInventoryTurnover','RptChannelDailyPerformance','RptLaneMarks')
              and data_type = 'boolean'
            """));

    /// <summary>Host ghi `TenantId` trống: chạy lại cùng ô phải đụng UNIQUE, không sinh dòng thứ hai.</summary>
    [Fact]
    public async Task Bon_UNIQUE_chan_trung_ca_khi_TenantId_trong()
    {
        var kho = Guid.NewGuid();
        var sku = "SKU-" + Guid.NewGuid().ToString("N");
        var kenh = "k" + Guid.NewGuid().ToString("N")[..20];

        foreach (var (lenh, ten) in new[]
                 {
                     (TonNgay(kho: kho, sku: sku), "UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku"),
                     (VongQuay(kho: kho, sku: sku), "UX_RptInventoryTurnover_TenantId_Ky_Kho_Sku"),
                     (Kenh(kenh: kenh), "UX_RptChannelDailyPerformance_TenantId_Ngay_Kenh_Shop")
                 })
        {
            await ChayAsync(fixture.DataSource, lenh);
            var loi = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(fixture.DataSource, lenh));
            Assert.Equal((PostgresErrorCodes.UniqueViolation, ten), (loi.SqlState, loi.ConstraintName));
        }

        await ChayAsync(fixture.DataSource, "delete from \"RptLaneMarks\" where \"TenantId\" is null");
        await ChayAsync(fixture.DataSource, Moc(2));
        var trungMoc = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(fixture.DataSource, Moc(2)));
        Assert.Equal("UX_RptLaneMarks_TenantId_Projection", trungMoc.ConstraintName);
    }

    /// <summary>TC-39 (iii).</summary>
    [Theory]
    [InlineData("RptInventoryDailySnapshots")]
    [InlineData("RptInventoryTurnover")]
    [InlineData("RptChannelDailyPerformance")]
    public async Task TC39_iii_CostMissing_NOT_NULL_khong_DEFAULT__TenantId_trong_duoc(string bang)
    {
        Assert.Equal("NO|-", await MotAsync(
            "select is_nullable || '|' || coalesce(column_default, '-') from information_schema.columns "
            + $"where table_name = '{bang}' and column_name = 'CostMissing'"));
        Assert.Equal("YES", await MotAsync(
            $"select is_nullable from information_schema.columns where table_name = '{bang}' and column_name = 'TenantId'"));
    }

    [Theory]
    [InlineData("IX_InvStockLedger_TenantId_CreationTime", "InvStockLedger", "\"TenantId\", \"CreationTime\"")]
    [InlineData("IX_InvStockLedger_TenantId_OccurredAt", "InvStockLedger", "\"TenantId\", \"OccurredAtUtc\"")]
    [InlineData("IX_OrdOrders_TenantId_CreationTime", "OrdOrders", "\"TenantId\", \"CreationTime\"")]
    [InlineData("IX_OrdStatusHistory_TenantId_CreationTime", "OrdStatusHistory", "\"TenantId\", \"CreationTime\"")]
    [InlineData("IX_RptInventoryDailySnapshots_TenantId_Kho_Sku_Ngay", "RptInventoryDailySnapshots",
        "\"TenantId\", \"WarehouseId\", \"Sku\", \"BusinessDate\"")]
    [InlineData("IX_RptInventoryTurnover_TenantId_CuoiKy_PhanLoai", "RptInventoryTurnover",
        "\"TenantId\", \"PeriodEnd\", \"MovementClass\"")]
    [InlineData("IX_RptChannelDailyPerformance_TenantId_Kenh_Ngay", "RptChannelDailyPerformance",
        "\"TenantId\", \"ChannelCode\", \"BusinessDate\"")]
    public async Task Index_dich_danh_dung_bang_dung_cot(string ten, string bang, string cot)
        => Assert.Equal($"CREATE INDEX \"{ten}\" ON public.\"{bang}\" USING btree ({cot})", await MotAsync(
            $"select indexdef from pg_indexes where schemaname = 'public' and indexname = '{ten}'"));

    /// <summary>
    /// Khoá nghiệp vụ đúng cột, đúng thứ tự: thiếu `PeriodStart` thì tuần và tháng cùng ngày cuối đè nhau (`D-723`).
    /// </summary>
    [Theory]
    [InlineData("UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku", "RptInventoryDailySnapshots",
        "\"TenantId\", \"BusinessDate\", \"WarehouseId\", \"Sku\"")]
    [InlineData("UX_RptInventoryTurnover_TenantId_Ky_Kho_Sku", "RptInventoryTurnover",
        "\"TenantId\", \"PeriodStart\", \"PeriodEnd\", \"WarehouseId\", \"Sku\"")]
    [InlineData("UX_RptChannelDailyPerformance_TenantId_Ngay_Kenh_Shop", "RptChannelDailyPerformance",
        "\"TenantId\", \"BusinessDate\", \"ChannelCode\", \"ChannelShopId\"")]
    [InlineData("UX_RptLaneMarks_TenantId_Projection", "RptLaneMarks", "\"TenantId\", \"Projection\"")]
    public async Task UNIQUE_dich_danh_dung_bang_dung_cot(string ten, string bang, string cot)
        => Assert.Equal($"CREATE UNIQUE INDEX \"{ten}\" ON public.\"{bang}\" USING btree ({cot}) NULLS NOT DISTINCT", await MotAsync(
            $"select indexdef from pg_indexes where schemaname = 'public' and indexname = '{ten}'"));

    /// <summary>`REP-003-arch` §7.2 điểm 2: không dựng index (TenantId, BusinessDate) thừa cho bảng ~50.000 dòng/ngày.</summary>
    [Fact]
    public async Task Bang_ton_ngay_chi_co_PK_UNIQUE_va_mot_index_lich_su()
        => Assert.Equal("3", await MotAsync(
            "select count(*)::text from pg_indexes where schemaname = 'public' and tablename = 'RptInventoryDailySnapshots'"));

    // ── Lệnh chèn ───────────────────────────────────────────────────────────────────────────────────────

    private static int _so;

    /// <summary>Lượt `Succeeded` nên không đụng unique "một lượt đang chạy".</summary>
    private static string Luot(int phepChieu) => $"""
        insert into "RepRunLogs"
            ("Id","JobName","Projection","Status","FromDate","ToDate","WindowsTotal","WindowsDone","RowsWritten","Reason",
             "IdempotencyKey","CreationTime")
        values (gen_random_uuid(), 'Rebuild', {phepChieu}, 2, date '2026-12-01', date '2026-12-01', 1, 1, 0, 'Lượt kiểm ràng buộc',
                gen_random_uuid()::text, now())
        """;

    private static string Lech(int phepChieu, int loai) => $"""
        insert into "RepConsistencyChecks"
            ("Id","FactDate","Projection","MismatchKind","FactKey","AutoCorrected","DetectedAtUtc","CreationTime")
        values (gen_random_uuid(), date '2026-12-01', {phepChieu}, {loai}, gen_random_uuid()::text, false, now(), now())
        """;

    private static string TonNgay(
        bool thieu = false, string giaTri = "0", string onHand = "0", string reserved = "0", string available = "0",
        Guid? kho = null, string? sku = null) => $"""
        insert into "RptInventoryDailySnapshots"
            ("Id","BusinessDate","WarehouseId","Sku","OpeningQty","ReceiptQty","SaleQty","ReturnQty","AdjustmentDelta",
             "TransferInQty","TransferOutQty","ClosingOnHand","ClosingReserved","ClosingAvailable","InventoryValueAmount",
             "Currency","CostMissing","LastAggregatedAtUtc","RunId")
        values (gen_random_uuid(), date '2026-12-01', '{kho ?? Guid.NewGuid()}', '{sku ?? "S" + Interlocked.Increment(ref _so)}',
                0, 0, 0, 0, 0, 0, 0, {onHand}, {reserved}, {available}, {giaTri},
                'VND', {(thieu ? "true" : "false")}, now(), gen_random_uuid())
        """;

    private static string VongQuay(
        bool thieu = false, string cogs = "1", string dau = "1", string cuoi = "1", string ratio = "null", int lop = 4,
        Guid? kho = null, string? sku = null, string ngayTon = "null") => $"""
        insert into "RptInventoryTurnover"
            ("Id","PeriodStart","PeriodEnd","WarehouseId","Sku","OpeningQty","ClosingQty","AverageQty","CogsAmount",
             "OpeningValueAmount","ClosingValueAmount","TurnoverRatio","DaysOfInventory","MovementClass","CoveredDays",
             "CostMissing","Currency","RunId")
        values (gen_random_uuid(), date '2026-12-01', date '2026-12-07', '{kho ?? Guid.NewGuid()}',
                '{sku ?? "S" + Interlocked.Increment(ref _so)}', 0, 0, 0, {cogs}, {dau}, {cuoi}, {ratio}, {ngayTon}, {lop}, 7,
                {(thieu ? "true" : "false")}, 'VND', gen_random_uuid())
        """;

    private static string Kenh(
        bool thieu = false, string gm1 = "1", string gm2 = "1", bool cho = true, string phiThuc = "null", string? kenh = null) => $"""
        insert into "RptChannelDailyPerformance"
            ("Id","BusinessDate","ChannelCode","GrossOrders","CancelledOrders","ReturnedOrders","UnitsSold","RevenueOrderCount",
             "GrossRevenueAmount","DiscountAmount","TaxAmount","ShippingCollectedAmount","ChannelFeeActualAmount","NetRevenueAmount",
             "RefundAmount","GrossMargin1Amount","GrossMargin2Amount","ShippingFeeMissingCount","ChannelFeeMissingCount","CostMissing",
             "SettlementPending","CodUnreconciled","UnclassifiedTaxSkuCount","Currency","RunId","LastAggregatedAtUtc")
        values (gen_random_uuid(), date '2026-12-01', '{kenh ?? "k" + Interlocked.Increment(ref _so)}', 0, 0, 0, 0, 0,
                0, 0, 0, 0, {phiThuc}, 0, 0, {gm1}, {gm2}, 0, 0, {(thieu ? "true" : "false")},
                {(cho ? "true" : "false")}, false, 0, 'VND', gen_random_uuid(), now())
        """;

    private static string Moc(int phepChieu, string tenant = "null") => $"""
        insert into "RptLaneMarks" ("Id","TenantId","Projection","CreationTime")
        values (gen_random_uuid(), {tenant}, {phepChieu}, now())
        """;

    private static async Task ChayAsync(NpgsqlDataSource ds, string sql)
    {
        await using var cmd = ds.CreateCommand(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<string?> MotAsync(string sql)
    {
        await using var cmd = fixture.DataSource.CreateCommand(sql);
        return (string?)await cmd.ExecuteScalarAsync();
    }

    private static async Task KiemViPhamAsync(NpgsqlDataSource ds, string sql, string rangBuoc)
    {
        var loi = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(ds, sql));

        Assert.Equal(PostgresErrorCodes.CheckViolation, loi.SqlState);
        Assert.StartsWith(rangBuoc, loi.ConstraintName);
    }
}

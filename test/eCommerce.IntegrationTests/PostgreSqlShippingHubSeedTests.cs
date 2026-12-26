using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` (`W20-2c`, phiên `N237`) — **seed hãng `ghn` qua `eCommerce.DbMigrator` THẬT** trên PostgreSQL 17 (container `wp53_*`):
/// `ShippingCarrierDataSeedContributor` có được đăng ký trong đồ thị module của DbMigrator không, **migration thật** (không phải `schema.sql`)
/// có tạo đúng 10 bảng + 36 index đích danh không (khoá `schema.sql` không trôi khỏi migration), seed idempotent, **tắt sẵn** (fail-closed E1,
/// đường lùi (1) của `SHP-001-arch` §4.1).
///
/// 📌 `EnableLiveCalls = false` của §4.1 (1) là cờ của `ShippingHubOptions` (lát `W20-2e`) — hôm nay **chưa có** options/khoá cấu hình nào
/// (`grep ShippingHub src/**/appsettings*.json` = 0) nên chưa kiểm được ở lát này; ca <see cref="Seed_ghn_khong_co_token_hay_khoa_cau_hinh_trong_DB__BR015"/> khoá phần "token KHÔNG lưu DB" (BR-015).
/// </summary>
[Collection("wp53")]
public class PostgreSqlShippingHubSeedTests(Wp53MoiTruongFixture env)
{
    private async Task<List<(Guid Id, string? Tenant, string Code, string Ten, bool Bat, int Mo, string Cfg, string Xmin)>> CarriersAsync(string db)
    {
        await using var ketNoi = new NpgsqlConnection(env.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(
            """select "Id","TenantId"::text,"ProviderCode","DisplayName","IsEnabled","AddressModel","ConfigKey",xmin::text from "ShpCarriers" order by "ProviderCode" """, ketNoi);
        await using var doc = await lenh.ExecuteReaderAsync();
        var ra = new List<(Guid, string?, string, string, bool, int, string, string)>();
        while (await doc.ReadAsync())
        {
            ra.Add((doc.GetGuid(0), doc.IsDBNull(1) ? null : doc.GetString(1), doc.GetString(2), doc.GetString(3), doc.GetBoolean(4), doc.GetInt32(5),
                doc.GetString(6), doc.GetString(7)));
        }

        return ra;
    }

    private async Task<List<string>> DanhSachAsync(string db, string sql)
    {
        await using var ketNoi = new NpgsqlConnection(env.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(sql, ketNoi);
        var ds = new List<string>();
        await using var doc = await lenh.ExecuteReaderAsync();
        while (await doc.ReadAsync())
            ds.Add(doc.GetString(0));
        return ds;
    }

    [Fact]
    public async Task TC_Seed_that_DbMigrator_seed_dung_1_hang_ghn_TAT_SAN_host_TwoLevel_ConfigKey_ghn__chay_lai_van_1_khong_UPDATE()
    {
        var db = await env.TaoDbMoiAsync();

        var lan1 = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(lan1.MaThoat == 0, $"DbMigrator exit {lan1.MaThoat}:\n{lan1.Stderr}");
        var r1 = Assert.Single(await CarriersAsync(db));
        Assert.Equal("ghn", r1.Code);
        Assert.False(r1.Bat, "seed hãng PHẢI tắt sẵn (IsEnabled = false, fail-closed E1) — bật là việc của người vận hành.");
        Assert.Null(r1.Tenant);                 // host (TenantId = NULL)
        Assert.Equal(0, r1.Mo);                 // AddressModel.TwoLevel = 0 (ADR-06)
        Assert.Equal("ghn", r1.Cfg);            // ConfigKey = "ghn" (BR-015: chỉ khoá tra options, token KHÔNG ở DB)
        Assert.False(string.IsNullOrWhiteSpace(r1.Ten));

        var lan2 = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(lan2.MaThoat == 0, $"DbMigrator exit {lan2.MaThoat}:\n{lan2.Stderr}");
        var r2 = Assert.Single(await CarriersAsync(db));
        Assert.Equal((r1.Id, r1.Xmin), (r2.Id, r2.Xmin)); // 0 chèn thêm, 0 UPDATE
    }

    /// <summary>Migration THẬT (DbMigrator) tạo đúng 10 bảng + 36 index đích danh (+ 2 trigger append-only của `ShpShipmentEvents`) — khoá `schema.sql` (sinh từ migration) không trôi khỏi migration thật.</summary>
    [Fact]
    public async Task TC_M8_that_migration_DbMigrator_tao_10_bang_va_dung_36_index_dich_danh()
    {
        var db = await env.TaoDbMoiAsync();
        var kq = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");

        // So theo thứ tự Ordinal (DB có thể dùng collation khác: `ShpCarrierStatusMappings` đứng TRƯỚC `ShpCarriers` ở thứ tự byte, SAU ở en_US).
        Assert.Equal(
            new[]
            {
                "ShpCarrierStatusMappings", "ShpCarriers", "ShpCodAdjustments", "ShpCodRecords", "ShpDiscrepancies", "ShpShipmentCreateAttempts", "ShpShipmentEvents", "ShpShipments",
                "ShpShippingRates", "ShpShippingServices",
            },
            (await DanhSachAsync(db, """select table_name from information_schema.tables where table_schema = 'public' and table_name like 'Shp%'"""))
                .OrderBy(x => x, StringComparer.Ordinal));

        var unique = await DanhSachAsync(db, """
            select i.relname from pg_index x join pg_class i on i.oid = x.indexrelid join pg_class t on t.oid = x.indrelid
            where t.relname like 'Shp%' and x.indisunique and not x.indisprimary and x.indnullsnotdistinct order by i.relname
            """);
        Assert.Equal(PostgreSqlShippingHubSchemaTests.TamUniqueNnd.OrderBy(x => x, StringComparer.Ordinal), unique.OrderBy(x => x, StringComparer.Ordinal));

        var thuong = await DanhSachAsync(db, """
            select i.relname from pg_index x join pg_class i on i.oid = x.indexrelid join pg_class t on t.oid = x.indrelid
            where t.relname like 'Shp%' and not x.indisunique and not x.indisprimary order by i.relname
            """);
        Assert.Equal(
            PostgreSqlShippingHubSchemaTests.SauIndexThuong.Concat(PostgreSqlShippingHubSchemaTests.BonIndexFk).OrderBy(x => x, StringComparer.Ordinal),
            thuong.OrderBy(x => x, StringComparer.Ordinal));

        // SHP-002 (W21-2b): 2 trigger append-only của `ShpShipmentEvents` do SQL thô trong migration THẬT (không phải `schema.sql`) — một hàm, hai trigger.
        var trigger = await DanhSachAsync(db, """
            select tg.tgname from pg_trigger tg join pg_class t on t.oid = tg.tgrelid
            where t.relname = 'ShpShipmentEvents' and not tg.tgisinternal order by tg.tgname
            """);
        Assert.Equal(new[] { "TR_ShpShipmentEvents_AppendOnly", "TR_ShpShipmentEvents_NoTruncate" }, trigger.OrderBy(x => x, StringComparer.Ordinal));
    }

    /// <summary>
    /// W21-2d0 (D-544 Q4/Q5 + D-545 Q13): migration THẬT (DbMigrator) tạo ĐÚNG 3 CHECK trên `ShpDiscrepancies` + dòng lịch sử `Added_ShippingHub_DiscrepancyChecks` — khoá `schema.sql` (nguồn của
    /// `PostgreSqlShippingHubShp002SchemaTests`, nơi kiểm hành vi chặn `23514`) không trôi khỏi migration thật.
    /// </summary>
    [Fact]
    public async Task W212d0_that_migration_DbMigrator_tao_dung_3_CHECK_ShpDiscrepancies_va_dong_lich_su()
    {
        var db = await env.TaoDbMoiAsync();
        var kq = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");

        var check = await DanhSachAsync(db, """
            select c.conname from pg_constraint c join pg_class t on t.oid = c.conrelid
            where c.contype = 'c' and t.relname = 'ShpDiscrepancies' order by c.conname
            """);
        Assert.Equal(
            new[] { "CK_ShpDiscrepancies_ActualAmount_Currency", "CK_ShpDiscrepancies_ActualCurrency", "CK_ShpDiscrepancies_ActualStatus" },
            check.OrderBy(x => x, StringComparer.Ordinal));

        Assert.Single(await DanhSachAsync(db, """select "MigrationId" from "__EFMigrationsHistory" where "MigrationId" like '%\_Added\_ShippingHub\_DiscrepancyChecks'"""));
    }

    /// <summary>BR-015: bảng hãng KHÔNG có cột chứa bí mật (token/secret/password/key) — chỉ `ConfigKey` (tên khoá tra options).</summary>
    [Fact]
    public async Task Seed_ghn_khong_co_token_hay_khoa_cau_hinh_trong_DB__BR015()
    {
        var db = await env.TaoDbMoiAsync();
        var kq = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");

        var cot = await DanhSachAsync(db, """select column_name from information_schema.columns where table_schema = 'public' and table_name = 'ShpCarriers' order by column_name""");

        Assert.Equal(new[] { "AddressModel", "ConfigKey", "DisplayName", "Id", "IsEnabled", "ProviderCode", "TenantId" }, cot);
        Assert.DoesNotContain(cot, c => c.Contains("token", StringComparison.OrdinalIgnoreCase)
            || c.Contains("secret", StringComparison.OrdinalIgnoreCase) || c.Contains("password", StringComparison.OrdinalIgnoreCase));
    }
}

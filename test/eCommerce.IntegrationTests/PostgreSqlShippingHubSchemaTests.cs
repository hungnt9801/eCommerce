using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` (`W20-2c`, phiên `N237`) + `SHP-002` (`W21-2b`, phiên `N249`) — hàng rào DB của **8 bảng `Shp*`**, chỉ chứng minh được trên **PostgreSQL 17 thật**
/// (schema áp từ `Assets/schema.sql`, **sinh lại từ chính migration** `20261213021124_Added_ShippingHub_CarriersAndShipments` + `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies`).
///
/// 📌 Phủ (`SHP-001-arch` §4 + `SHP-002-arch` §4 / M8): đúng **12 unique `NULLS NOT DISTINCT`** + **10 index thường** + **4 index FK** EF tự sinh (tên đích danh,
/// ≤ 63 ký tự), predicate partial (`WHERE`), `StatusSource int NOT NULL` (G2), 2 CHECK nêu trong DoD lát
/// (`CK_ShpShipments_PhiKhiCoTrangThaiHang` G3, `CK_ShpShipmentCreateAttempts_Created_TrackingCode` G6) và hành vi **thật** của chúng
/// (`23514`), BR-004 với `StatusSource = Command (4)` (`23514`), unique NND khi `TenantId = NULL` (`23505`), FK `Restrict` (`23503`).
/// Mọi lệnh **tham số**; dùng container Testcontainers riêng của fixture — KHÔNG đụng DB `ecommerce` dev.
/// 📌 Danh sách tên đối chiếu **bằng chuỗi gõ lại** (không lấy từ `ShippingHubConsts`) để một lần gõ sai ở hằng không tự "khớp" với migration.
/// </summary>
[Collection("postgres")]
public class PostgreSqlShippingHubSchemaTests
{
    private const string MigrationId = "20261213021124_Added_ShippingHub_CarriersAndShipments";
    private const string MigrationShp002Id = "20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies";
    private const string MigrationDiscrepancyChecksId = "20261214091433_Added_ShippingHub_DiscrepancyChecks";   // W21-2d0
    private const string MigrationCodId = "20261222161346_Added_ShippingHub_Cod";   // SHP-003 W28-2a

    internal static readonly string[] TamUniqueNnd =
    {
        "UX_ShpCarriers_TenantId_ProviderCode",
        "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo",
        "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created",
        "UX_ShpShipments_TenantId_OrderId_Generation",
        "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode",
        "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode",
        "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective",
        "UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective",
        // SHP-002 (W21-2b)
        "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId",
        "UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom",
        "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId",
        "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open",
        // SHP-003 (W28-2a)
        "UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo",
        "UX_ShpCodAdjustments_TenantId_IdempotencyKey",
        "UX_ShpCodAdjustments_TenantId_ShipmentId_Open",
        "UX_ShpCodRecords_TenantId_ShipmentId",
    };

    internal static readonly string[] SauIndexThuong =
    {
        "IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode",
        "IX_ShpShipments_TenantId_OrderId",
        "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending",
        "IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc",
        "IX_ShpShipments_TenantId_Status_SlaDueAtUtc",
        "IX_ShpShipments_TenantId_Status_SubmitAttemptCount",
        // SHP-002 (W21-2b)
        "IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc",
        "IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt",
        "IX_ShpShipmentEvents_PayloadHash",
        "IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc",
        // SHP-003 (W28-2a)
        "IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc",
        "IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc",
        "IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched",
        "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered",
        // Mốc giao cho báo cáo (WP-32 W32-2, D-567)
        "IX_ShpShipments_TenantId_ConfirmedAt_Delivered",
        "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered",
    };

    internal static readonly string[] BonIndexFk =
    {
        "IX_ShpShipmentCreateAttempts_ShipmentId",
        "IX_ShpShippingRates_ShippingServiceId",
        "IX_ShpShippingServices_CarrierId",
        "IX_ShpDiscrepancies_ShipmentId",
    };

    private readonly PostgreSqlSchemaFixture _fixture;

    public PostgreSqlShippingHubSchemaTests(PostgreSqlSchemaFixture fixture)
    {
        _fixture = fixture;
    }

    // ── tiện ích ─────────────────────────────────────────────────────────────

    private async Task<long> DemAsync(string sql, params object?[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t!);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<List<string>> DanhSachAsync(string sql, params object?[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t!);
        var ds = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            ds.Add(r.GetString(0));
        return ds;
    }

    private async Task<string> SqlStateKhiChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
        return ex.SqlState;
    }

    private async Task ChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private const string ChenCarrier = """
        insert into "ShpCarriers" ("Id","TenantId","ProviderCode","DisplayName","IsEnabled","AddressModel","ConfigKey")
        values (@id, @tenant, @code, 'Hang thu', false, 0, 'k')
        """;

    /// <summary>`Status`/`StatusSource`/`ShippingFee`/`Currency`/`Confirmed`/`Tracking` đổi được để thử từng CHECK; các cột còn lại hợp lệ.</summary>
    private const string ChenShipment = """
        insert into "ShpShipments"
          ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource",
           "ConfirmedAtUtc","ReconcileAttemptCount","CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc")
        values (@id,@tenant,@order,@gen,@prov,@client,@track,@status,@src,@confirmed,0,0,'VND',@fee,@feecur,0,now())
        """;

    private static (string, object?)[] Shipment(Guid id, Guid? tenant, Guid order, int gen, string prov, string client, string? track,
        int status, int src, DateTime? confirmed = null, decimal? fee = 15000m, string? feeCur = "VND")
        => new (string, object?)[]
        {
            ("id", id), ("tenant", tenant), ("order", order), ("gen", gen), ("prov", prov), ("client", client), ("track", track),
            ("status", status), ("src", src), ("confirmed", confirmed), ("fee", fee), ("feecur", feeCur),
        };

    /// <summary>Dòng hợp lệ mặc định: `Draft` (10) do lệnh (4), chưa có phí/mã hãng — thoả mọi CHECK (G3: 10 được miễn phí).</summary>
    private async Task<Guid> ChenShipmentDraftAsync(Guid? tenant = null, string? prov = null)
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenShipment, Shipment(id, tenant, Guid.NewGuid(), 1, prov ?? "ghn", "C-" + id.ToString("N"), null, 10, 4, fee: null, feeCur: null));
        return id;
    }

    private const string ChenAttempt = """
        insert into "ShpShipmentCreateAttempts"
          ("Id","TenantId","ShipmentId","AttemptNo","ClientOrderCode","Result","ProviderTrackingCode","RequestPayloadHash","DurationMs","OccurredAtUtc")
        values (@id,@tenant,@ship,@no,'C-x',@result,@track,@hash,5,now())
        """;

    private static readonly string Hash = new('a', 64);

    private static (string, object?)[] Attempt(Guid ship, Guid? tenant, int no, int result, string? track, string? hash = null)
        => new (string, object?)[]
        {
            ("id", Guid.NewGuid()), ("tenant", tenant), ("ship", ship), ("no", no), ("result", result), ("track", track), ("hash", hash ?? Hash),
        };

    // ── migration + tên index (M8) ───────────────────────────────────────────

    [Fact]
    public async Task TC_M8_Migration_Added_ShippingHub_da_co_trong_lich_su_va_co_dung_10_bang()
    {
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" = $1""", MigrationId));
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" = $1""", MigrationShp002Id));
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" = $1""", MigrationDiscrepancyChecksId));   // W21-2d0
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" = $1""", MigrationCodId));   // W28-2a

        var bang = await DanhSachAsync("""
            select table_name from information_schema.tables
            where table_schema = 'public' and table_name like 'Shp%'
            """);
        // So theo thứ tự Ordinal (thứ tự DB phụ thuộc collation: `ShpCarrierStatusMappings` đứng TRƯỚC `ShpCarriers` ở thứ tự byte).
        Assert.Equal(new[]
        {
            "ShpCarrierStatusMappings", "ShpCarriers", "ShpCodAdjustments", "ShpCodRecords", "ShpDiscrepancies", "ShpShipmentCreateAttempts", "ShpShipmentEvents", "ShpShipments",
            "ShpShippingRates", "ShpShippingServices",
        }, bang.OrderBy(x => x, StringComparer.Ordinal));
    }

    /// <summary>Bất biến M8: ngoài 10 khoá chính, `Shp*` có ĐÚNG 16 + 16 + 4 = 36 index, tên đích danh — thừa/thiếu/đổi tên đều đỏ.</summary>
    [Fact]
    public async Task TC_M8_Co_dung_36_index_16_unique_NND_16_thuong_4_FK_ten_dich_danh()
    {
        var unique = await DanhSachAsync("""
            select i.relname from pg_index x join pg_class i on i.oid = x.indexrelid join pg_class t on t.oid = x.indrelid
            where t.relname like 'Shp%' and x.indisunique and not x.indisprimary order by i.relname
            """);
        Assert.Equal(TamUniqueNnd.OrderBy(x => x, StringComparer.Ordinal), unique.OrderBy(x => x, StringComparer.Ordinal));

        var thuong = await DanhSachAsync("""
            select i.relname from pg_index x join pg_class i on i.oid = x.indexrelid join pg_class t on t.oid = x.indrelid
            where t.relname like 'Shp%' and not x.indisunique and not x.indisprimary order by i.relname
            """);
        var mong = SauIndexThuong.Concat(BonIndexFk).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(mong, thuong.OrderBy(x => x, StringComparer.Ordinal));

        // Mọi tên ≤ 63 ký tự (PostgreSQL cắt im lặng ở 63 ⇒ tên dài hơn sẽ KHÔNG khớp danh sách trên, nhưng khoá thêm cho rõ nguyên nhân).
        Assert.All(unique.Concat(thuong), t => Assert.True(t.Length <= 63, $"{t} dài {t.Length} > 63"));
    }

    /// <summary>`NULLS NOT DISTINCT`: cả 16 unique đều `indnullsnotdistinct = true` — kể cả hai bản partial (EF sinh được cả hai).</summary>
    [Theory]
    [InlineData("UX_ShpCarriers_TenantId_ProviderCode")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created")]
    [InlineData("UX_ShpShipments_TenantId_OrderId_Generation")]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode")]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode")]
    [InlineData("UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective")]
    [InlineData("UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective")]
    [InlineData("UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId")]
    [InlineData("UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open")]
    [InlineData("UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo")]
    [InlineData("UX_ShpCodAdjustments_TenantId_IdempotencyKey")]
    [InlineData("UX_ShpCodAdjustments_TenantId_ShipmentId_Open")]
    [InlineData("UX_ShpCodRecords_TenantId_ShipmentId")]
    public async Task TC_M8_Unique_Shp_co_dung_NULLS_NOT_DISTINCT(string ten)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(
            """select x.indnullsnotdistinct from pg_index x join pg_class i on i.oid = x.indexrelid where i.relname = $1""");
        cmd.Parameters.AddWithValue(ten);
        var v = await cmd.ExecuteScalarAsync();

        Assert.NotNull(v); // điểm đo có tồn tại
        Assert.True((bool)v!, $"{ten} thiếu NULLS NOT DISTINCT ⇒ TenantId NULL (host) lọt trùng im lặng.");
    }

    /// <summary>Predicate partial đích danh (sai predicate = sai nghĩa nghiệp vụ: tracking `NULL` của mọi vận đơn chưa `Created`; chỉ MỘT attempt `Created`).</summary>
    [Theory]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode", "\"ProviderTrackingCode\" IS NOT NULL")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created", "\"Result\" = 0")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending", "\"PendingConfirmStatus\" IS NOT NULL")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open", "\"ResolvedAtUtc\" IS NULL")]
    public async Task TC_M8_Index_partial_co_dung_predicate(string ten, string predicate)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(
            """select pg_get_expr(x.indpred, x.indrelid) from pg_index x join pg_class i on i.oid = x.indexrelid where i.relname = $1""");
        cmd.Parameters.AddWithValue(ten);
        var v = await cmd.ExecuteScalarAsync();

        Assert.NotNull(v);
        Assert.NotEqual(DBNull.Value, v);
        // pg_get_expr chuẩn hoá (thêm ngoặc/ép kiểu) ⇒ so theo cột + vế phải, bỏ ngoặc ngoài.
        var thuc = ((string)v!).Replace("(", "").Replace(")", "");
        Assert.Equal(predicate.Replace("(", "").Replace(")", ""), thuc);
    }

    /// <summary>Hai index CÙNG tập cột `(TenantId, ProviderCode, LastReconciledAtUtc)` — một thường (không predicate), một partial — phải CÙNG tồn tại (bài học N236: `HasIndex` không tên gộp mất một).</summary>
    [Fact]
    public async Task TC_M8_Hai_index_LastReconciled_cung_cot__mot_thuong_khong_predicate_mot_partial()
    {
        var co = await DemAsync("""
            select count(*) from pg_index x join pg_class i on i.oid = x.indexrelid
            where i.relname = 'IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc' and x.indpred is null and not x.indisunique
            """);
        var partial = await DemAsync("""
            select count(*) from pg_index x join pg_class i on i.oid = x.indexrelid
            where i.relname = 'IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending' and x.indpred is not null and not x.indisunique
            """);
        Assert.Equal(1, co);
        Assert.Equal(1, partial);
    }

    // ── G2: StatusSource NOT NULL ────────────────────────────────────────────

    [Fact]
    public async Task G2_StatusSource_la_integer_NOT_NULL_khong_default()
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            select data_type, is_nullable, column_default from information_schema.columns
            where table_schema = 'public' and table_name = 'ShpShipments' and column_name = 'StatusSource'
            """);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync(), "điểm đo: cột StatusSource phải tồn tại");
        Assert.Equal("integer", r.GetString(0));
        Assert.Equal("NO", r.GetString(1));
        Assert.True(r.IsDBNull(2), "StatusSource không được có DEFAULT (cấm mặc định im lặng — D-516 (2))");
    }

    [Fact]
    public async Task G2_Chen_StatusSource_NULL_bi_chan_23502()
    {
        var sql = ChenShipment.Replace("@src", "null");
        var ps = Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, "ghn", "C-nn", null, 10, 4, fee: null, feeCur: null)
            .Where(p => p.Item1 != "src").Select(p => (p.Item1, p.Item2)).ToArray();
        Assert.Equal("23502", await SqlStateKhiChayAsync(sql, ps));
    }

    // ── CHECK đích danh tồn tại ──────────────────────────────────────────────

    [Theory]
    [InlineData("CK_ShpShipments_PhiKhiCoTrangThaiHang")]
    [InlineData("CK_ShpShipments_BR004")]
    [InlineData("CK_ShpShipments_Created_TrackingCode")]
    [InlineData("CK_ShpShipments_Generation")]
    [InlineData("CK_ShpShipments_TienKhongAm")]
    [InlineData("CK_ShpShipments_CodCurrency")]
    [InlineData("CK_ShpShipments_ShippingFeeCurrency")]
    [InlineData("CK_ShpShipments_ClientOrderCode")]
    [InlineData("CK_ShpShipmentCreateAttempts_Created_TrackingCode")]
    [InlineData("CK_ShpShipmentCreateAttempts_AttemptNo")]
    [InlineData("CK_ShpShipmentCreateAttempts_PayloadHash")]
    [InlineData("CK_ShpShipmentEvents_PayloadHash")]
    [InlineData("CK_ShpDiscrepancies_ActualStatus")]
    [InlineData("CK_ShpDiscrepancies_ActualCurrency")]
    [InlineData("CK_ShpDiscrepancies_ActualAmount_Currency")]
    [InlineData("CK_ShpCodAdjustments_TienKhongAm")]
    [InlineData("CK_ShpCodAdjustments_Currency")]
    [InlineData("CK_ShpCodAdjustments_OtpSentAt")]
    [InlineData("CK_ShpCodAdjustments_OtpRequiresOtp")]
    [InlineData("CK_ShpCodAdjustments_Reason")]
    [InlineData("CK_ShpCodAdjustments_ConfirmedAt")]
    [InlineData("CK_ShpCodRecords_AmountKhongAm")]
    [InlineData("CK_ShpCodRecords_CollectedAt")]
    [InlineData("CK_ShpCodRecords_ReconPair")]
    [InlineData("CK_ShpCodRecords_ReconLine")]
    [InlineData("CK_ShpShipments_ProviderDeliveredAt")]
    public async Task G3_G6_CHECK_dich_danh_ton_tai(string ten)
        => Assert.Equal(1, await DemAsync("""select count(*) from pg_constraint where contype = 'c' and conname = $1""", ten));

    // ── hành vi thật của CHECK ───────────────────────────────────────────────

    /// <summary>G3: trạng thái do hãng xác nhận (0–8) BẮT BUỘC có phí + tiền tệ; 9/10/11/12 được miễn.</summary>
    [Theory]
    [InlineData(1, false, "VND")]   // PickedUp thiếu phí
    [InlineData(2, true, null)]     // InTransit thiếu tiền tệ phí
    [InlineData(0, false, null)]    // Created thiếu cả hai (chặn thêm bởi CK Created_TrackingCode nếu có mã; ở đây có mã ⇒ riêng CK phí)
    public async Task G3_CK_PhiKhiCoTrangThaiHang_chan_trang_thai_hang_thieu_phi_23514(int status, bool coPhi, string? tienTe)
    {
        var id = Guid.NewGuid();
        var loi = await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-" + id.ToString("N"), "T-" + id.ToString("N"), status, 0, fee: coPhi ? 15000m : null, feeCur: tienTe));
        Assert.Equal("23514", loi);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    public async Task G3_CK_PhiKhiCoTrangThaiHang_mien_Cancelled_Draft_Submitting_SubmitFailed(int status)
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenShipment, Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-" + id.ToString("N"), null, status, 4, fee: null, feeCur: null));
    }

    [Fact]
    public async Task G3_CK_PhiKhiCoTrangThaiHang_trang_thai_hang_du_phi_va_ma_thi_hop_le()
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenShipment, Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-" + id.ToString("N"), "T-" + id.ToString("N"), 0, 0));
    }

    /// <summary>BR-004 (shp-002): `Delivered`/`Returned` chỉ khi có `ConfirmedAtUtc` VÀ `StatusSource = Reconciliation (1)`; `Command (4)` KHÔNG vào được (D-516 (2)).</summary>
    [Theory]
    [InlineData(7, 4)]   // Delivered bởi Command
    [InlineData(8, 4)]   // Returned bởi Command
    [InlineData(7, 0)]   // Delivered bởi Webhook
    [InlineData(8, 2)]   // Returned bởi Manual
    public async Task BR004_CK_chan_Delivered_Returned_khong_phai_nguon_Reconciliation_23514(int status, int src)
    {
        var id = Guid.NewGuid();
        var loi = await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-" + id.ToString("N"), "T-" + id.ToString("N"), status, src, confirmed: DateTime.UtcNow));
        Assert.Equal("23514", loi);
    }

    [Fact]
    public async Task BR004_CK_Delivered_thieu_ConfirmedAtUtc_bi_chan_nhung_du_Reconciliation_va_ConfirmedAtUtc_thi_qua()
    {
        var a = Guid.NewGuid();
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(a, null, Guid.NewGuid(), 1, "ghn", "C-" + a.ToString("N"), "T-" + a.ToString("N"), 7, 1, confirmed: null)));

        var b = Guid.NewGuid();
        await ChayAsync(ChenShipment,
            Shipment(b, null, Guid.NewGuid(), 1, "ghn", "C-" + b.ToString("N"), "T-" + b.ToString("N"), 7, 1, confirmed: DateTime.UtcNow));
    }

    [Fact]
    public async Task CK_Shipments_Created_thieu_ma_hang_23514_va_Generation_ClientOrderCode_tien_am_tien_te()
    {
        var id = Guid.NewGuid();
        // Created (0) có phí nhưng KHÔNG có mã hãng.
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-1" + id.ToString("N"), null, 0, 0)));
        // Generation 0.
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 0, "ghn", "C-2" + id.ToString("N"), null, 10, 4, fee: null, feeCur: null)));
        // ClientOrderCode rỗng.
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "", null, 10, 4, fee: null, feeCur: null)));
        // Phí âm.
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-3" + id.ToString("N"), null, 10, 4, fee: -1m, feeCur: "VND")));
        // Tiền tệ phí sai định dạng.
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, null, Guid.NewGuid(), 1, "ghn", "C-4" + id.ToString("N"), null, 10, 4, fee: 1m, feeCur: "vnd")));
    }

    /// <summary>G6 (`D-517` (2)): attempt `Created (0)` BẮT BUỘC có mã; attempt khác (kể cả `DuplicateIgnored`/`TransientFailure` nhánh S11) được NULL hoặc có mã.</summary>
    [Fact]
    public async Task G6_CK_Attempt_Created_thieu_ma_hang_23514_attempt_khac_NULL_hoac_co_ma_deu_qua()
    {
        var ship = await ChenShipmentDraftAsync();

        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 1, 0, null)));

        await ChayAsync(ChenAttempt, Attempt(ship, null, 1, 0, "TRK-1"));          // Created có mã
        await ChayAsync(ChenAttempt, Attempt(ship, null, 2, 2, null));             // TransientFailure không mã
        await ChayAsync(ChenAttempt, Attempt(ship, null, 3, 2, "TRK-S11"));        // TransientFailure có mã (S11)
        await ChayAsync(ChenAttempt, Attempt(ship, null, 4, 3, "TRK-1"));          // DuplicateIgnored có mã
        await ChayAsync(ChenAttempt, Attempt(ship, null, 0, 4, null));             // Cancelled ⇒ AttemptNo = 0
    }

    /// <summary>`Cancelled (4)` ⇒ `AttemptNo = 0`; mọi kết cục còn lại ⇒ `AttemptNo ≥ 1`.</summary>
    [Fact]
    public async Task CK_Attempt_AttemptNo_theo_Result__Cancelled_la_0_con_lai_tu_1()
    {
        var ship = await ChenShipmentDraftAsync();

        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 1, 4, null))); // Cancelled mà AttemptNo = 1
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 0, 1, null))); // Rejected mà AttemptNo = 0

        await ChayAsync(ChenAttempt, Attempt(ship, null, 0, 4, null));
        await ChayAsync(ChenAttempt, Attempt(ship, null, 1, 1, null));
    }

    [Fact]
    public async Task CK_Attempt_PayloadHash_phai_la_SHA256_hex_thuong_64_ky_tu_23514()
    {
        var ship = await ChenShipmentDraftAsync();
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 1, 1, null, hash: new string('A', 64))));
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 1, 1, null, hash: new string('z', 64))));
    }

    // ── unique NND khi TenantId NULL (23505) ─────────────────────────────────

    [Fact]
    public async Task UX_ShpCarriers_chan_trung_ProviderCode_ca_khi_TenantId_NULL()
    {
        var code = "c" + Guid.NewGuid().ToString("N")[..8];
        await ChayAsync(ChenCarrier, ("id", Guid.NewGuid()), ("tenant", null), ("code", code));

        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenCarrier, ("id", Guid.NewGuid()), ("tenant", null), ("code", code)));
        // đối chứng: tenant cụ thể cùng mã ⇒ hợp lệ
        await ChayAsync(ChenCarrier, ("id", Guid.NewGuid()), ("tenant", Guid.NewGuid()), ("code", code));
    }

    [Fact]
    public async Task UX_ShpShipments_ClientOrderCode_va_OrderId_Generation_chan_trung_khi_TenantId_NULL()
    {
        var order = Guid.NewGuid();
        var client = "CL-" + Guid.NewGuid().ToString("N");
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), null, order, 1, "ghn", client, null, 10, 4, fee: null, feeCur: null));

        // trùng (NULL, ghn, ClientOrderCode)
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, "ghn", client, null, 10, 4, fee: null, feeCur: null)));
        // trùng (NULL, OrderId, Generation)
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), null, order, 1, "ghn", "CL-" + Guid.NewGuid().ToString("N"), null, 10, 4, fee: null, feeCur: null)));
        // đối chứng: Generation 2 cùng đơn ⇒ hợp lệ (đơn tạo lại vận đơn); hãng khác cùng ClientOrderCode ⇒ hợp lệ
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), null, order, 2, "ghn", "CL-" + Guid.NewGuid().ToString("N"), null, 10, 4, fee: null, feeCur: null));
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, "ghtk", client, null, 10, 4, fee: null, feeCur: null));
    }

    /// <summary>Partial: nhiều vận đơn chưa có mã (NULL) cùng hãng cùng tenant NULL ⇒ hợp lệ; cùng mã khác `NULL` ⇒ `23505`.</summary>
    [Fact]
    public async Task UX_ShpShipments_TrackingCode_partial__nhieu_NULL_hop_le_cung_ma_khac_NULL_23505()
    {
        var prov = "p" + Guid.NewGuid().ToString("N")[..8];
        await ChenShipmentDraftAsync(prov: prov);
        await ChenShipmentDraftAsync(prov: prov); // hai dòng NULL cùng (NULL, prov, NULL) — nếu index KHÔNG partial thì NND chặn ca này

        var trk = "T-" + Guid.NewGuid().ToString("N");
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, prov, "CL-" + Guid.NewGuid().ToString("N"), trk, 0, 0));
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, prov, "CL-" + Guid.NewGuid().ToString("N"), trk, 0, 0)));
    }

    /// <summary>
    /// TC-32 (đợt 2, `N242`) — phía `TenantId` KHÁC NULL: trùng `(Tenant, ProviderCode, ClientOrderCode)` và `(Tenant, OrderId, Generation)` cùng tenant ⇒ `23505`;
    /// cùng mã ở tenant KHÁC, và ở tenant `NULL`, là không gian riêng ⇒ hợp lệ (đối chứng: unique không "nuốt" mọi tenant).
    /// </summary>
    [Fact]
    public async Task TC32_UX_ShpShipments_ClientOrderCode_va_OrderId_Generation_chan_trung_khi_TenantId_KHAC_NULL__tenant_khac_va_NULL_la_khong_gian_rieng()
    {
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();
        var order = Guid.NewGuid();
        var client = "CL-" + Guid.NewGuid().ToString("N");
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), t1, order, 1, "ghn", client, null, 10, 4, fee: null, feeCur: null));

        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), t1, Guid.NewGuid(), 1, "ghn", client, null, 10, 4, fee: null, feeCur: null))); // trùng (t1, ghn, ClientOrderCode)
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), t1, order, 1, "ghn", "CL-" + Guid.NewGuid().ToString("N"), null, 10, 4, fee: null, feeCur: null))); // trùng (t1, OrderId, Generation)

        // đối chứng
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), t2, Guid.NewGuid(), 1, "ghn", client, null, 10, 4, fee: null, feeCur: null));   // tenant khác, cùng mã
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), null, Guid.NewGuid(), 1, "ghn", client, null, 10, 4, fee: null, feeCur: null)); // tenant NULL, cùng mã
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), t1, order, 2, "ghn", "CL-" + Guid.NewGuid().ToString("N"), null, 10, 4, fee: null, feeCur: null)); // Generation 2
    }

    /// <summary>TC-49 (đợt 2) — index `ProviderTrackingCode` partial với `TenantId` KHÁC NULL: nhiều `Draft` (mã NULL) cùng tenant hợp lệ; cùng mã khác NULL cùng tenant ⇒ `23505`; tenant khác cùng mã ⇒ hợp lệ.</summary>
    [Fact]
    public async Task TC49_UX_ShpShipments_TrackingCode_partial_khi_TenantId_KHAC_NULL__nhieu_Draft_hop_le_cung_ma_cung_tenant_23505_tenant_khac_hop_le()
    {
        var t1 = Guid.NewGuid();
        var prov = "p" + Guid.NewGuid().ToString("N")[..8];
        await ChenShipmentDraftAsync(tenant: t1, prov: prov);
        await ChenShipmentDraftAsync(tenant: t1, prov: prov); // hai Draft cùng (t1, prov, NULL) — index KHÔNG partial thì NND chặn ca này

        var trk = "T-" + Guid.NewGuid().ToString("N");
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), t1, Guid.NewGuid(), 1, prov, "CL-" + Guid.NewGuid().ToString("N"), trk, 0, 0));
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(Guid.NewGuid(), t1, Guid.NewGuid(), 1, prov, "CL-" + Guid.NewGuid().ToString("N"), trk, 0, 0)));
        await ChayAsync(ChenShipment, Shipment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, prov, "CL-" + Guid.NewGuid().ToString("N"), trk, 0, 0)); // tenant khác
    }

    /// <summary>TC-69 (đợt 2) — BR-004 với `TenantId` KHÁC NULL: `StatusSource = Command (4)` vào `Delivered`/`Returned` vẫn `23514` (CHECK không phụ thuộc tenant).</summary>
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public async Task TC69_BR004_CK_chan_Command_vao_Delivered_Returned_ca_khi_TenantId_KHAC_NULL_23514(int status)
    {
        var id = Guid.NewGuid();
        Assert.Equal("23514", await SqlStateKhiChayAsync(ChenShipment,
            Shipment(id, Guid.NewGuid(), Guid.NewGuid(), 1, "ghn", "C-" + id.ToString("N"), "T-" + id.ToString("N"), status, 4, confirmed: DateTime.UtcNow)));
    }

    [Fact]
    public async Task UX_ShpShipmentCreateAttempts_AttemptNo_va_chi_mot_Created_moi_van_don()
    {
        var ship = await ChenShipmentDraftAsync();
        await ChayAsync(ChenAttempt, Attempt(ship, null, 1, 2, null));

        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 1, 1, null))); // trùng (NULL, ship, AttemptNo=1)

        await ChayAsync(ChenAttempt, Attempt(ship, null, 2, 0, "TRK-A"));
        Assert.Equal("23505", await SqlStateKhiChayAsync(ChenAttempt, Attempt(ship, null, 3, 0, "TRK-B"))); // hai Created cùng vận đơn

        // đối chứng: nhiều attempt KHÔNG phải Created cùng vận đơn (AttemptNo khác) ⇒ hợp lệ; vận đơn khác có Created riêng ⇒ hợp lệ
        await ChayAsync(ChenAttempt, Attempt(ship, null, 3, 1, null));
        var ship2 = await ChenShipmentDraftAsync();
        await ChayAsync(ChenAttempt, Attempt(ship2, null, 1, 0, "TRK-C"));
    }

    [Fact]
    public async Task UX_ShpShippingServices_va_Rates_chan_trung_khi_TenantId_NULL_ke_ca_ToProvinceCode_NULL()
    {
        var carrier = Guid.NewGuid();
        await ChayAsync(ChenCarrier, ("id", carrier), ("tenant", null), ("code", "s" + Guid.NewGuid().ToString("N")[..8]));

        const string chenSvc = """
            insert into "ShpShippingServices" ("Id","TenantId","CarrierId","ProviderServiceId","Name","IsEnabled","EffectiveFrom")
            values (@id, null, @car, @psid, 'DV', true, date '2030-01-01')
            """;
        var svc = Guid.NewGuid();
        await ChayAsync(chenSvc, ("id", svc), ("car", carrier), ("psid", "2"));
        Assert.Equal("23505", await SqlStateKhiChayAsync(chenSvc, ("id", Guid.NewGuid()), ("car", carrier), ("psid", "2")));

        const string chenRate = """
            insert into "ShpShippingRates" ("Id","TenantId","ShippingServiceId","FromProvinceCode","ToProvinceCode","WeightFromGrams","BaseFee","BaseFeeCurrency","EffectiveFrom","Source")
            values (@id, null, @svc, '01', null, 0, 10000, 'VND', date '2030-01-01', 0)
            """;
        await ChayAsync(chenRate, ("id", Guid.NewGuid()), ("svc", svc));
        // `ToProvinceCode` NULL = mọi tỉnh ⇒ hai khung giá "mọi tỉnh" cùng khoá PHẢI bị chặn (NND — D3/M7).
        Assert.Equal("23505", await SqlStateKhiChayAsync(chenRate, ("id", Guid.NewGuid()), ("svc", svc)));
    }

    // ── FK trong module — Restrict (B1) ──────────────────────────────────────

    [Fact]
    public async Task B1_FK_trong_module_Restrict__xoa_cha_con_con_bi_chan_23503_va_chen_con_mo_coi_23503()
    {
        var ship = await ChenShipmentDraftAsync();
        await ChayAsync(ChenAttempt, Attempt(ship, null, 1, 2, null));

        Assert.Equal("23503", await SqlStateKhiChayAsync("""delete from "ShpShipments" where "Id" = @id""", ("id", ship)));
        Assert.Equal("23503", await SqlStateKhiChayAsync(ChenAttempt, Attempt(Guid.NewGuid(), null, 1, 2, null)));
    }

    /// <summary>B1: 8 bảng `Shp*` chỉ có FK tới nhau — đúng 4 FK, 0 FK sang bảng ngoài module (`OrderId` là `Guid` thô).</summary>
    [Fact]
    public async Task B1_Shp_co_dung_4_FK_va_deu_tro_vao_bang_Shp()
    {
        var fk = await DanhSachAsync("""
            select c.conname || '->' || p.relname from pg_constraint c
            join pg_class t on t.oid = c.conrelid join pg_class p on p.oid = c.confrelid
            where c.contype = 'f' and t.relname like 'Shp%' order by 1
            """);

        Assert.Equal(new[]
        {
            "FK_ShpDiscrepancies_ShpShipments_ShipmentId->ShpShipments",
            "FK_ShpShipmentCreateAttempts_ShpShipments_ShipmentId->ShpShipments",
            "FK_ShpShippingRates_ShpShippingServices_ShippingServiceId->ShpShippingServices",
            "FK_ShpShippingServices_ShpCarriers_CarrierId->ShpCarriers",
        }, fk);
        Assert.All(fk, x => Assert.StartsWith("Shp", x[(x.IndexOf("->", StringComparison.Ordinal) + 2)..], StringComparison.Ordinal));
    }
}

using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006` lát `W30-2a` — hàng rào DB của tiền hoàn (`TC-53`, vế DB của `TC-33`) và phần backfill SQL của migration
/// `Added_Sales_ReturnRefunds`, chèn thẳng SQL trên PostgreSQL 17. Mỗi ca chặn khẳng định **đúng tên** index/CHECK
/// (cùng một `23505`/`23514` có thể đến từ hàng rào khác) và có vế hợp lệ đi kèm.
/// </summary>
[Collection("postgres")]
public class PostgreSqlSal006HangRaoTienHoanTests(PostgreSqlSchemaFixture fixture)
{
    private const string MigrationTruoc = "20261222161346_Added_ShippingHub_Cod";
    private const string MigrationW302a = "20261223233950_Added_Sales_ReturnRefunds";

    // `OrderRefundStatus` / `ReturnRefundMethod` — số lưu DB.
    private const int DangChay = 0, ThanhCong = 1, ThatBai = 2, KhongRo = 3;
    private const int QuaCong = 0, HoanTay = 1;

    private static async Task ChayAsync(NpgsqlDataSource nguon, string sql, params object?[] thamSo)
    {
        await using var cmd = nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t ?? DBNull.Value);
        }

        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<object?> DocAsync(NpgsqlDataSource nguon, string sql, params object?[] thamSo)
    {
        await using var cmd = nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t ?? DBNull.Value);
        }

        return await cmd.ExecuteScalarAsync();
    }

    private static async Task BiChanAsync(string sqlState, string tenRangBuoc, Func<Task> viec)
    {
        var loi = await Assert.ThrowsAsync<PostgresException>(viec);
        Assert.Equal((sqlState, tenRangBuoc), (loi.SqlState, loi.ConstraintName));
    }

    private static Task ChenPhieuAsync(
        NpgsqlDataSource nguon, Guid id, Guid? tenant, int status = 0, decimal daHoan = 0m)
        => ChayAsync(nguon, """
            insert into "OrdReturns"
                ("Id","TenantId","OrderId","ReturnNumber","ChannelCode","Status","GoodsStatus","ReasonCode","WarehouseId",
                 "RefundMethod","RefundedAmount","RefundCurrency","RequestedByActorType","IdempotencyKey","PayloadHash",
                 "Version","CorrelationId","ReceivedAtUtc","ClosedAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime")
            values ($1, $2, gen_random_uuid(), $3, 'web', $4, 0, 'HANG_LOI', gen_random_uuid(),
                    2, $5, 'VND', 'Staff', $3, repeat('a', 64),
                    0, '',
                    case when $4 = 4 then now() end, case when $4 = 5 then now() end, '{}', 'w302a', now())
            """, id, tenant, "RT-W302A-" + id.ToString("N"), status, daHoan);

    private Task ChenHoanAsync(
        Guid returnId, Guid? tenant, int attemptNo, int status,
        int method = HoanTay, string? chungTu = "UNC-1", string? maCong = null, decimal soTien = 1_000m,
        string? khoa = null, string? cong = null)
        => ChayAsync(fixture.DataSource, """
            insert into "OrdRefunds"
                ("Id","TenantId","ReturnId","AttemptNo","Amount","Currency","Status","Method","ProviderCode","MerchantReference",
                 "ProviderRefundId","IdempotencyKey","EvidenceReference","OccurredAtUtc","CorrelationId","CreationTime")
            values (gen_random_uuid(), $1, $2, $3, $4, 'VND', $5, $6, $7, 'MR', $8, $9, $10, now(), '', now())
            """, tenant, returnId, attemptNo, soTien, status, method, cong, maCong,
            khoa ?? Guid.NewGuid().ToString("N"), chungTu);

    private async Task<Guid> PhieuMoiAsync(Guid? tenant)
    {
        var id = Guid.NewGuid();
        await ChenPhieuAsync(fixture.DataSource, id, tenant);
        return id;
    }

    // ── TC-53 ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>(i) có tenant và (iv) `TenantId` NULL — một lần hoàn đang chạy/chưa rõ thì không có lần thứ hai.</summary>
    [Theory]
    [InlineData(true, DangChay, DangChay)]
    [InlineData(true, KhongRo, DangChay)]
    [InlineData(false, DangChay, KhongRo)]
    [InlineData(false, KhongRo, KhongRo)]
    public async Task TC53_i_iv_hai_lan_hoan_dang_mo_cua_mot_phieu__bi_chan_boi_index_Open(bool coTenant, int truoc, int sau)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var phieu = await PhieuMoiAsync(tenant);
        await ChenHoanAsync(phieu, tenant, 1, truoc);

        await BiChanAsync(PostgresErrorCodes.UniqueViolation, "IX_OrdRefunds_TenantId_ReturnId_Open",
            () => ChenHoanAsync(phieu, tenant, 2, sau));

        // Dòng đã ngã ngũ (thành công/thất bại) không chiếm chỗ.
        await ChenHoanAsync(phieu, tenant, 3, ThanhCong);
        await ChenHoanAsync(phieu, tenant, 4, ThatBai);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC53_ii_thanh_cong_khong_bang_chung__bi_chan(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var phieu = await PhieuMoiAsync(tenant);

        await BiChanAsync(PostgresErrorCodes.CheckViolation, "CK_OrdRefunds_ThanhCong_CoBangChung",
            () => ChenHoanAsync(phieu, tenant, 1, ThanhCong, QuaCong, chungTu: null, maCong: null));

        await ChenHoanAsync(phieu, tenant, 1, ThanhCong, QuaCong, chungTu: null, maCong: "VNP-" + Guid.NewGuid().ToString("N"));
        await ChenHoanAsync(phieu, tenant, 2, ThanhCong, QuaCong, chungTu: "SAO-KE-1");
        await ChenHoanAsync(phieu, tenant, 3, ThatBai, QuaCong, chungTu: null);   // chưa thành công thì không đòi
    }

    [Theory]
    [InlineData(1)]   // Pending
    [InlineData(2)]   // Processing
    [InlineData(4)]   // Failed
    [InlineData(5)]   // Unknown
    public async Task TC53_iii_phieu_Closed_khi_tien_chua_nga_ngu__bi_chan(int refundStatus)
    {
        var phieu = await PhieuMoiAsync(null);

        await BiChanAsync(PostgresErrorCodes.CheckViolation, "CK_OrdReturns_Dong_TienDaXong",
            () => ChayAsync(fixture.DataSource,
                """update "OrdReturns" set "Status" = 5, "ClosedAtUtc" = now(), "RefundStatus" = $2 where "Id" = $1""",
                phieu, refundStatus));
    }

    [Theory]
    [InlineData(0)]   // NotRequired
    [InlineData(3)]   // Succeeded
    public async Task TC53_iii_phieu_Closed_khi_tien_da_xong__lot(int refundStatus)
    {
        var phieu = await PhieuMoiAsync(null);

        await ChayAsync(fixture.DataSource,
            """update "OrdReturns" set "Status" = 5, "ClosedAtUtc" = now(), "RefundStatus" = $2 where "Id" = $1""",
            phieu, refundStatus);
    }

    [Fact]
    public async Task TC53_v_snapshot_dong_tra__vuot_so_da_mua_hoac_am__bi_chan__bang_dung_thi_lot()
    {
        var phieu = await PhieuMoiAsync(null);

        Task ChenDong(int soLuong, int daMua, int traTruoc) => ChayAsync(fixture.DataSource, """
            insert into "OrdReturnLines"
                ("Id","ReturnId","OrderLineId","Sku","Quantity","ReceivedQuantity","Disposition","UnitPriceSnapshot",
                 "DiscountAmountSnapshot","TaxAmountSnapshot","RefundAmount","OrderLineQuantitySnapshot","ReturnedBeforeQuantity","CreationTime")
            values (gen_random_uuid(), $1, gen_random_uuid(), 'SKU-W302A', $2, 0, 0, 1, 0, 0, 1, $3, $4, now())
            """, phieu, soLuong, daMua, traTruoc);

        const string ten = "CK_OrdReturnLines_Snapshot_HopLe";
        await BiChanAsync(PostgresErrorCodes.CheckViolation, ten, () => ChenDong(soLuong: 2, daMua: 3, traTruoc: 2));
        await BiChanAsync(PostgresErrorCodes.CheckViolation, ten, () => ChenDong(soLuong: 1, daMua: 3, traTruoc: -1));
        // Quên ghi hai cột (mặc định 0) ⇒ mọi dòng trả mới bị chặn.
        await BiChanAsync(PostgresErrorCodes.CheckViolation, ten, () => ChenDong(soLuong: 1, daMua: 0, traTruoc: 0));

        await ChenDong(soLuong: 1, daMua: 3, traTruoc: 2);
    }

    // ── TC-33 (vế DB) + các hàng rào còn lại của `OrdRefunds` ─────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public async Task TC33_hoan_tay_khong_chung_tu__bi_chan(string? chungTu)
    {
        var phieu = await PhieuMoiAsync(null);

        // `Status` đang chạy: để chỉ CHECK chứng từ của hoàn tay bị vi phạm.
        await BiChanAsync(PostgresErrorCodes.CheckViolation, "CK_OrdRefunds_HoanTay_CoChungTu",
            () => ChenHoanAsync(phieu, null, 1, DangChay, HoanTay, chungTu));

        await ChenHoanAsync(phieu, null, 1, DangChay, QuaCong, chungTu);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task So_tien_hoan_khong_duong__bi_chan(int soTien)
    {
        var phieu = await PhieuMoiAsync(null);

        await BiChanAsync(PostgresErrorCodes.CheckViolation, "CK_OrdRefunds_Amount_Duong",
            () => ChenHoanAsync(phieu, null, 1, ThanhCong, soTien: soTien));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Trung_AttemptNo__khoa_idempotency__ma_hoan_cua_cong__bi_chan_dung_ten(bool coTenant)
    {
        Guid? tenant = coTenant ? Guid.NewGuid() : null;
        var phieu = await PhieuMoiAsync(tenant);
        var phieuKhac = await PhieuMoiAsync(tenant);
        var khoa = Guid.NewGuid().ToString("N");
        var maCong = "VNP-" + Guid.NewGuid().ToString("N");

        await ChenHoanAsync(phieu, tenant, 1, ThanhCong, QuaCong, maCong: maCong, khoa: khoa, cong: "vnpay");

        await BiChanAsync(PostgresErrorCodes.UniqueViolation, "IX_OrdRefunds_TenantId_ReturnId_AttemptNo",
            () => ChenHoanAsync(phieu, tenant, 1, ThanhCong));
        await BiChanAsync(PostgresErrorCodes.UniqueViolation, "IX_OrdRefunds_TenantId_IdempotencyKey",
            () => ChenHoanAsync(phieuKhac, tenant, 1, ThanhCong, khoa: khoa));
        await BiChanAsync(PostgresErrorCodes.UniqueViolation, "IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId",
            () => ChenHoanAsync(phieuKhac, tenant, 1, ThanhCong, QuaCong, maCong: maCong, cong: "vnpay"));

        // Không có mã cổng thì không tranh chỗ nhau (index partial).
        await ChenHoanAsync(phieuKhac, tenant, 1, ThanhCong);
        await ChenHoanAsync(phieuKhac, tenant, 2, ThanhCong);
    }

    // ── Backfill của migration (`SAL-006-arch` §4) trên dữ liệu có sẵn ────────────────────────────

    /// <summary>`schema.sql` áp lên DB rỗng nên không chạm SQL backfill ⇒ dựng DB tới migration trước, chèn dòng cũ rồi mới áp.</summary>
    [Fact]
    public async Task Backfill_tren_du_lieu_cu__truc_tien_theo_trang_thai__snapshot_so_luong__khong_sua_tien()
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Assets", "schema.sql"));

        int HetMigration(string ma)
        {
            var dau = sql.IndexOf($"'{ma}'", StringComparison.Ordinal);
            Assert.True(dau > 0, $"schema.sql thiếu dòng lịch sử migration {ma}");
            var commit = sql.IndexOf("COMMIT;", dau, StringComparison.Ordinal);
            Assert.True(commit > 0, $"schema.sql thiếu COMMIT; sau migration {ma}");
            return commit + "COMMIT;".Length;
        }

        var hetTruoc = HetMigration(MigrationTruoc);
        var hetSau = HetMigration(MigrationW302a);

        var ten = "w302a_" + Guid.NewGuid().ToString("N");
        await ChayAsync(fixture.DataSource, $"create database {ten}");
        await using var cu = NpgsqlDataSource.Create(
            new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = ten, Pooling = false }.ConnectionString);
        await ChayAsync(cu, sql[..hetTruoc]);

        var don = Guid.NewGuid();
        var dongDon = Guid.NewGuid();
        await ChayAsync(cu, """
            insert into "OrdOrders"
                ("Id","Number","ChannelCode","Status","PaymentStatus","FulfillmentStatus","ReconciliationStatus","ReturnStatus",
                 "IsCancelled","FulfillmentVersion","PaymentVersion","ReconciliationVersion","ClosureVersion","RowVersion","Currency",
                 "Subtotal","DiscountTotal","TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, 'W302A-BF', 'web', 0, 0, 0, 0, 0, false, 0, 0, 0, 0, 0, 'VND', 0, 0, 0, 0, 0, '{}', 'w302a', now(), false)
            """, don);
        await ChayAsync(cu, """
            insert into "OrdOrderLines"
                ("Id","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount","ReturnedQuantity","CreationTime","IsDeleted")
            values ($1, $2, 'SKU-BF', 5, 100000, 0, 0, 2, now(), false)
            """, dongDon, don);

        // (Status, đã hoàn, RefundStatus mong đợi)
        (int Status, decimal DaHoan, int MongDoi)[] cac =
            [(0, 0m, 1), (1, 0m, 1), (2, 0m, 0), (3, 0m, 0), (4, 100m, 1), (5, 100m, 3), (5, 0m, 0)];
        var phieu = cac.Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < cac.Length; i++)
        {
            await ChenPhieuAsync(cu, phieu[i], null, cac[i].Status, cac[i].DaHoan);
        }

        var dongCoGoc = Guid.NewGuid();
        var dongMatGoc = Guid.NewGuid();
        foreach (var (id, orderLineId) in new[] { (dongCoGoc, dongDon), (dongMatGoc, Guid.NewGuid()) })
        {
            await ChayAsync(cu, """
                insert into "OrdReturnLines"
                    ("Id","ReturnId","OrderLineId","Sku","Quantity","ReceivedQuantity","Disposition","UnitPriceSnapshot",
                     "DiscountAmountSnapshot","TaxAmountSnapshot","RefundAmount","CreationTime")
                values ($1, $2, $3, 'SKU-BF', 2, 0, 0, 100000, 0, 8000, 200000, now())
                """, id, phieu[0], orderLineId);
        }

        await ChayAsync(cu, sql[hetTruoc..hetSau]);

        for (var i = 0; i < cac.Length; i++)
        {
            var thuc = (int)(await DocAsync(cu, """select "RefundStatus" from "OrdReturns" where "Id" = $1""", phieu[i]))!;
            Assert.True(cac[i].MongDoi == thuc, $"Status {cac[i].Status}, đã hoàn {cac[i].DaHoan}: RefundStatus = {thuc}, mong {cac[i].MongDoi}");
        }

        const string docDong = """
            select concat_ws('|', "OrderLineQuantitySnapshot", "ReturnedBeforeQuantity", "RefundAmount",
                             coalesce("OrderDiscountAllocatedSnapshot"::text, 'null'), coalesce("OrderTaxAllocatedSnapshot"::text, 'null'))
            from "OrdReturnLines" where "Id" = $1
            """;
        Assert.Equal("5|0|200000.0000|null|null", await DocAsync(cu, docDong, dongCoGoc));
        Assert.Equal("2|0|200000.0000|null|null", await DocAsync(cu, docDong, dongMatGoc));
    }
}

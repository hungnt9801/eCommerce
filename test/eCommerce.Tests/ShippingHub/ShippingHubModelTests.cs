using eCommerce.EntityFrameworkCore;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2c` (phiên `N237`, vai `qa`) + `SHP-002` lát `W21-2b` (phiên `N249`) — **mô hình EF** của `ShippingHub`, KHÔNG cần DB (mô hình dựng từ `eCommerceDbContext` với chuỗi
/// kết nối giả — khuôn `DbSetRegistrationTests`/`LoyaltyModelContractTests`). Phủ `SHP-001-arch` §4 + `SHP-002-arch` §4 + `SHP-003-arch` §4 (lát `W28-2a`) (M8: 16 unique `NULLS NOT DISTINCT` + 14 index thường
/// + 4 index FK EF tự sinh, tên đích danh ≤ 63 ký tự), G2 (`StatusSource` NOT NULL), G3 (`CK_ShpShipments_PhiKhiCoTrangThaiHang`), G6
/// (`CK_ShpShipmentCreateAttempts_Created_TrackingCode`), B1 (FK chỉ trong module, `Restrict`), B7 (`IMultiTenant`).
///
/// 📌 Danh sách tên được **gõ lại bằng chuỗi** ở đây (không lấy từ `ShippingHubConsts`) để một lần gõ sai ở hằng — hoặc một lần đổi tên index ở
/// cấu hình EF mà quên hằng — làm đỏ test thay vì tự "khớp". Phần PostgreSQL thật (`indnullsnotdistinct`, predicate partial, hành vi CHECK):
/// `test/eCommerce.IntegrationTests/PostgreSqlShippingHubSchemaTests.cs`.
/// </summary>
public class ShippingHubModelTests
{
    private const string NullsDistinct = "Npgsql:NullsDistinct";

    private static readonly string[] TamUniqueNnd =
    {
        "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode",
        "UX_ShpShipments_TenantId_OrderId_Generation",
        "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode",
        "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo",
        "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created",
        "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective",
        "UX_ShpCarriers_TenantId_ProviderCode",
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

    private static readonly string[] SauIndexThuong =
    {
        "IX_ShpShipments_TenantId_Status_SubmitAttemptCount",
        "IX_ShpShipments_TenantId_OrderId",
        "IX_ShpShipments_TenantId_Status_SlaDueAtUtc",
        "IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode",
        "IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc",
        "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending",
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

    private static readonly string[] BonIndexFk =
    {
        "IX_ShpShippingServices_CarrierId",
        "IX_ShpShippingRates_ShippingServiceId",
        "IX_ShpShipmentCreateAttempts_ShipmentId",
        "IX_ShpDiscrepancies_ShipmentId",
    };

    private static readonly Type[] NamEntity =
    {
        typeof(ShpCarrier), typeof(ShpShippingService), typeof(ShpShippingRate), typeof(Shipment), typeof(ShipmentCreateAttempt),
        typeof(ShipmentEvent), typeof(CarrierStatusMapping), typeof(ShipmentDiscrepancy),
        typeof(ShipmentCodAdjustment), typeof(ShipmentCodRecord),
    };

    private static eCommerceDbContext Db()
        => new(new DbContextOptionsBuilder<eCommerceDbContext>()
            .UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi")
            .Options);

    private static List<IIndex> TatCaIndex(eCommerceDbContext db)
        => NamEntity.SelectMany(t => db.Model.FindEntityType(t)!.GetIndexes()).Cast<IIndex>().ToList();

    private static string Script()
    {
        using var db = Db();
        return db.Database.GenerateCreateScript();
    }

    // ── M8: 16 + 16 + 4 index (36), tên đích danh ───────────────────────────────────

    [Fact]
    public void M8_mo_hinh_co_dung_36_index_16_unique_16_thuong_4_FK_ten_dich_danh()
    {
        using var db = Db();
        var chi = TatCaIndex(db);

        var unique = chi.Where(i => i.IsUnique).Select(i => i.GetDatabaseName()!).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var thuong = chi.Where(i => !i.IsUnique).Select(i => i.GetDatabaseName()!).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(36, chi.Count);
        Assert.Equal(TamUniqueNnd.OrderBy(x => x, StringComparer.Ordinal), unique);
        Assert.Equal(SauIndexThuong.Concat(BonIndexFk).OrderBy(x => x, StringComparer.Ordinal), thuong);
    }

    [Fact]
    public void M8_moi_ten_index_va_CHECK_khong_vuot_63_ky_tu_va_khong_trung_nhau()
    {
        using var db = Db();
        var ten = TatCaIndex(db).Select(i => i.GetDatabaseName()!).ToList();

        Assert.Equal(ten.Count, ten.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ten, t => Assert.True(t.Length <= 63, $"{t} dài {t.Length} > 63 — PostgreSQL cắt im lặng"));
        // PostgreSQL cắt tên ở 63 BYTE — tên ASCII nên ký tự = byte; khoá thêm cho CHECK
        var script = Script();
        foreach (var ck in System.Text.RegularExpressions.Regex.Matches(script, "CONSTRAINT \"(CK_Shp[^\"]+)\" CHECK").Select(m => m.Groups[1].Value))
            Assert.True(ck.Length <= 63, $"{ck} dài {ck.Length} > 63");
    }

    /// <summary>`NULLS NOT DISTINCT` (D3/M7): MỌI unique của entity `IMultiTenant` mang annotation `Npgsql:NullsDistinct = false` (khuôn Loyalty).</summary>
    [Fact]
    public void M8_moi_unique_co_annotation_NullsDistinct_false_va_index_thuong_khong_co()
    {
        using var db = Db();
        // 🚨 Mô hình RUNTIME đã cắt annotation tuỳ biến của provider ⇒ đọc mô hình THIẾT KẾ (cùng thứ mà `migrations add` đọc để sinh NND).
        var thietKe = ((Microsoft.EntityFrameworkCore.Infrastructure.IInfrastructure<IServiceProvider>)db).Instance
            .GetRequiredService<IDesignTimeModel>().Model;

        foreach (var i in NamEntity.SelectMany(t => thietKe.FindEntityType(t)!.GetIndexes()))
        {
            var ten = i.GetDatabaseName()!;
            var ann = i.FindAnnotation(NullsDistinct);
            if (i.IsUnique)
            {
                Assert.NotNull(ann);
                Assert.Equal(false, ann!.Value);
            }
            else
            {
                Assert.True(ann is null, $"index thường {ten} không được mang NullsDistinct");
            }
        }
    }

    /// <summary>SQL mà EF SẼ SINH chứa `NULLS NOT DISTINCT` đúng cho 16 unique (không cho 20 index còn lại) — đo thứ thật sự ra DB, không chỉ annotation.</summary>
    [Fact]
    public void M8_script_EF_chi_ra_NULLS_NOT_DISTINCT_cho_dung_16_unique()
    {
        var script = Script();
        var dong = script.Split('\n').Where(l => l.Contains("CREATE") && l.Contains("INDEX \"") && l.Contains("\"Shp")).ToList();

        Assert.Equal(36, dong.Count);
        var nnd = dong.Where(l => l.Contains("NULLS NOT DISTINCT", StringComparison.Ordinal)).ToList();
        Assert.Equal(16, nnd.Count);
        foreach (var ten in TamUniqueNnd)
            Assert.Contains(nnd, l => l.Contains($"CREATE UNIQUE INDEX \"{ten}\"", StringComparison.Ordinal));
        Assert.All(dong.Except(nnd), l => Assert.DoesNotContain("UNIQUE", l));
    }

    /// <summary>Predicate partial đích danh — sai predicate = sai nghĩa nghiệp vụ (tracking `NULL` của mọi vận đơn chưa `Created`; chỉ MỘT attempt `Created`).</summary>
    [Theory]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode", "\"ProviderTrackingCode\" IS NOT NULL")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created", "\"Result\" = 0")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending", "\"PendingConfirmStatus\" IS NOT NULL")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open", "\"ResolvedAtUtc\" IS NULL")]
    [InlineData("UX_ShpCodAdjustments_TenantId_ShipmentId_Open", "\"Status\" IN (0, 1, 2, 3, 6)")]
    [InlineData("IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched", "\"Status\" = 0 AND \"ReconLineId\" IS NOT NULL")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered", "\"Status\" = 7 AND \"ConfirmedAtUtc\" IS NOT NULL")]
    [InlineData("IX_ShpShipments_TenantId_ConfirmedAt_Delivered", "\"Status\" = 7")]
    [InlineData("IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered", "\"Status\" = 7 AND \"ProviderDeliveredAtUtc\" IS NOT NULL")]
    public void M8_index_partial_co_dung_bo_loc(string ten, string boLoc)
    {
        using var db = Db();

        var chi = TatCaIndex(db).Single(i => i.GetDatabaseName() == ten);

        Assert.Equal(boLoc, chi.GetFilter());
        Assert.Contains($"WHERE {boLoc}", Script().Split('\n').Single(l => l.Contains($"INDEX \"{ten}\"")), StringComparison.Ordinal);
    }

    [Fact]
    public void M8_cac_index_con_lai_khong_co_bo_loc_va_hai_index_LastReconciled_la_HAI_index_rieng()
    {
        using var db = Db();
        var chi = TatCaIndex(db);

        var partial = chi.Where(i => i.GetFilter() is not null).Select(i => i.GetDatabaseName()!).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[]
        {
            "IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched",
            "IX_ShpShipments_TenantId_ConfirmedAt_Delivered",
            "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered",
            "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending",
            "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered",
            "UX_ShpCodAdjustments_TenantId_ShipmentId_Open",
            "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open",
            "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created",
            "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode",
        }, partial);

        // Bài học N236: `HasIndex(expr)` KHÔNG tên cho hai index cùng tập cột gộp thành MỘT — phải còn cả hai.
        var cungCot = chi.Where(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { "TenantId", "ProviderCode", "LastReconciledAtUtc" })).ToList();
        Assert.Equal(2, cungCot.Count);
        Assert.Single(cungCot, i => i.GetFilter() is null);
        Assert.Single(cungCot, i => i.GetFilter() is not null);
    }

    /// <summary>Cột của từng index đích danh (đúng thứ tự) — đổi/ bỏ một cột là đổi nghĩa khoá.</summary>
    [Theory]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode", "TenantId,ProviderCode,ClientOrderCode")]
    [InlineData("UX_ShpShipments_TenantId_OrderId_Generation", "TenantId,OrderId,Generation")]
    [InlineData("UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode", "TenantId,ProviderCode,ProviderTrackingCode")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo", "TenantId,ShipmentId,AttemptNo")]
    [InlineData("UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created", "TenantId,ShipmentId,Result")]
    [InlineData("UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective", "TenantId,ShippingServiceId,FromProvinceCode,ToProvinceCode,WeightFromGrams,EffectiveFrom")]
    [InlineData("UX_ShpCarriers_TenantId_ProviderCode", "TenantId,ProviderCode")]
    [InlineData("UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective", "TenantId,CarrierId,ProviderServiceId,EffectiveFrom")]
    [InlineData("IX_ShpShipments_TenantId_Status_SubmitAttemptCount", "TenantId,Status,SubmitAttemptCount")]
    [InlineData("IX_ShpShipments_TenantId_OrderId", "TenantId,OrderId")]
    [InlineData("IX_ShpShipments_TenantId_Status_SlaDueAtUtc", "TenantId,Status,SlaDueAtUtc")]
    [InlineData("IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode", "TenantId,ClientOrderCode")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc", "TenantId,ProviderCode,LastReconciledAtUtc")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending", "TenantId,ProviderCode,LastReconciledAtUtc")]
    [InlineData("IX_ShpShippingServices_CarrierId", "CarrierId")]
    [InlineData("IX_ShpShippingRates_ShippingServiceId", "ShippingServiceId")]
    [InlineData("IX_ShpShipmentCreateAttempts_ShipmentId", "ShipmentId")]
    // SHP-002 (W21-2b)
    [InlineData("UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId", "TenantId,ProviderCode,ProviderEventId")]
    [InlineData("UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom", "TenantId,ProviderCode,ProviderStatusCode,EffectiveFrom")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId", "TenantId,ShipmentId,Kind,RunId")]
    [InlineData("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open", "TenantId,ShipmentId,Kind")]
    [InlineData("IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc", "TenantId,Status,ReceivedAtUtc")]
    [InlineData("IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt", "TenantId,ProviderTrackingCode,ProviderOccurredAtUtc")]
    [InlineData("IX_ShpShipmentEvents_PayloadHash", "PayloadHash")]
    [InlineData("IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc", "TenantId,ResolvedAtUtc,DetectedAtUtc")]
    [InlineData("IX_ShpDiscrepancies_ShipmentId", "ShipmentId")]
    // SHP-003 (W28-2a)
    [InlineData("UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo", "TenantId,ShipmentId,AttemptNo")]
    [InlineData("UX_ShpCodAdjustments_TenantId_IdempotencyKey", "TenantId,IdempotencyKey")]
    [InlineData("UX_ShpCodAdjustments_TenantId_ShipmentId_Open", "TenantId,ShipmentId")]
    [InlineData("UX_ShpCodRecords_TenantId_ShipmentId", "TenantId,ShipmentId")]
    [InlineData("IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc", "TenantId,Status,RequestedAtUtc")]
    [InlineData("IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc", "TenantId,ShipmentId,RequestedAtUtc")]
    [InlineData("IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched", "TenantId,ShipmentId")]
    [InlineData("IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered", "TenantId,ProviderCode,ConfirmedAtUtc,Id")]
    // Mốc giao cho báo cáo (WP-32 W32-2)
    [InlineData("IX_ShpShipments_TenantId_ConfirmedAt_Delivered", "TenantId,ConfirmedAtUtc,Id")]
    [InlineData("IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered", "TenantId,ProviderDeliveredAtUtc")]
    public void M8_index_dich_danh_co_dung_cot_theo_thu_tu(string ten, string cot)
    {
        using var db = Db();

        var chi = TatCaIndex(db).Single(i => i.GetDatabaseName() == ten);

        Assert.Equal(cot, string.Join(',', chi.Properties.Select(p => p.Name)));
    }

    /// <summary>Hằng `ShippingHubConsts.IndexNames` (một nơi gõ chuỗi cho test/app) khớp từng tên với cấu hình EF — đổi một bên mà quên bên kia ⇒ đỏ.</summary>
    [Fact]
    public void M8_ShippingHubConsts_IndexNames_khop_dung_16_16_4_ten_dich_danh()
    {
        Assert.Equal(TamUniqueNnd, ShippingHubConsts.IndexNames.UniqueNullsNotDistinct);
        Assert.Equal(SauIndexThuong, ShippingHubConsts.IndexNames.Plain);
        Assert.Equal(BonIndexFk, ShippingHubConsts.IndexNames.FkIndexNames);

        var tatCa = ShippingHubConsts.IndexNames.UniqueNullsNotDistinct.Concat(ShippingHubConsts.IndexNames.Plain).Concat(ShippingHubConsts.IndexNames.FkIndexNames).ToList();
        Assert.Equal(36, tatCa.Count);
        Assert.Equal(36, tatCa.Distinct(StringComparer.Ordinal).Count());
        Assert.All(tatCa, t => Assert.True(t.Length <= 63));
    }

    // ── 4 index FK EF tự sinh + B1 (FK chỉ trong module, Restrict) ───────────

    [Fact]
    public void B1_FK_dung_4_cai_deu_trong_module_ShippingHub_Restrict_va_khong_FK_nao_sang_hoac_tu_ngoai_module()
    {
        using var db = Db();
        var ten = NamEntity.Select(t => db.Model.FindEntityType(t)!).ToList();

        var fk = ten.SelectMany(e => e.GetForeignKeys()).ToList();
        Assert.Equal(4, fk.Count);
        Assert.All(fk, f =>
        {
            Assert.StartsWith("eCommerce.ShippingHub", (f.PrincipalEntityType.ClrType.Namespace ?? ""), StringComparison.Ordinal);
            Assert.Equal(DeleteBehavior.Restrict, f.DeleteBehavior);
        });

        // Chiều ngược: không entity ngoài module nào trỏ FK vào bảng Shp*.
        var vaoShp = db.Model.GetEntityTypes()
            .Where(e => !(e.ClrType.Namespace ?? "").StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal))
            .SelectMany(e => e.GetForeignKeys())
            .Where(f => (f.PrincipalEntityType.ClrType.Namespace ?? "").StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal))
            .ToList();
        Assert.Empty(vaoShp);

        // Cặp cha→con đích danh.
        var cap = fk.Select(f => $"{f.DeclaringEntityType.ClrType.Name}->{f.PrincipalEntityType.ClrType.Name}").OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "ShipmentCreateAttempt->Shipment", "ShipmentDiscrepancy->Shipment", "ShpShippingRate->ShpShippingService", "ShpShippingService->ShpCarrier" }, cap);
    }

    [Fact]
    public void B1_OrderId_la_Guid_tho__khong_co_navigation_sang_entity_ngoai_module()
    {
        // Property công khai của 10 entity chỉ được là kiểu nguyên thuỷ/BCL/enum module — KHÔNG có kiểu entity nào của module khác.
        var roi = new List<string>();
        foreach (var t in NamEntity)
        {
            foreach (var p in t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                var kieu = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                var ns = kieu.Namespace ?? string.Empty;
                if (ns.StartsWith("eCommerce", StringComparison.Ordinal) && !ns.StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal))
                    roi.Add($"{t.Name}.{p.Name}: {kieu.FullName}");
            }
        }

        Assert.Empty(roi);
        Assert.Equal(typeof(Guid), typeof(Shipment).GetProperty(nameof(Shipment.OrderId))!.PropertyType);
    }

    // ── G2: StatusSource NOT NULL ────────────────────────────────────────────

    [Fact]
    public void G2_StatusSource_la_int_NOT_NULL_khong_default_va_Status_cung_NOT_NULL()
    {
        using var db = Db();
        var shipment = db.Model.FindEntityType(typeof(Shipment))!;

        var cot = shipment.FindProperty(nameof(Shipment.StatusSource))!;
        Assert.False(cot.IsNullable);
        Assert.Equal(typeof(ShipmentStatusSource), cot.ClrType);
        Assert.Null(cot.GetDefaultValueSql());
        Assert.False(shipment.FindProperty(nameof(Shipment.Status))!.IsNullable);

        // Thứ thật sự ra DB.
        Assert.Contains("\"StatusSource\" integer NOT NULL,", Script());
    }

    [Fact]
    public void G3_ShippingFee_va_Currency_nullable_nhung_CodAmount_NOT_NULL__cam_mac_dinh_0()
    {
        using var db = Db();
        var s = db.Model.FindEntityType(typeof(Shipment))!;

        Assert.True(s.FindProperty(nameof(Shipment.ShippingFee))!.IsNullable);
        Assert.True(s.FindProperty(nameof(Shipment.ShippingFeeCurrency))!.IsNullable);
        Assert.False(s.FindProperty(nameof(Shipment.CodAmount))!.IsNullable);
        Assert.Contains("\"ShippingFee\" numeric(18,4),", Script());
    }

    // ── CHECK đích danh (G3, G6, BR-004) ─────────────────────────────────────

    [Theory]
    [InlineData("CK_ShpShipments_PhiKhiCoTrangThaiHang", "\"Status\" IN (9, 10, 11, 12) OR (\"ShippingFee\" IS NOT NULL AND \"ShippingFeeCurrency\" IS NOT NULL)")]
    [InlineData("CK_ShpShipments_BR004", "(\"Status\" NOT IN (7, 8)) OR (\"ConfirmedAtUtc\" IS NOT NULL AND \"StatusSource\" = 1)")]
    [InlineData("CK_ShpShipments_Created_TrackingCode", "\"Status\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL")]
    [InlineData("CK_ShpShipments_Generation", "\"Generation\" >= 1")]
    [InlineData("CK_ShpShipments_ClientOrderCode", "\"ClientOrderCode\" <> ''")]
    [InlineData("CK_ShpShipments_TienKhongAm", "\"CodAmount\" >= 0 AND \"ShippingFee\" >= 0 AND \"EstimatedShippingFee\" >= 0")]
    [InlineData("CK_ShpShipments_CodCurrency", "\"CodCurrency\" ~ '^[A-Z]{3}$'")]
    [InlineData("CK_ShpShipments_ShippingFeeCurrency", "\"ShippingFeeCurrency\" ~ '^[A-Z]{3}$'")]
    [InlineData("CK_ShpShipmentCreateAttempts_Created_TrackingCode", "\"Result\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL")]
    [InlineData("CK_ShpShipmentCreateAttempts_AttemptNo", "(\"Result\" = 4 AND \"AttemptNo\" = 0) OR (\"Result\" <> 4 AND \"AttemptNo\" >= 1)")]
    [InlineData("CK_ShpShipmentCreateAttempts_PayloadHash", "\"RequestPayloadHash\" ~ '^[0-9a-f]{64}$'")]
    [InlineData("CK_ShpShipmentEvents_PayloadHash", "\"PayloadHash\" ~ '^[0-9a-f]{64}$'")]
    // W21-2d0 (D-544 Q4/Q5 + D-545 Q13): 3 CHECK của `ShpDiscrepancies` — `Kind IN (0, 2)` = StatusMismatch/WebhookOnly (số dựng từ enum, gõ lại ở đây)
    [InlineData("CK_ShpDiscrepancies_ActualStatus", "\"ActualStatus\" IS NOT NULL OR \"Kind\" NOT IN (0, 2)")]
    [InlineData("CK_ShpDiscrepancies_ActualCurrency", "\"ActualCurrency\" ~ '^[A-Z]{3}$'")]
    [InlineData("CK_ShpDiscrepancies_ActualAmount_Currency", "\"ActualAmount\" IS NULL OR \"ActualCurrency\" IS NOT NULL")]
    // SHP-003 (W28-2a): 6 CHECK của ShpCodAdjustments + 4 của ShpCodRecords — số trạng thái dựng từ enum, gõ lại ở đây
    [InlineData("CK_ShpCodAdjustments_TienKhongAm", "\"NewCodAmount\" >= 0 AND \"OldCodAmount\" >= 0")]
    [InlineData("CK_ShpCodAdjustments_Currency", "\"Currency\" ~ '^[A-Z]{3}$'")]
    [InlineData("CK_ShpCodAdjustments_OtpSentAt", "\"Status\" NOT IN (2, 3) OR \"OtpSentAtUtc\" IS NOT NULL")]
    [InlineData("CK_ShpCodAdjustments_OtpRequiresOtp", "\"Status\" NOT IN (2, 3) OR \"RequiresOtp\"")]
    [InlineData("CK_ShpCodAdjustments_Reason", "length(btrim(\"Reason\")) >= 10")]
    [InlineData("CK_ShpCodAdjustments_ConfirmedAt", "\"Status\" <> 5 OR \"ConfirmedAtUtc\" IS NOT NULL")]
    [InlineData("CK_ShpCodRecords_AmountKhongAm", "\"Amount\" >= 0")]
    [InlineData("CK_ShpCodRecords_CollectedAt", "\"Status\" <> 1 OR \"CollectedAtUtc\" IS NOT NULL")]
    [InlineData("CK_ShpCodRecords_ReconPair", "(\"ReconLineId\" IS NULL) = (\"ReconMatchedAtUtc\" IS NULL)")]
    [InlineData("CK_ShpCodRecords_ReconLine", "\"Status\" NOT IN (1, 2, 3) OR \"ReconLineId\" IS NOT NULL")]
    // WP-32 W32-2 (D-567)
    [InlineData("CK_ShpShipments_ProviderDeliveredAt", "\"ProviderDeliveredAtUtc\" IS NULL OR (\"Status\" = 7 AND \"ProviderDeliveredAtUtc\" <= \"ConfirmedAtUtc\")")]
    public void G3_G6_CHECK_dich_danh_ton_tai_voi_dung_bieu_thuc(string ten, string bieuThuc)
    {
        Assert.Contains($"CONSTRAINT \"{ten}\" CHECK ({bieuThuc})", Script(), StringComparison.Ordinal);
    }

    [Fact]
    public void G3_G6_ten_CHECK_trong_Consts_khop_dung_26_cai()
    {
        var ten = typeof(ShippingHubConsts.CheckNames)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(26, ten.Length);   // 12 + 3 của ShpDiscrepancies (W21-2d0) + 10 của SHP-003 (W28-2a) + 1 mốc giao (W32-2)
        var script = Script();
        Assert.All(ten, t => Assert.Contains($"CONSTRAINT \"{t}\" CHECK", script, StringComparison.Ordinal));
        Assert.Equal(26, System.Text.RegularExpressions.Regex.Matches(script, "CONSTRAINT \"CK_Shp[^\"]+\" CHECK").Count);
    }

    /// <summary>
    /// W21-2d0 (D-544 Q4, D-545 Q13) — CHECK `ActualStatus` KHỚP luật miền: tập `Kind` mà CHECK bắt `ActualStatus` NOT NULL (đọc từ SQL EF sinh) = tập `Kind` mà ctor `ShipmentDiscrepancy`
    /// NÉM khi `actualStatus = null` = đúng {StatusMismatch, WebhookOnly}. Số trong CHECK dựng từ enum — đổi số enum mà CHECK không theo (hoặc ngược) ⇒ đỏ.
    /// </summary>
    [Fact]
    public void D545_CK_ActualStatus_tap_Kind_trong_SQL_EF_khop_dung_tap_Kind_ma_Domain_NEM_khi_ActualStatus_null()
    {
        var m = System.Text.RegularExpressions.Regex.Match(Script(),
            "CONSTRAINT \"CK_ShpDiscrepancies_ActualStatus\" CHECK \\(\"ActualStatus\" IS NOT NULL OR \"Kind\" NOT IN \\(([0-9, ]+)\\)\\)");
        Assert.True(m.Success, "Thiếu CK_ShpDiscrepancies_ActualStatus trong script EF.");
        var theoCheck = m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries).Select(int.Parse).OrderBy(x => x).ToArray();

        var theoMien = new List<int>();
        foreach (var kind in Enum.GetValues<ShipmentDiscrepancyKind>().Where(k => k != ShipmentDiscrepancyKind.UnmatchedEvent))
        {
            try
            {
                _ = new ShipmentDiscrepancy(Guid.NewGuid(), null, Guid.NewGuid(), "run", kind, ShipmentStatus.InTransit, null, 1m, 1m, "VND", "VND", DateTime.UtcNow);
            }
            catch (ArgumentException ex) when (ex.ParamName == "actualStatus")
            {
                theoMien.Add((int)kind);
            }
        }

        Assert.Equal(new[] { (int)ShipmentDiscrepancyKind.StatusMismatch, (int)ShipmentDiscrepancyKind.WebhookOnly }, theoCheck);
        Assert.Equal(theoCheck, theoMien.OrderBy(x => x).ToArray());
    }

    /// <summary>SHP-002 (W21-2b): tên 2 trigger append-only (TC-06, BR-005) gõ lại bằng chuỗi — đổi tên ở hằng mà quên migration/test DB ⇒ đỏ; ≤ 63 ký tự (PostgreSQL cắt im lặng).</summary>
    [Fact]
    public void BR005_ten_2_trigger_append_only_trong_Consts_khop_chuoi_dich_danh_va_khong_vuot_63()
    {
        Assert.Equal("TR_ShpShipmentEvents_AppendOnly", ShippingHubConsts.TriggerNames.ShipmentEventsAppendOnly);
        Assert.Equal("TR_ShpShipmentEvents_NoTruncate", ShippingHubConsts.TriggerNames.ShipmentEventsNoTruncate);
        Assert.NotEqual(ShippingHubConsts.TriggerNames.ShipmentEventsAppendOnly, ShippingHubConsts.TriggerNames.ShipmentEventsNoTruncate); // 42710: hai trigger cùng tên trên một bảng
        Assert.All(new[] { ShippingHubConsts.TriggerNames.ShipmentEventsAppendOnly, ShippingHubConsts.TriggerNames.ShipmentEventsNoTruncate }, t => Assert.True(t.Length <= 63));
    }

    // ── B7: IMultiTenant ─────────────────────────────────────────────────────

    [Fact]
    public void B7_ca_10_entity_la_IMultiTenant_voi_TenantId_nullable_Guid()
    {
        using var db = Db();

        foreach (var t in NamEntity)
        {
            Assert.True(typeof(IMultiTenant).IsAssignableFrom(t), $"{t.Name} phải IMultiTenant");
            var cot = db.Model.FindEntityType(t)!.FindProperty("TenantId")!;
            Assert.True(cot.IsNullable);
            Assert.Equal(typeof(Guid?), cot.ClrType);
        }
    }
}

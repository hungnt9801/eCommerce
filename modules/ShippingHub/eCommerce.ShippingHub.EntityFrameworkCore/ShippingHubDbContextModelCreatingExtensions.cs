using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace eCommerce.ShippingHub.EntityFrameworkCore;

/// <summary>
/// Mapping <b>10 bảng <c>Shp*</c></b> — 5 của <c>SHP-001</c> (<c>SHP-001-arch</c> §4, SRS §5.2 + <c>shp-002</c> §5.2), 3 của <c>SHP-002</c>
/// (<c>ShpShipmentEvents</c>/<c>ShpCarrierStatusMappings</c>/<c>ShpDiscrepancies</c> — <c>SHP-002-arch</c> §4, lát <c>W21-2b</c>) và 2 của <c>SHP-003</c>
/// (<c>ShpCodAdjustments</c>/<c>ShpCodRecords</c> — <c>SHP-003-arch</c> §4, lát <c>W28-2a</c>; <c>ShipmentId</c> tham chiếu mềm, 0 FK) — gọi MỘT LẦN từ
/// <c>eCommerceDbContext.OnModelCreating</c> (cạnh <c>ConfigureLoyalty</c>).
///
/// 🚨 Bất biến cấu trúc (test M8 liệt kê ĐÍCH DANH tên): 16 unique <c>NULLS NOT DISTINCT</c> (annotation <c>"Npgsql:NullsDistinct" = false</c>,
/// khuôn Loyalty — module không tham chiếu Npgsql; sai khoá ⇒ migration KHÔNG có NND) + 14 index thường + 4 index FK do EF tự sinh;
/// FK trong module <c>Restrict</c> (B1); 0 FK sang module khác (<c>OrderId</c> là <c>Guid</c> thô). Tiền <c>numeric(18,4)</c> + <c>char(3)</c>;
/// <c>RowVersion</c> = <c>xmin</c> (<c>IsRowVersion()</c>, không tạo cột thật). Migration do EF sinh; riêng trigger append-only của
/// <c>ShpShipmentEvents</c> (BR-005) là SQL thô thêm vào <c>Up()</c>/<c>Down()</c> (ngoài model — snapshot không đổi).
/// </summary>
public static class ShippingHubDbContextModelCreatingExtensions
{
    public const string BangCarrier = ShippingHubConsts.DbTablePrefix + "Carriers";
    public const string BangService = ShippingHubConsts.DbTablePrefix + "ShippingServices";
    public const string BangRate = ShippingHubConsts.DbTablePrefix + "ShippingRates";
    public const string BangShipment = ShippingHubConsts.DbTablePrefix + "Shipments";
    public const string BangAttempt = ShippingHubConsts.DbTablePrefix + "ShipmentCreateAttempts";
    public const string BangShipmentEvent = ShippingHubConsts.DbTablePrefix + "ShipmentEvents";
    public const string BangStatusMapping = ShippingHubConsts.DbTablePrefix + "CarrierStatusMappings";
    public const string BangDiscrepancy = ShippingHubConsts.DbTablePrefix + "Discrepancies";
    public const string BangCodAdjustment = ShippingHubConsts.DbTablePrefix + "CodAdjustments";
    public const string BangCodRecord = ShippingHubConsts.DbTablePrefix + "CodRecords";

    /// <summary>
    /// Khoá annotation của Npgsql cho <c>NULLS NOT DISTINCT</c> (= <c>NpgsqlAnnotationNames.NullsDistinct</c>, tương đương
    /// <c>IndexBuilder.AreNullsDistinct(false)</c>) — khuôn <c>LoyaltyDbContextModelCreatingExtensions.NullsDistinctAnnotation</c>.
    /// </summary>
    public const string NullsDistinctAnnotation = "Npgsql:NullsDistinct";

    public static void ConfigureShippingHub(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ShpCarrier>(b =>
        {
            b.ToTable(BangCarrier);
            b.ConfigureByConvention();

            b.Property(x => x.ProviderCode).IsRequired().HasMaxLength(ShippingHubConsts.ProviderCodeMaxLength);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(ShippingHubConsts.DisplayNameMaxLength);
            b.Property(x => x.IsEnabled).IsRequired();
            b.Property(x => x.AddressModel).IsRequired();
            b.Property(x => x.ConfigKey).IsRequired().HasMaxLength(ShippingHubConsts.ConfigKeyMaxLength);

            b.HasIndex(x => new { x.TenantId, x.ProviderCode })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCarrierProviderCode);
        });

        builder.Entity<ShpShippingService>(b =>
        {
            b.ToTable(BangService);
            b.ConfigureByConvention();

            b.Property(x => x.ProviderServiceId).IsRequired().HasMaxLength(ShippingHubConsts.ProviderServiceIdMaxLength);
            b.Property(x => x.Name).IsRequired().HasMaxLength(ShippingHubConsts.ServiceNameMaxLength);
            b.Property(x => x.IsEnabled).IsRequired();
            b.Property(x => x.EffectiveFrom).IsRequired().HasColumnType("date");
            b.Property(x => x.EffectiveTo).HasColumnType("date");

            // FK TRONG module (B1) — Restrict; EF tự sinh `IX_ShpShippingServices_CarrierId`.
            b.HasOne<ShpCarrier>().WithMany().HasForeignKey(x => x.CarrierId).OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.TenantId, x.CarrierId, x.ProviderServiceId, x.EffectiveFrom })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxServiceWindow);
        });

        builder.Entity<ShpShippingRate>(b =>
        {
            b.ToTable(BangRate);
            b.ConfigureByConvention();

            b.Property(x => x.FromProvinceCode).IsRequired().HasMaxLength(ShippingHubConsts.ProvinceCodeMaxLength);
            b.Property(x => x.ToProvinceCode).HasMaxLength(ShippingHubConsts.ProvinceCodeMaxLength);
            b.Property(x => x.WeightFromGrams).IsRequired();
            b.Property(x => x.BaseFee).IsRequired().HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.BaseFeeCurrency).IsRequired().HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            b.Property(x => x.ExtraFeePerKg).HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.EffectiveFrom).IsRequired().HasColumnType("date");
            b.Property(x => x.EffectiveTo).HasColumnType("date");
            b.Property(x => x.Source).IsRequired();

            // FK TRONG module (B1) — Restrict; EF tự sinh `IX_ShpShippingRates_ShippingServiceId`.
            b.HasOne<ShpShippingService>().WithMany().HasForeignKey(x => x.ShippingServiceId).OnDelete(DeleteBehavior.Restrict);

            // `ToProvinceCode` NULL = mọi tỉnh ⇒ BẮT BUỘC NND (D3/M7): hai khung giá cùng "mọi tỉnh" phải bị chặn.
            b.HasIndex(x => new
                {
                    x.TenantId,
                    x.ShippingServiceId,
                    x.FromProvinceCode,
                    x.ToProvinceCode,
                    x.WeightFromGrams,
                    x.EffectiveFrom,
                })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxRateWindow);
        });

        builder.Entity<Shipment>(b =>
        {
            b.ToTable(BangShipment);
            b.ConfigureByConvention();

            b.Property(x => x.OrderId).IsRequired();
            b.Property(x => x.OrderNumber).HasMaxLength(ShippingHubConsts.OrderNumberMaxLength);
            b.Property(x => x.Generation).IsRequired();
            b.Property(x => x.ChannelCode).HasMaxLength(ShippingHubConsts.ChannelCodeMaxLength);
            b.Property(x => x.ProviderCode).IsRequired().HasMaxLength(ShippingHubConsts.ProviderCodeMaxLength);
            b.Property(x => x.ClientOrderCode).IsRequired().HasMaxLength(ShippingHubConsts.ClientOrderCodeMaxLength);
            b.Property(x => x.ProviderTrackingCode).HasMaxLength(ShippingHubConsts.ProviderTrackingCodeMaxLength);
            b.Property(x => x.Status).IsRequired();
            // `int NOT NULL` — G2 (`D-516` (2)): CHECK BR-004 dựa vào cột này.
            b.Property(x => x.StatusSource).IsRequired();
            b.Property(x => x.PendingConfirmStatus);
            b.Property(x => x.ProviderStatusCode).HasMaxLength(ShippingHubConsts.ProviderStatusCodeMaxLength);
            b.Property(x => x.ReconcileAttemptCount).IsRequired();
            b.Property(x => x.SubmitAttemptCount).IsRequired();

            b.Property(x => x.CodAmount).IsRequired().HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.CodCurrency).IsRequired().HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            // Nullable — G3 (`D-516` (1)): cấm mặc định 0 cho dòng chưa có phí hãng.
            b.Property(x => x.ShippingFee).HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.ShippingFeeCurrency).HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            b.Property(x => x.EstimatedShippingFee).HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);

            // Snapshot giao hàng (G1) — tất cả nullable, PII (nợ ẩn danh ADDR-004).
            b.Property(x => x.RecipientName).HasMaxLength(ShippingHubConsts.RecipientNameMaxLength);
            b.Property(x => x.RecipientPhone).HasMaxLength(ShippingHubConsts.RecipientPhoneMaxLength);
            b.Property(x => x.DeliveryTinhCode).HasMaxLength(ShippingHubConsts.DeliveryCodeMaxLength);
            b.Property(x => x.DeliveryHuyenCode).HasMaxLength(ShippingHubConsts.DeliveryCodeMaxLength);
            b.Property(x => x.DeliveryXaCode).HasMaxLength(ShippingHubConsts.DeliveryCodeMaxLength);
            b.Property(x => x.DeliveryTenTinh).HasMaxLength(ShippingHubConsts.DeliveryNameMaxLength);
            b.Property(x => x.DeliveryTenHuyen).HasMaxLength(ShippingHubConsts.DeliveryNameMaxLength);
            b.Property(x => x.DeliveryTenXa).HasMaxLength(ShippingHubConsts.DeliveryNameMaxLength);
            b.Property(x => x.DeliverySoNhaDuong).HasMaxLength(ShippingHubConsts.DeliverySoNhaDuongMaxLength);
            b.Property(x => x.DeliveryDiaChiDayDu).HasMaxLength(ShippingHubConsts.DeliveryDiaChiDayDuMaxLength);

            b.Property(x => x.FailureCode).HasMaxLength(ShippingHubConsts.FailureCodeMaxLength);
            b.Property(x => x.FailureReason).HasMaxLength(ShippingHubConsts.FailureReasonMaxLength);
            b.Property(x => x.CreatedAtUtc).IsRequired();

            // 🚨 `xmin` của PostgreSQL — concurrency token, KHÔNG tạo cột thật (khuôn Notification/Promotions).
            b.Property(x => x.RowVersion).IsRowVersion();

            // ── 3 unique NND (BR-003/004, D-109, tra webhook) ──
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.ClientOrderCode })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxShipmentClientOrderCode);
            b.HasIndex(x => new { x.TenantId, x.OrderId, x.Generation })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxShipmentOrderGeneration);
            // PHẢI partial: NND coi NULL bằng nhau trên mọi cột, mà mọi Shipment chưa Created có mã = NULL (F11).
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.ProviderTrackingCode })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter("\"ProviderTrackingCode\" IS NOT NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxShipmentTrackingCode);

            // ── 5 index thường (SRS §5.2 / shp-002 §5.2) ──
            b.HasIndex(x => new { x.TenantId, x.Status, x.SubmitAttemptCount })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentStatusSubmitAttemptCount);
            b.HasIndex(x => new { x.TenantId, x.OrderId })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentOrder);
            b.HasIndex(x => new { x.TenantId, x.Status, x.SlaDueAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentStatusSlaDue);
            // 🚨 Hai index CÙNG tập cột (một thường, một partial): PHẢI dùng overload có TÊN — `HasIndex(expr)` không tên
            // gộp cả hai vào một index (index thường biến mất im lặng; phát hiện khi đọc migration N236).
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.LastReconciledAtUtc },
                    ShippingHubConsts.IndexNames.IxShipmentLastReconciled)
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentLastReconciled);
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.LastReconciledAtUtc },
                    ShippingHubConsts.IndexNames.IxShipmentLastReconciledPending)
                .HasFilter("\"PendingConfirmStatus\" IS NOT NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentLastReconciledPending);
            // SHP-003 (D-125): đọc sổ COD theo kỳ — lọc hãng + nửa khoảng ConfirmedAtUtc, keyset (ConfirmedAtUtc, Id) đi thẳng trên index.
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.ConfirmedAtUtc, x.Id })
                .HasFilter($"\"Status\" = {(int)ShipmentStatus.Delivered} AND \"ConfirmedAtUtc\" IS NOT NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentConfirmedDelivered);
            // D-567 (W32-2): cổng đọc mốc giao cho báo cáo không lọc hãng ⇒ index COD ở trên (dẫn đầu ProviderCode) không phục vụ được.
            b.HasIndex(x => new { x.TenantId, x.ConfirmedAtUtc, x.Id })
                .HasFilter($"\"Status\" = {(int)ShipmentStatus.Delivered}")
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentDeliveredByConfirmedAt);
            b.HasIndex(x => new { x.TenantId, x.ProviderDeliveredAtUtc })
                .HasFilter($"\"Status\" = {(int)ShipmentStatus.Delivered} AND \"ProviderDeliveredAtUtc\" IS NOT NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentDeliveredByProviderAt);

            // ── CHECK đích danh (số thật của ShipmentStatus: Created 0, Delivered 7, Returned 8, Cancelled 9, Draft 10, Submitting 11, SubmitFailed 12) ──
            b.ToTable(t =>
            {
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentGeneration, "\"Generation\" >= 1");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentClientOrderCode, "\"ClientOrderCode\" <> ''");
                // Created (= 0) ⇒ bắt buộc có mã hãng. Dòng SubmitFailed nhánh S11 giữ NULL dù attempt có mã (D-517 (3)).
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentCreatedTrackingCode,
                    "\"Status\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL");
                // NULL ⇒ thoả (CHECK PostgreSQL chỉ từ chối khi biểu thức FALSE). EstimatedShippingFee >= 0: shp-001 §5.2.
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentTienKhongAm,
                    "\"CodAmount\" >= 0 AND \"ShippingFee\" >= 0 AND \"EstimatedShippingFee\" >= 0");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentCodCurrency, "\"CodCurrency\" ~ '^[A-Z]{3}$'");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentShippingFeeCurrency, "\"ShippingFeeCurrency\" ~ '^[A-Z]{3}$'");
                // G3: mọi trạng thái do hãng xác nhận (0–8) BẮT BUỘC có phí + tiền tệ; miễn Cancelled 9 / Draft 10 / Submitting 11 / SubmitFailed 12.
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentPhiKhiCoTrangThaiHang,
                    "\"Status\" IN (9, 10, 11, 12) OR (\"ShippingFee\" IS NOT NULL AND \"ShippingFeeCurrency\" IS NOT NULL)");
                // BR-004 (shp-002): Delivered 7 / Returned 8 chỉ khi có ConfirmedAtUtc VÀ StatusSource = Reconciliation (1); Command (4) không vào được.
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentBr004,
                    "(\"Status\" NOT IN (7, 8)) OR (\"ConfirmedAtUtc\" IS NOT NULL AND \"StatusSource\" = 1)");
                // D-567: mốc giao chỉ có ở vận đơn Delivered và không sau lúc xác nhận (ConfirmedAtUtc khác NULL nhờ BR-004 ở trên).
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentProviderDeliveredAt,
                    $"\"ProviderDeliveredAtUtc\" IS NULL OR (\"Status\" = {(int)ShipmentStatus.Delivered} AND \"ProviderDeliveredAtUtc\" <= \"ConfirmedAtUtc\")");
            });
        });

        builder.Entity<ShipmentCreateAttempt>(b =>
        {
            b.ToTable(BangAttempt);
            b.ConfigureByConvention();

            b.Property(x => x.AttemptNo).IsRequired();
            b.Property(x => x.ClientOrderCode).IsRequired().HasMaxLength(ShippingHubConsts.ClientOrderCodeMaxLength);
            b.Property(x => x.Result).IsRequired();
            b.Property(x => x.ProviderTrackingCode).HasMaxLength(ShippingHubConsts.ProviderTrackingCodeMaxLength);
            b.Property(x => x.FailureCode).HasMaxLength(ShippingHubConsts.FailureCodeMaxLength);
            b.Property(x => x.FailureMessage).HasMaxLength(ShippingHubConsts.FailureMessageMaxLength);
            b.Property(x => x.RequestPayloadHash).IsRequired().HasMaxLength(ShippingHubConsts.PayloadHashLength).IsFixedLength();
            b.Property(x => x.DurationMs).IsRequired();
            b.Property(x => x.CorrelationId).HasMaxLength(ShippingHubConsts.CorrelationIdMaxLength);
            b.Property(x => x.OccurredAtUtc).IsRequired();
            b.Property(x => x.RowVersion).IsRowVersion();

            // FK TRONG module (B1) — Restrict; EF tự sinh `IX_ShpShipmentCreateAttempts_ShipmentId`.
            b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.AttemptNo })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxAttemptShipmentAttemptNo);
            // Hàng rào DB thứ hai cho BR-004: chỉ MỘT lần `Created` (= 0) cho mỗi vận đơn.
            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.Result })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter("\"Result\" = 0")
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxAttemptShipmentCreated);
            b.HasIndex(x => new { x.TenantId, x.ClientOrderCode })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxAttemptClientOrderCode);

            b.ToTable(t =>
            {
                // attempt Created (= 0) bắt buộc có mã; attempt khác được NULL hoặc có mã (S11, DuplicateIgnored) — D-517 (2).
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.AttemptCreatedTrackingCode,
                    "\"Result\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL");
                // Cancelled (= 4) ⇒ AttemptNo = 0; các kết cục còn lại ⇒ ≥ 1.
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.AttemptNoByResult,
                    "(\"Result\" = 4 AND \"AttemptNo\" = 0) OR (\"Result\" <> 4 AND \"AttemptNo\" >= 1)");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.AttemptPayloadHash, "\"RequestPayloadHash\" ~ '^[0-9a-f]{64}$'");
            });
        });

        // ───────────────────────── SHP-002 (W21-2b) ─────────────────────────

        // ⭐ Sổ theo dõi APPEND-ONLY (BR-005). Trigger `TR_ShpShipmentEvents_AppendOnly`/`_NoTruncate` do SQL thô trong migration (ngoài model).
        builder.Entity<ShipmentEvent>(b =>
        {
            b.ToTable(BangShipmentEvent);
            b.ConfigureByConvention();

            b.Property(x => x.ProviderCode).IsRequired().HasMaxLength(ShippingHubConsts.ProviderCodeMaxLength);
            b.Property(x => x.ProviderEventId).IsRequired().HasMaxLength(ShippingHubConsts.ProviderEventIdMaxLength);
            b.Property(x => x.ProviderTrackingCode).HasMaxLength(ShippingHubConsts.ProviderTrackingCodeMaxLength);
            b.Property(x => x.ProviderStatusCode).HasMaxLength(ShippingHubConsts.ProviderStatusCodeMaxLength);
            b.Property(x => x.MappedStatus);
            b.Property(x => x.ProviderOccurredAtUtc);
            b.Property(x => x.ReceivedAtUtc).IsRequired();
            b.Property(x => x.ProcessedAtUtc);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.AttemptCount).IsRequired();
            b.Property(x => x.PayloadHash).IsRequired().HasMaxLength(ShippingHubConsts.PayloadHashLength).IsFixedLength();
            b.Property(x => x.PayloadHashVersion).IsRequired();
            b.Property(x => x.RawPayloadMasked).IsRequired();
            b.Property(x => x.SourceIp).HasMaxLength(ShippingHubConsts.SourceIpMaxLength);
            b.Property(x => x.FailureCode).HasMaxLength(ShippingHubConsts.FailureCodeMaxLength);
            b.Property(x => x.CorrelationId).HasMaxLength(ShippingHubConsts.CorrelationIdMaxLength);
            // 🚨 `xmin` — chống hai luồng cùng xử lý một sự kiện; KHÔNG tạo cột thật (cột hệ thống nằm ngoài `to_jsonb(NEW)` của trigger).
            b.Property(x => x.RowVersion).IsRowVersion();

            // Khoá chống trùng tầng transport (D3): B1 bắt `23505` THEO TÊN này (`LaTrungTheoTen`).
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.ProviderEventId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxShipmentEventProviderEventId);

            b.HasIndex(x => new { x.TenantId, x.Status, x.ReceivedAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentEventStatusReceived);
            b.HasIndex(x => new { x.TenantId, x.ProviderTrackingCode, x.ProviderOccurredAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentEventTrackingOccurred);
            b.HasIndex(x => x.PayloadHash)
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxShipmentEventPayloadHash);

            b.ToTable(t =>
            {
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.ShipmentEventPayloadHash, "\"PayloadHash\" ~ '^[0-9a-f]{64}$'");
            });
        });

        builder.Entity<CarrierStatusMapping>(b =>
        {
            b.ToTable(BangStatusMapping);
            b.ConfigureByConvention();

            b.Property(x => x.ProviderCode).IsRequired().HasMaxLength(ShippingHubConsts.ProviderCodeMaxLength);
            b.Property(x => x.ProviderStatusCode).IsRequired().HasMaxLength(ShippingHubConsts.ProviderStatusCodeMaxLength);
            b.Property(x => x.InternalStatus).IsRequired();
            b.Property(x => x.IsConfirmedByCarrier).IsRequired();
            b.Property(x => x.Note).HasMaxLength(ShippingHubConsts.StatusMappingNoteMaxLength);
            b.Property(x => x.EffectiveFrom).IsRequired().HasColumnType("date");
            b.Property(x => x.EffectiveTo).HasColumnType("date");
            b.Property(x => x.ApprovedBy);
            b.Property(x => x.ApprovedAtUtc);

            // `TenantId` NULL = dòng dùng chung của hãng ⇒ BẮT BUỘC NND (D3/M7).
            b.HasIndex(x => new { x.TenantId, x.ProviderCode, x.ProviderStatusCode, x.EffectiveFrom })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCarrierStatusMappingWindow);
        });

        builder.Entity<ShipmentDiscrepancy>(b =>
        {
            b.ToTable(BangDiscrepancy);
            b.ConfigureByConvention();

            b.Property(x => x.ShipmentId).IsRequired();
            b.Property(x => x.RunId).IsRequired().HasMaxLength(ShippingHubConsts.RunIdMaxLength);
            b.Property(x => x.Kind).IsRequired();
            b.Property(x => x.ExpectedStatus).IsRequired();
            // Nullable (D-544 Q4): `null` = hãng không báo / không ánh xạ được — cấm giá trị giả.
            b.Property(x => x.ActualStatus);
            b.Property(x => x.ExpectedAmount).HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.ActualAmount).HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.Currency).HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            // D-544 Q5: loại tiền RIÊNG cho `ActualAmount` (không mượn `Currency`).
            b.Property(x => x.ActualCurrency).HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            b.Property(x => x.DetectedAtUtc).IsRequired();
            b.Property(x => x.LastSeenAtUtc).IsRequired();
            b.Property(x => x.ResolvedAtUtc);
            b.Property(x => x.ResolutionNote).HasMaxLength(ShippingHubConsts.ResolutionNoteMaxLength);

            // FK TRONG module (B1/D-536 AQ4) — Restrict; EF tự sinh `IX_ShpDiscrepancies_ShipmentId`.
            b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.Kind, x.RunId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxDiscrepancyRun);
            // Một lệch MỞ cho mỗi (vận đơn, loại): partial theo `ResolvedAtUtc IS NULL`.
            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.Kind })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter("\"ResolvedAtUtc\" IS NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxDiscrepancyOpen);
            b.HasIndex(x => new { x.TenantId, x.ResolvedAtUtc, x.DetectedAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxDiscrepancyResolvedDetected);

            // D-544 Q4/Q5 + D-545 Q13 (W21-2d0): đúng 3 CHECK, SQL theo chữ D-544; số `Kind` dựng từ enum (không gõ tay).
            b.ToTable(t =>
            {
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.DiscrepancyActualStatus,
                    $"\"ActualStatus\" IS NOT NULL OR \"Kind\" NOT IN ({(int)ShipmentDiscrepancyKind.StatusMismatch}, {(int)ShipmentDiscrepancyKind.WebhookOnly})");
                // NULL thoả (regex trên NULL ⇒ NULL ⇒ CHECK không vi phạm) — khuôn `ShippingFeeCurrency`; "ActualAmount ⇒ ActualCurrency" do CHECK kế tiếp bảo đảm.
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.DiscrepancyActualCurrency, "\"ActualCurrency\" ~ '^[A-Z]{3}$'");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.DiscrepancyActualAmountCurrency,
                    "\"ActualAmount\" IS NULL OR \"ActualCurrency\" IS NOT NULL");
            });
        });

        // ───────────────────────── SHP-003 (W28-2a) — số trạng thái trong bộ lọc/CHECK dựng từ enum, không gõ tay ─────────────────────────

        builder.Entity<ShipmentCodAdjustment>(b =>
        {
            b.ToTable(BangCodAdjustment);
            b.ConfigureByConvention();

            b.Property(x => x.ShipmentId).IsRequired();
            b.Property(x => x.AttemptNo).IsRequired();
            b.Property(x => x.OldCodAmount).IsRequired().HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.NewCodAmount).IsRequired().HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            b.Property(x => x.Reason).IsRequired().HasMaxLength(ShippingHubConsts.ReasonMaxLength);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.RequiresOtp).IsRequired();
            b.Property(x => x.OtpAttemptCount).IsRequired();
            b.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(ShippingHubConsts.IdempotencyKeyMaxLength);
            b.Property(x => x.PayloadHash).IsRequired().HasMaxLength(ShippingHubConsts.PayloadHashLength).IsFixedLength();
            b.Property(x => x.ProviderRequestRef).HasMaxLength(ShippingHubConsts.ProviderRequestRefMaxLength);
            b.Property(x => x.FailureCode).HasMaxLength(ShippingHubConsts.FailureCodeMaxLength);
            b.Property(x => x.FailureReason).HasMaxLength(ShippingHubConsts.FailureReasonMaxLength);
            b.Property(x => x.RequestedBy).IsRequired();
            b.Property(x => x.RequestedAtUtc).IsRequired();
            b.Property(x => x.CorrelationId).HasMaxLength(ShippingHubConsts.CorrelationIdMaxLength);
            b.Property(x => x.RowVersion).IsRowVersion(); // `xmin` — không tạo cột thật

            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.AttemptNo })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCodAdjustmentAttemptNo);
            b.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCodAdjustmentIdempotencyKey);
            // BR-22: tối đa MỘT yêu cầu chưa hấp thụ mỗi vận đơn — tập trạng thái lấy từ máy trạng thái.
            b.HasIndex(x => new { x.TenantId, x.ShipmentId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter($"\"Status\" IN ({string.Join(", ", CodAdjustmentStateMachine.OpenStatuses.Select(s => (int)s))})")
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCodAdjustmentOpen);
            b.HasIndex(x => new { x.TenantId, x.Status, x.RequestedAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxCodAdjustmentStatusRequested);
            b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.RequestedAtUtc })
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxCodAdjustmentShipmentRequested);

            var trangThaiOtp = $"\"Status\" NOT IN ({(int)CodAdjustmentStatus.OtpSent}, {(int)CodAdjustmentStatus.OtpFailed})";
            b.ToTable(t =>
            {
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentTienKhongAm, "\"NewCodAmount\" >= 0 AND \"OldCodAmount\" >= 0");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentCurrency, "\"Currency\" ~ '^[A-Z]{3}$'");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentOtpSentAt, $"{trangThaiOtp} OR \"OtpSentAtUtc\" IS NOT NULL");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentOtpRequiresOtp, $"{trangThaiOtp} OR \"RequiresOtp\"");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentReason, $"length(btrim(\"Reason\")) >= {ShippingHubConsts.ReasonMinLength}");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodAdjustmentConfirmedAt,
                    $"\"Status\" <> {(int)CodAdjustmentStatus.Confirmed} OR \"ConfirmedAtUtc\" IS NOT NULL");
            });
        });

        builder.Entity<ShipmentCodRecord>(b =>
        {
            b.ToTable(BangCodRecord);
            b.ConfigureByConvention();

            b.Property(x => x.ShipmentId).IsRequired();
            b.Property(x => x.OrderId).IsRequired();
            b.Property(x => x.Amount).IsRequired().HasPrecision(ShippingHubConsts.MoneyPrecision, ShippingHubConsts.MoneyScale);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(ShippingHubConsts.CurrencyCodeLength).IsFixedLength();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.ReconciledByRunId).HasMaxLength(ShippingHubConsts.ReconciledByRunIdMaxLength);
            b.Property(x => x.RowVersion).IsRowVersion(); // `xmin` — không tạo cột thật

            // Hai index CÙNG tập cột (unique + partial thường) ⇒ PHẢI dùng overload có TÊN, nếu không EF gộp làm một (bài học N236).
            b.HasIndex(x => new { x.TenantId, x.ShipmentId }, ShippingHubConsts.IndexNames.UxCodRecordShipment)
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(ShippingHubConsts.IndexNames.UxCodRecordShipment);
            b.HasIndex(x => new { x.TenantId, x.ShipmentId }, ShippingHubConsts.IndexNames.IxCodRecordPendingMatched)
                .HasFilter($"\"Status\" = {(int)ShipmentCodRecordStatus.Pending} AND \"ReconLineId\" IS NOT NULL")
                .HasDatabaseName(ShippingHubConsts.IndexNames.IxCodRecordPendingMatched);

            b.ToTable(t =>
            {
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodRecordAmountKhongAm, "\"Amount\" >= 0");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodRecordCollectedAt,
                    $"\"Status\" <> {(int)ShipmentCodRecordStatus.Collected} OR \"CollectedAtUtc\" IS NOT NULL");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodRecordReconPair, "(\"ReconLineId\" IS NULL) = (\"ReconMatchedAtUtc\" IS NULL)");
                t.HasCheckConstraint(ShippingHubConsts.CheckNames.CodRecordReconLine,
                    $"\"Status\" NOT IN ({(int)ShipmentCodRecordStatus.Collected}, {(int)ShipmentCodRecordStatus.Remitted}, {(int)ShipmentCodRecordStatus.Reconciled}) OR \"ReconLineId\" IS NOT NULL");
            });
        });
    }
}

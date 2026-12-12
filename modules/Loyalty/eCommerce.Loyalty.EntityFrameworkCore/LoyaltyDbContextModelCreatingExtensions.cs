using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace eCommerce.Loyalty.EntityFrameworkCore;

/// <summary>
/// Mapping **7 bảng `Loy*`** của `LOY-001` (`LOY-001-arch` §4, SRS §5.2) — gọi **MỘT LẦN** từ
/// `eCommerceDbContext.OnModelCreating` (cạnh `ConfigurePromotions`).
///
/// 🚨 Những thứ EF **không** mô hình hoá được nằm ở **SQL thô** trong migration `Added_Loyalty_Points`:
/// `EXCLUDE USING gist` (`EX_LoyProgramRules_Tenant_Window`), function + trigger `LoyLedgerEntries_AppendOnly`,
/// `CREATE EXTENSION btree_gist`, và `NULLS NOT DISTINCT` của 2 unique index có bộ lọc.
/// Điểm `numeric(18,2)`, `EarningRate numeric(18,6)`, thời điểm `timestamptz`, enum lưu `int` + `CHECK` (`D-17`).
/// </summary>
public static class LoyaltyDbContextModelCreatingExtensions
{
    public const string BangAccount = "LoyAccounts";
    public const string BangLedger = "LoyLedgerEntries";
    public const string BangCreditLot = "LoyCreditLots";
    public const string BangRedemption = "LoyRedemptions";
    public const string BangConsumption = "LoyConsumptions";
    public const string BangProgramRule = "LoyProgramRules";
    public const string BangAdjustment = "LoyAdjustmentRequests";

    // 🚨 Tên index/constraint ĐÍCH DANH (test bất biến liệt kê đích danh, M8). Tất cả ≤ 63 byte.
    public const string UxAccountTenantCustomer = "UX_LoyAccounts_TenantId_CustomerId";
    public const string UxLedgerReference = "UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType";
    public const string IxLedgerAccountOccurred = "IX_LoyLedgerEntries_TenantId_AccountId_OccurredAtUtc";
    public const string UxCreditLotSource = "UX_LoyCreditLots_SourceLedgerEntryId";
    public const string IxCreditLotExpiry = "IX_LoyCreditLots_TenantId_ExpiresAtUtc_Remaining";
    public const string IxCreditLotFifo = "IX_LoyCreditLots_AccountId_Fifo";
    public const string UxRedemptionIdempotency = "UX_LoyRedemptions_TenantId_IdempotencyKey";
    public const string UxRedemptionOrder = LoyaltyConsts.IndexNames.UxRedemptionOrder;
    public const string UxRedemptionRetailBill = "UX_LoyRedemptions_TenantId_RetailBillId";
    public const string IxRedemptionOrphan = "IX_LoyRedemptions_Orphan";
    public const string UxConsumptionLot = "UX_LoyConsumptions_RedemptionId_CreditLotId";
    public const string ExProgramRuleWindow = "EX_LoyProgramRules_Tenant_Window";
    public const string IxAdjustmentStatus = "IX_LoyAdjustmentRequests_TenantId_Status_CreationTime";
    public const string UxAdjustmentTicket = LoyaltyConsts.IndexNames.UxAdjustmentTicket;

    /// <summary>
    /// Khoá annotation của Npgsql cho `NULLS NOT DISTINCT` (= `NpgsqlAnnotationNames.NullsDistinct`, tương đương
    /// `IndexBuilder.AreNullsDistinct(false)`). Dùng khoá chuỗi để project module không phải tham chiếu provider Npgsql
    /// (giữ module trung lập provider — khuôn `HasColumnType("jsonb")` của Promotions); sai khoá ⇒ migration KHÔNG có
    /// `NULLS NOT DISTINCT` và test bất biến (`pg_index.indnullsnotdistinct`) đỏ.
    /// </summary>
    public const string NullsDistinctAnnotation = "Npgsql:NullsDistinct";

    public static void ConfigureLoyalty(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<LoyaltyAccount>(b =>
        {
            b.ToTable(BangAccount);
            b.ConfigureByConvention();

            b.Property(x => x.Status).IsRequired();
            // Token đồng thời = `ConcurrencyStamp` của ABP (D-498), không có cột RowVersion.

            // Unique (TenantId, CustomerId) — `NULLS NOT DISTINCT` (D3/M7): TenantId NULL (host) vẫn bị chặn trùng.
            b.HasIndex(x => new { x.TenantId, x.CustomerId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(UxAccountTenantCustomer);

            b.ToTable(t => t.HasCheckConstraint("CK_LoyAccounts_Status", "\"Status\" IN (0, 1, 2)"));
        });

        builder.Entity<LoyaltyPointLedgerEntry>(b =>
        {
            b.ToTable(BangLedger);
            b.ConfigureByConvention();

            b.Property(x => x.EntryType).IsRequired();
            b.Property(x => x.AmountDelta).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.BalanceAfter).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.ReferenceType).IsRequired().HasMaxLength(LoyaltyConsts.ReferenceTypeToiDa);
            b.Property(x => x.ReferenceId).IsRequired().HasMaxLength(LoyaltyConsts.ReferenceIdToiDa);
            b.Property(x => x.Note).HasMaxLength(LoyaltyConsts.NoteToiDa);

            b.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId, x.EntryType })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(UxLedgerReference);
            b.HasIndex(x => new { x.TenantId, x.AccountId, x.OccurredAtUtc })
                .HasDatabaseName(IxLedgerAccountOccurred);

            b.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LoyLedgerEntries_EntryType", "\"EntryType\" IN (0, 1, 2, 3, 4, 5)");
                // Earn(0)/VoidRedeem(2) > 0 · Redeem(1)/Expire(4) < 0 · Reversal(3) <= 0 · Adjust(5) <> 0 (SRS §3).
                t.HasCheckConstraint("CK_LoyLedgerEntries_Sign",
                    "(\"EntryType\" IN (0, 2) AND \"AmountDelta\" > 0) "
                    + "OR (\"EntryType\" IN (1, 4) AND \"AmountDelta\" < 0) "
                    + "OR (\"EntryType\" = 3 AND \"AmountDelta\" <= 0) "
                    + "OR (\"EntryType\" = 5 AND \"AmountDelta\" <> 0)");
            });
        });

        builder.Entity<LoyaltyPointCreditLot>(b =>
        {
            b.ToTable(BangCreditLot);
            b.ConfigureByConvention();

            b.Property(x => x.OriginalAmount).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.RemainingAmount).HasPrecision(18, LoyaltyConsts.PointScale);

            // `xmin` của PostgreSQL — token đồng thời dạng cột bóng, KHÔNG tạo cột thật (Npgsql bỏ qua cột hệ thống khi sinh DDL).
            b.Property<uint>("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

            b.HasIndex(x => x.SourceLedgerEntryId).IsUnique().HasDatabaseName(UxCreditLotSource);
            b.HasIndex(x => new { x.TenantId, x.ExpiresAtUtc, x.RemainingAmount }).HasDatabaseName(IxCreditLotExpiry);
            b.HasIndex(x => new { x.AccountId, x.ExpiresAtUtc, x.EarnedAtUtc, x.Id })
                .HasFilter("\"RemainingAmount\" > 0")
                .HasDatabaseName(IxCreditLotFifo);

            b.ToTable(t => t.HasCheckConstraint("CK_LoyCreditLots_Amount",
                "\"OriginalAmount\" > 0 AND \"RemainingAmount\" >= 0 AND \"RemainingAmount\" <= \"OriginalAmount\""));
        });

        builder.Entity<LoyaltyRedemption>(b =>
        {
            b.ToTable(BangRedemption);
            b.ConfigureByConvention();

            b.Property(x => x.Amount).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.BalanceAfter).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(LoyaltyConsts.IdempotencyKeyToiDa);
            b.Property(x => x.VoidReason).HasMaxLength(LoyaltyConsts.ReasonToiDa);

            b.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(UxRedemptionIdempotency);
            // 2 unique có bộ lọc: `NULLS NOT DISTINCT` kiểm lại trong SQL migration sinh ra (thiếu ⇒ SQL thô).
            b.HasIndex(x => new { x.TenantId, x.OrderId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter("\"OrderId\" IS NOT NULL")
                .HasDatabaseName(UxRedemptionOrder);
            b.HasIndex(x => new { x.TenantId, x.RetailBillId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasFilter("\"RetailBillId\" IS NOT NULL")
                .HasDatabaseName(UxRedemptionRetailBill);
            // Job quét lô tiêu mồ côi (`D-164`): chỉ lô `Applied` của Sales chưa được chứng minh đơn tồn tại.
            b.HasIndex(x => new { x.TenantId, x.AppliedAtUtc })
                .HasFilter("\"Status\" = 1 AND \"OrderId\" IS NOT NULL AND \"OrphanCheckedAtUtc\" IS NULL")
                .HasDatabaseName(IxRedemptionOrphan);

            b.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LoyRedemptions_Status", "\"Status\" IN (0, 1, 2, 3)");
                t.HasCheckConstraint("CK_LoyRedemptions_Amount", "\"Amount\" > 0");
                t.HasCheckConstraint("CK_LoyRedemptions_MotNguon", "NOT (\"OrderId\" IS NOT NULL AND \"RetailBillId\" IS NOT NULL)");
            });
        });

        builder.Entity<LoyaltyPointConsumption>(b =>
        {
            b.ToTable(BangConsumption);
            b.ConfigureByConvention();

            b.Property(x => x.Amount).HasPrecision(18, LoyaltyConsts.PointScale);

            b.HasIndex(x => new { x.RedemptionId, x.CreditLotId }).IsUnique().HasDatabaseName(UxConsumptionLot);

            b.ToTable(t => t.HasCheckConstraint("CK_LoyConsumptions_Amount", "\"Amount\" > 0"));
        });

        builder.Entity<LoyaltyProgramRule>(b =>
        {
            b.ToTable(BangProgramRule);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(LoyaltyConsts.RuleNameToiDa);
            b.Property(x => x.EarningRate).HasPrecision(18, 6);
            b.Property(x => x.MinRedeemAmount).HasPrecision(18, LoyaltyConsts.PointScale);

            b.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LoyProgramRules_Window", "\"EffectiveTo\" IS NULL OR \"EffectiveTo\" > \"EffectiveFrom\"");
                t.HasCheckConstraint("CK_LoyProgramRules_Values",
                    "\"EarningRate\" >= 0 AND \"MinRedeemAmount\" >= 0 "
                    + "AND \"MaxRedeemPercentOfOrder\" BETWEEN 0 AND 100 "
                    + "AND (\"PointExpiryDays\" IS NULL OR \"PointExpiryDays\" > 0)");
            });
        });

        builder.Entity<LoyaltyAdjustmentRequest>(b =>
        {
            b.ToTable(BangAdjustment);
            b.ConfigureByConvention();

            b.Property(x => x.Amount).HasPrecision(18, LoyaltyConsts.PointScale);
            b.Property(x => x.Reason).IsRequired().HasMaxLength(LoyaltyConsts.ReasonToiDa);
            b.Property(x => x.TicketId).IsRequired().HasMaxLength(LoyaltyConsts.TicketIdToiDa);
            b.Property(x => x.Status).IsRequired();

            // Thời điểm tạo yêu cầu = `CreationTime` (D-497 Q2) — không có cột `RequestedAtUtc`/`CreatedAtUtc`.
            b.HasIndex(x => new { x.TenantId, x.Status, x.CreationTime }).HasDatabaseName(IxAdjustmentStatus);

            // Unique ticket KHÔNG HẠN (`D-503` Q2): `CustomerId`/`TicketId` NOT NULL, chỉ `TenantId` có thể NULL (host) ⇒ BẮT BUỘC `NULLS NOT DISTINCT` (D3/M7).
            b.HasIndex(x => new { x.TenantId, x.CustomerId, x.TicketId })
                .IsUnique()
                .HasAnnotation(NullsDistinctAnnotation, false)
                .HasDatabaseName(UxAdjustmentTicket);

            b.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LoyAdjustmentRequests_Amount", "\"Amount\" <> 0");
                t.HasCheckConstraint("CK_LoyAdjustmentRequests_Status", "\"Status\" IN (0, 1, 2, 3, 4)");
            });
        });
    }
}

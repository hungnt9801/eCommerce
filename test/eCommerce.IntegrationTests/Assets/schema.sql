CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE TABLE "CatProducts" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(512) NOT NULL,
    "Slug" character varying(512),
    "Description" text,
    "BrandId" uuid,
    "IsPublished" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProducts" PRIMARY KEY ("Id")
);

CREATE TABLE "ChnChannelListings" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelShopId" uuid NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "ProductVariantId" uuid NOT NULL,
    "InternalSku" character varying(64) NOT NULL,
    "ExternalItemId" character varying(64),
    "ExternalSku" character varying(64),
    "ChannelPrice" numeric(18,4),
    "AllottedQuantity" integer,
    "Status" integer NOT NULL,
    "LastSyncError" character varying(2048),
    "LastSyncedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ChnChannelListings" PRIMARY KEY ("Id")
);

CREATE TABLE "ChnChannels" (
    "Id" uuid NOT NULL,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "Type" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "HoldsInventory" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ChnChannels" PRIMARY KEY ("Id")
);

CREATE TABLE "ChnChannelShops" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelCode" character varying(32) NOT NULL,
    "ExternalShopId" character varying(64) NOT NULL,
    "ShopName" character varying(256) NOT NULL,
    "Region" character varying(16),
    "AccessTokenEncrypted" text,
    "RefreshTokenEncrypted" text,
    "AccessTokenExpiresAtUtc" timestamp with time zone,
    "RefreshTokenExpiresAtUtc" timestamp with time zone,
    "AuthorizationExpiresAtUtc" timestamp with time zone,
    "LastSyncedAtUtc" timestamp with time zone,
    "IsActive" boolean NOT NULL,
    "PushStatus" character varying(32),
    "LastError" character varying(2048),
    "SyncIntervalSeconds" integer,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ChnChannelShops" PRIMARY KEY ("Id")
);

CREATE TABLE "InvItems" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "OnHand" integer NOT NULL,
    "Reserved" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvItems" PRIMARY KEY ("Id")
);

CREATE TABLE "InvStockLedger" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "MovementType" integer NOT NULL,
    "QuantityDelta" integer NOT NULL,
    "BalanceAfter" integer NOT NULL,
    "ReferenceType" character varying(64),
    "ReferenceId" character varying(128),
    "ChannelCode" character varying(32),
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "Note" character varying(2048),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockLedger" PRIMARY KEY ("Id")
);

CREATE TABLE "OrdOrders" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Number" character varying(64) NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "ChannelShopId" uuid,
    "ExternalOrderId" character varying(64),
    "CustomerId" uuid,
    "Status" integer NOT NULL,
    "PaymentStatus" integer NOT NULL,
    "Currency" character varying(8) NOT NULL,
    "Subtotal" numeric(18,4) NOT NULL,
    "DiscountTotal" numeric(18,4) NOT NULL,
    "TaxTotal" numeric(18,4) NOT NULL,
    "ShippingTotal" numeric(18,4) NOT NULL,
    "GrandTotal" numeric(18,4) NOT NULL,
    "ChannelFeeAmount" numeric(18,4),
    "Note" character varying(2048),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdOrders" PRIMARY KEY ("Id")
);

CREATE TABLE "PayTransactions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProviderCode" character varying(32) NOT NULL,
    "OrderId" uuid,
    "MerchantReference" character varying(64) NOT NULL,
    "ProviderTransactionId" character varying(128),
    "Amount" numeric(18,4) NOT NULL,
    "Currency" character varying(8) NOT NULL,
    "Status" integer NOT NULL,
    "PaidAtUtc" timestamp with time zone,
    "RefundedAmount" numeric(18,4) NOT NULL,
    "LastWebhookPayload" text,
    "FailureReason" character varying(2000),
    "WebhookReceivedCount" integer NOT NULL,
    "IdempotencyKey" character varying(256),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PayTransactions" PRIMARY KEY ("Id")
);

CREATE TABLE "CatProductVariants" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Barcode" character varying(64),
    "Price" numeric(18,4) NOT NULL,
    "CompareAtPrice" numeric(18,4),
    "WeightInGrams" integer,
    "IsActive" boolean NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductVariants" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductVariants_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE CASCADE
);

CREATE TABLE "OrdOrderLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "OrderId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "ProductVariantId" uuid,
    "ExternalLineId" character varying(64),
    "Quantity" integer NOT NULL,
    "UnitPrice" numeric(18,4) NOT NULL,
    "DiscountAmount" numeric(18,4) NOT NULL,
    "TaxAmount" numeric(18,4) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdOrderLines" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OrdOrderLines_OrdOrders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "OrdOrders" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_CatProducts_TenantId_Code" ON "CatProducts" ("TenantId", "Code");

CREATE INDEX "IX_CatProductVariants_ProductId" ON "CatProductVariants" ("ProductId");

CREATE UNIQUE INDEX "IX_CatProductVariants_TenantId_Sku" ON "CatProductVariants" ("TenantId", "Sku");

CREATE INDEX "IX_ChnChannelListings_ChannelShopId_ExternalItemId" ON "ChnChannelListings" ("ChannelShopId", "ExternalItemId");

CREATE UNIQUE INDEX "IX_ChnChannelListings_TenantId_ChannelShopId_ProductVariantId" ON "ChnChannelListings" ("TenantId", "ChannelShopId", "ProductVariantId");

CREATE UNIQUE INDEX "IX_ChnChannels_Code" ON "ChnChannels" ("Code");

CREATE INDEX "IX_ChnChannelShops_IsActive_ChannelCode" ON "ChnChannelShops" ("IsActive", "ChannelCode");

CREATE UNIQUE INDEX "IX_ChnChannelShops_TenantId_ChannelCode_ExternalShopId" ON "ChnChannelShops" ("TenantId", "ChannelCode", "ExternalShopId");

CREATE UNIQUE INDEX "IX_InvItems_TenantId_WarehouseId_Sku" ON "InvItems" ("TenantId", "WarehouseId", "Sku");

CREATE INDEX "IX_InvStockLedger_TenantId_ChannelCode_OccurredAtUtc" ON "InvStockLedger" ("TenantId", "ChannelCode", "OccurredAtUtc");

CREATE INDEX "IX_InvStockLedger_TenantId_WarehouseId_Sku_OccurredAtUtc" ON "InvStockLedger" ("TenantId", "WarehouseId", "Sku", "OccurredAtUtc");

CREATE UNIQUE INDEX "IX_OrdOrderLines_OrderId_ExternalLineId" ON "OrdOrderLines" ("OrderId", "ExternalLineId") WHERE "ExternalLineId" IS NOT NULL;

CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_ChannelCode_ExternalOrderId" ON "OrdOrders" ("TenantId", "ChannelCode", "ExternalOrderId") WHERE "ExternalOrderId" IS NOT NULL;

CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_Number" ON "OrdOrders" ("TenantId", "Number");

CREATE INDEX "IX_PayTransactions_OrderId" ON "PayTransactions" ("OrderId");

CREATE UNIQUE INDEX "IX_PayTransactions_TenantId_ProviderCode_IdempotencyKey" ON "PayTransactions" ("TenantId", "ProviderCode", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;

CREATE UNIQUE INDEX "IX_PayTransactions_TenantId_ProviderCode_MerchantReference" ON "PayTransactions" ("TenantId", "ProviderCode", "MerchantReference");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261009070214_Initial', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AbpClaimTypes" (
    "Id" uuid NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Required" boolean NOT NULL,
    "IsStatic" boolean NOT NULL,
    "Regex" character varying(512),
    "RegexDescription" character varying(128),
    "Description" character varying(256),
    "ValueType" integer NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_AbpClaimTypes" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpLinkUsers" (
    "Id" uuid NOT NULL,
    "SourceUserId" uuid NOT NULL,
    "SourceTenantId" uuid,
    "TargetUserId" uuid NOT NULL,
    "TargetTenantId" uuid,
    CONSTRAINT "PK_AbpLinkUsers" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpOrganizationUnits" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ParentId" uuid,
    "Code" character varying(95) NOT NULL,
    "DisplayName" character varying(128) NOT NULL,
    "EntityVersion" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_AbpOrganizationUnits" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpOrganizationUnits_AbpOrganizationUnits_ParentId" FOREIGN KEY ("ParentId") REFERENCES "AbpOrganizationUnits" ("Id")
);

CREATE TABLE "AbpRoles" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Name" character varying(256) NOT NULL,
    "NormalizedName" character varying(256) NOT NULL,
    "IsDefault" boolean NOT NULL,
    "IsStatic" boolean NOT NULL,
    "IsPublic" boolean NOT NULL,
    "EntityVersion" integer NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_AbpRoles" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpSecurityLogs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ApplicationName" character varying(96),
    "Identity" character varying(96),
    "Action" character varying(96),
    "UserId" uuid,
    "UserName" character varying(256),
    "TenantName" character varying(64),
    "ClientId" character varying(64),
    "CorrelationId" character varying(64),
    "ClientIpAddress" character varying(64),
    "BrowserInfo" character varying(512),
    "CreationTime" timestamp with time zone NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_AbpSecurityLogs" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpSessions" (
    "Id" uuid NOT NULL,
    "SessionId" character varying(128) NOT NULL,
    "Device" character varying(64) NOT NULL,
    "DeviceInfo" character varying(256),
    "TenantId" uuid,
    "UserId" uuid NOT NULL,
    "ClientId" character varying(64),
    "IpAddresses" character varying(2048),
    "SignedIn" timestamp with time zone NOT NULL,
    "LastAccessed" timestamp with time zone,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpSessions" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpUserDelegations" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SourceUserId" uuid NOT NULL,
    "TargetUserId" uuid NOT NULL,
    "StartTime" timestamp with time zone NOT NULL,
    "EndTime" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AbpUserDelegations" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpUsers" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "UserName" character varying(256) NOT NULL,
    "NormalizedUserName" character varying(256) NOT NULL,
    "Name" character varying(64),
    "Surname" character varying(64),
    "Email" character varying(256) NOT NULL,
    "NormalizedEmail" character varying(256) NOT NULL,
    "EmailConfirmed" boolean NOT NULL DEFAULT FALSE,
    "PasswordHash" character varying(256),
    "SecurityStamp" character varying(256) NOT NULL,
    "IsExternal" boolean NOT NULL DEFAULT FALSE,
    "PhoneNumber" character varying(16),
    "PhoneNumberConfirmed" boolean NOT NULL DEFAULT FALSE,
    "IsActive" boolean NOT NULL,
    "TwoFactorEnabled" boolean NOT NULL DEFAULT FALSE,
    "LockoutEnd" timestamp with time zone,
    "LockoutEnabled" boolean NOT NULL DEFAULT FALSE,
    "AccessFailedCount" integer NOT NULL DEFAULT 0,
    "ShouldChangePasswordOnNextLogin" boolean NOT NULL,
    "EntityVersion" integer NOT NULL,
    "LastPasswordChangeTime" timestamp with time zone,
    "LastSignInTime" timestamp with time zone,
    "Leaved" boolean NOT NULL DEFAULT FALSE,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_AbpUsers" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpOrganizationUnitRoles" (
    "RoleId" uuid NOT NULL,
    "OrganizationUnitId" uuid NOT NULL,
    "TenantId" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AbpOrganizationUnitRoles" PRIMARY KEY ("OrganizationUnitId", "RoleId"),
    CONSTRAINT "FK_AbpOrganizationUnitRoles_AbpOrganizationUnits_OrganizationU~" FOREIGN KEY ("OrganizationUnitId") REFERENCES "AbpOrganizationUnits" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AbpOrganizationUnitRoles_AbpRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AbpRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpRoleClaims" (
    "Id" uuid NOT NULL,
    "RoleId" uuid NOT NULL,
    "TenantId" uuid,
    "ClaimType" character varying(256) NOT NULL,
    "ClaimValue" character varying(1024),
    CONSTRAINT "PK_AbpRoleClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpRoleClaims_AbpRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AbpRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserClaims" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TenantId" uuid,
    "ClaimType" character varying(256) NOT NULL,
    "ClaimValue" character varying(1024),
    CONSTRAINT "PK_AbpUserClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpUserClaims_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserLogins" (
    "UserId" uuid NOT NULL,
    "LoginProvider" character varying(64) NOT NULL,
    "TenantId" uuid,
    "ProviderKey" character varying(196) NOT NULL,
    "ProviderDisplayName" character varying(128),
    CONSTRAINT "PK_AbpUserLogins" PRIMARY KEY ("UserId", "LoginProvider"),
    CONSTRAINT "FK_AbpUserLogins_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserOrganizationUnits" (
    "UserId" uuid NOT NULL,
    "OrganizationUnitId" uuid NOT NULL,
    "TenantId" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AbpUserOrganizationUnits" PRIMARY KEY ("OrganizationUnitId", "UserId"),
    CONSTRAINT "FK_AbpUserOrganizationUnits_AbpOrganizationUnits_OrganizationU~" FOREIGN KEY ("OrganizationUnitId") REFERENCES "AbpOrganizationUnits" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AbpUserOrganizationUnits_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserPasskeys" (
    "CredentialId" bytea NOT NULL,
    "TenantId" uuid,
    "UserId" uuid NOT NULL,
    "Data" jsonb,
    CONSTRAINT "PK_AbpUserPasskeys" PRIMARY KEY ("CredentialId"),
    CONSTRAINT "FK_AbpUserPasskeys_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserPasswordHistories" (
    "UserId" uuid NOT NULL,
    "Password" character varying(256) NOT NULL,
    "TenantId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AbpUserPasswordHistories" PRIMARY KEY ("UserId", "Password"),
    CONSTRAINT "FK_AbpUserPasswordHistories_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserRoles" (
    "UserId" uuid NOT NULL,
    "RoleId" uuid NOT NULL,
    "TenantId" uuid,
    CONSTRAINT "PK_AbpUserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_AbpUserRoles_AbpRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AbpRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AbpUserRoles_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpUserTokens" (
    "UserId" uuid NOT NULL,
    "LoginProvider" character varying(64) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "TenantId" uuid,
    "Value" text,
    CONSTRAINT "PK_AbpUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
    CONSTRAINT "FK_AbpUserTokens_AbpUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AbpUsers" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_AbpLinkUsers_SourceUserId_SourceTenantId_TargetUserId_Targe~" ON "AbpLinkUsers" ("SourceUserId", "SourceTenantId", "TargetUserId", "TargetTenantId");

CREATE INDEX "IX_AbpOrganizationUnitRoles_RoleId_OrganizationUnitId" ON "AbpOrganizationUnitRoles" ("RoleId", "OrganizationUnitId");

CREATE INDEX "IX_AbpOrganizationUnits_Code" ON "AbpOrganizationUnits" ("Code");

CREATE INDEX "IX_AbpOrganizationUnits_ParentId" ON "AbpOrganizationUnits" ("ParentId");

CREATE INDEX "IX_AbpRoleClaims_RoleId" ON "AbpRoleClaims" ("RoleId");

CREATE INDEX "IX_AbpRoles_NormalizedName" ON "AbpRoles" ("NormalizedName");

CREATE INDEX "IX_AbpSecurityLogs_TenantId_Action" ON "AbpSecurityLogs" ("TenantId", "Action");

CREATE INDEX "IX_AbpSecurityLogs_TenantId_ApplicationName" ON "AbpSecurityLogs" ("TenantId", "ApplicationName");

CREATE INDEX "IX_AbpSecurityLogs_TenantId_Identity" ON "AbpSecurityLogs" ("TenantId", "Identity");

CREATE INDEX "IX_AbpSecurityLogs_TenantId_UserId" ON "AbpSecurityLogs" ("TenantId", "UserId");

CREATE INDEX "IX_AbpSessions_Device" ON "AbpSessions" ("Device");

CREATE INDEX "IX_AbpSessions_SessionId" ON "AbpSessions" ("SessionId");

CREATE INDEX "IX_AbpSessions_TenantId_UserId" ON "AbpSessions" ("TenantId", "UserId");

CREATE INDEX "IX_AbpUserClaims_UserId" ON "AbpUserClaims" ("UserId");

CREATE INDEX "IX_AbpUserLogins_LoginProvider_ProviderKey" ON "AbpUserLogins" ("LoginProvider", "ProviderKey");

CREATE INDEX "IX_AbpUserOrganizationUnits_UserId_OrganizationUnitId" ON "AbpUserOrganizationUnits" ("UserId", "OrganizationUnitId");

CREATE INDEX "IX_AbpUserPasskeys_UserId" ON "AbpUserPasskeys" ("UserId");

CREATE INDEX "IX_AbpUserRoles_RoleId_UserId" ON "AbpUserRoles" ("RoleId", "UserId");

CREATE INDEX "IX_AbpUsers_Email" ON "AbpUsers" ("Email");

CREATE INDEX "IX_AbpUsers_NormalizedEmail" ON "AbpUsers" ("NormalizedEmail");

CREATE INDEX "IX_AbpUsers_NormalizedUserName" ON "AbpUsers" ("NormalizedUserName");

CREATE INDEX "IX_AbpUsers_UserName" ON "AbpUsers" ("UserName");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261009102044_Added_Identity', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AbpAuditLogExcelFiles" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "FileName" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AbpAuditLogExcelFiles" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpAuditLogs" (
    "Id" uuid NOT NULL,
    "ApplicationName" character varying(96),
    "UserId" uuid,
    "UserName" character varying(256),
    "TenantId" uuid,
    "TenantName" character varying(64),
    "ImpersonatorUserId" uuid,
    "ImpersonatorUserName" character varying(256),
    "ImpersonatorTenantId" uuid,
    "ImpersonatorTenantName" character varying(64),
    "ExecutionTime" timestamp with time zone NOT NULL,
    "ExecutionDuration" integer NOT NULL,
    "ClientIpAddress" character varying(64),
    "ClientName" character varying(128),
    "ClientId" character varying(64),
    "CorrelationId" character varying(64),
    "BrowserInfo" character varying(512),
    "HttpMethod" character varying(16),
    "Url" character varying(256),
    "Exceptions" text,
    "Comments" character varying(256),
    "HttpStatusCode" integer,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_AbpAuditLogs" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpBackgroundJobs" (
    "Id" uuid NOT NULL,
    "ApplicationName" character varying(96),
    "JobName" character varying(128) NOT NULL,
    "JobArgs" character varying(1048576) NOT NULL,
    "TryCount" smallint NOT NULL DEFAULT 0,
    "CreationTime" timestamp with time zone NOT NULL,
    "NextTryTime" timestamp with time zone NOT NULL,
    "LastTryTime" timestamp with time zone,
    "IsAbandoned" boolean NOT NULL DEFAULT FALSE,
    "CompletionTime" timestamp with time zone,
    "Priority" smallint NOT NULL DEFAULT 15,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_AbpBackgroundJobs" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpFeatureGroups" (
    "Id" uuid NOT NULL,
    "Name" character varying(128) NOT NULL,
    "DisplayName" character varying(256) NOT NULL,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpFeatureGroups" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpFeatures" (
    "Id" uuid NOT NULL,
    "GroupName" character varying(128) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "ParentName" character varying(128),
    "DisplayName" character varying(256) NOT NULL,
    "Description" character varying(256),
    "DefaultValue" character varying(256),
    "IsVisibleToClients" boolean NOT NULL,
    "IsAvailableToHost" boolean NOT NULL,
    "AllowedProviders" character varying(256),
    "ValueType" character varying(2048),
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpFeatures" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpFeatureValues" (
    "Id" uuid NOT NULL,
    "Name" character varying(128) NOT NULL,
    "Value" character varying(128) NOT NULL,
    "ProviderName" character varying(64),
    "ProviderKey" character varying(64),
    CONSTRAINT "PK_AbpFeatureValues" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpPermissionGrants" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Name" character varying(128) NOT NULL,
    "ProviderName" character varying(64) NOT NULL,
    "ProviderKey" character varying(64) NOT NULL,
    CONSTRAINT "PK_AbpPermissionGrants" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpPermissionGroups" (
    "Id" uuid NOT NULL,
    "Name" character varying(128) NOT NULL,
    "DisplayName" character varying(256) NOT NULL,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpPermissionGroups" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpPermissions" (
    "Id" uuid NOT NULL,
    "GroupName" character varying(128),
    "Name" character varying(128) NOT NULL,
    "ResourceName" character varying(256),
    "ManagementPermissionName" character varying(128),
    "ParentName" character varying(128),
    "DisplayName" character varying(256) NOT NULL,
    "IsEnabled" boolean NOT NULL,
    "MultiTenancySide" smallint NOT NULL,
    "Providers" character varying(128),
    "StateCheckers" character varying(256),
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpPermissions" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpResourcePermissionGrants" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Name" character varying(128) NOT NULL,
    "ProviderName" character varying(64) NOT NULL,
    "ProviderKey" character varying(64) NOT NULL,
    "ResourceName" character varying(256) NOT NULL,
    "ResourceKey" character varying(256) NOT NULL,
    CONSTRAINT "PK_AbpResourcePermissionGrants" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpSettingDefinitions" (
    "Id" uuid NOT NULL,
    "Name" character varying(128) NOT NULL,
    "DisplayName" character varying(256) NOT NULL,
    "Description" character varying(512),
    "DefaultValue" character varying(2048),
    "IsVisibleToClients" boolean NOT NULL,
    "Providers" character varying(1024),
    "IsInherited" boolean NOT NULL,
    "IsEncrypted" boolean NOT NULL,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpSettingDefinitions" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpSettings" (
    "Id" uuid NOT NULL,
    "Name" character varying(128) NOT NULL,
    "Value" character varying(2048) NOT NULL,
    "ProviderName" character varying(64),
    "ProviderKey" character varying(64),
    CONSTRAINT "PK_AbpSettings" PRIMARY KEY ("Id")
);

CREATE TABLE "OpenIddictApplications" (
    "Id" uuid NOT NULL,
    "ApplicationType" character varying(50),
    "ClientId" character varying(100),
    "ClientSecret" text,
    "ClientType" character varying(50),
    "ConsentType" character varying(50),
    "DisplayName" text,
    "DisplayNames" text,
    "JsonWebKeySet" text,
    "Permissions" text,
    "PostLogoutRedirectUris" text,
    "Properties" text,
    "RedirectUris" text,
    "Requirements" text,
    "Settings" text,
    "FrontChannelLogoutUri" text,
    "ClientUri" text,
    "LogoUri" text,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OpenIddictApplications" PRIMARY KEY ("Id")
);

CREATE TABLE "OpenIddictScopes" (
    "Id" uuid NOT NULL,
    "Description" text,
    "Descriptions" text,
    "DisplayName" text,
    "DisplayNames" text,
    "Name" character varying(200),
    "Properties" text,
    "Resources" text,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OpenIddictScopes" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpAuditLogActions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AuditLogId" uuid NOT NULL,
    "ServiceName" character varying(256),
    "MethodName" character varying(128),
    "Parameters" character varying(2000),
    "ExecutionTime" timestamp with time zone NOT NULL,
    "ExecutionDuration" integer NOT NULL,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpAuditLogActions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpAuditLogActions_AbpAuditLogs_AuditLogId" FOREIGN KEY ("AuditLogId") REFERENCES "AbpAuditLogs" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AbpEntityChanges" (
    "Id" uuid NOT NULL,
    "AuditLogId" uuid NOT NULL,
    "TenantId" uuid,
    "ChangeTime" timestamp with time zone NOT NULL,
    "ChangeType" smallint NOT NULL,
    "EntityTenantId" uuid,
    "EntityId" character varying(128),
    "EntityTypeFullName" character varying(512) NOT NULL,
    "ExtraProperties" text,
    CONSTRAINT "PK_AbpEntityChanges" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpEntityChanges_AbpAuditLogs_AuditLogId" FOREIGN KEY ("AuditLogId") REFERENCES "AbpAuditLogs" ("Id") ON DELETE CASCADE
);

CREATE TABLE "OpenIddictAuthorizations" (
    "Id" uuid NOT NULL,
    "ApplicationId" uuid,
    "CreationDate" timestamp with time zone,
    "Properties" text,
    "Scopes" text,
    "Status" character varying(50),
    "Subject" character varying(400),
    "Type" character varying(50),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_OpenIddictAuthorizations" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OpenIddictAuthorizations_OpenIddictApplications_Application~" FOREIGN KEY ("ApplicationId") REFERENCES "OpenIddictApplications" ("Id")
);

CREATE TABLE "AbpEntityPropertyChanges" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "EntityChangeId" uuid NOT NULL,
    "NewValue" character varying(512),
    "OriginalValue" character varying(512),
    "PropertyName" character varying(128) NOT NULL,
    "PropertyTypeFullName" character varying(512) NOT NULL,
    CONSTRAINT "PK_AbpEntityPropertyChanges" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AbpEntityPropertyChanges_AbpEntityChanges_EntityChangeId" FOREIGN KEY ("EntityChangeId") REFERENCES "AbpEntityChanges" ("Id") ON DELETE CASCADE
);

CREATE TABLE "OpenIddictTokens" (
    "Id" uuid NOT NULL,
    "ApplicationId" uuid,
    "AuthorizationId" uuid,
    "CreationDate" timestamp with time zone,
    "ExpirationDate" timestamp with time zone,
    "Payload" text,
    "Properties" text,
    "RedemptionDate" timestamp with time zone,
    "ReferenceId" character varying(100),
    "Status" character varying(50),
    "Subject" character varying(400),
    "Type" character varying(150),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    CONSTRAINT "PK_OpenIddictTokens" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OpenIddictTokens_OpenIddictApplications_ApplicationId" FOREIGN KEY ("ApplicationId") REFERENCES "OpenIddictApplications" ("Id"),
    CONSTRAINT "FK_OpenIddictTokens_OpenIddictAuthorizations_AuthorizationId" FOREIGN KEY ("AuthorizationId") REFERENCES "OpenIddictAuthorizations" ("Id")
);

CREATE INDEX "IX_AbpAuditLogActions_AuditLogId" ON "AbpAuditLogActions" ("AuditLogId");

CREATE INDEX "IX_AbpAuditLogActions_TenantId_ServiceName_MethodName_Executio~" ON "AbpAuditLogActions" ("TenantId", "ServiceName", "MethodName", "ExecutionTime");

CREATE INDEX "IX_AbpAuditLogs_TenantId_ExecutionTime" ON "AbpAuditLogs" ("TenantId", "ExecutionTime");

CREATE INDEX "IX_AbpAuditLogs_TenantId_UserId_ExecutionTime" ON "AbpAuditLogs" ("TenantId", "UserId", "ExecutionTime");

CREATE INDEX "IX_AbpBackgroundJobs_ApplicationName_CompletionTime_IsAbandone~" ON "AbpBackgroundJobs" ("ApplicationName", "CompletionTime", "IsAbandoned", "NextTryTime");

CREATE INDEX "IX_AbpEntityChanges_AuditLogId" ON "AbpEntityChanges" ("AuditLogId");

CREATE INDEX "IX_AbpEntityChanges_TenantId_EntityTypeFullName_EntityId" ON "AbpEntityChanges" ("TenantId", "EntityTypeFullName", "EntityId");

CREATE INDEX "IX_AbpEntityPropertyChanges_EntityChangeId" ON "AbpEntityPropertyChanges" ("EntityChangeId");

CREATE UNIQUE INDEX "IX_AbpFeatureGroups_Name" ON "AbpFeatureGroups" ("Name");

CREATE INDEX "IX_AbpFeatures_GroupName" ON "AbpFeatures" ("GroupName");

CREATE UNIQUE INDEX "IX_AbpFeatures_Name" ON "AbpFeatures" ("Name");

CREATE UNIQUE INDEX "IX_AbpFeatureValues_Name_ProviderName_ProviderKey" ON "AbpFeatureValues" ("Name", "ProviderName", "ProviderKey");

CREATE UNIQUE INDEX "IX_AbpPermissionGrants_TenantId_Name_ProviderName_ProviderKey" ON "AbpPermissionGrants" ("TenantId", "Name", "ProviderName", "ProviderKey");

CREATE UNIQUE INDEX "IX_AbpPermissionGroups_Name" ON "AbpPermissionGroups" ("Name");

CREATE INDEX "IX_AbpPermissions_GroupName" ON "AbpPermissions" ("GroupName");

CREATE UNIQUE INDEX "IX_AbpPermissions_ResourceName_Name" ON "AbpPermissions" ("ResourceName", "Name");

CREATE UNIQUE INDEX "IX_AbpResourcePermissionGrants_TenantId_Name_ResourceName_Reso~" ON "AbpResourcePermissionGrants" ("TenantId", "Name", "ResourceName", "ResourceKey", "ProviderName", "ProviderKey");

CREATE UNIQUE INDEX "IX_AbpSettingDefinitions_Name" ON "AbpSettingDefinitions" ("Name");

CREATE UNIQUE INDEX "IX_AbpSettings_Name_ProviderName_ProviderKey" ON "AbpSettings" ("Name", "ProviderName", "ProviderKey");

CREATE INDEX "IX_OpenIddictApplications_ClientId" ON "OpenIddictApplications" ("ClientId");

CREATE INDEX "IX_OpenIddictAuthorizations_ApplicationId_Status_Subject_Type" ON "OpenIddictAuthorizations" ("ApplicationId", "Status", "Subject", "Type");

CREATE INDEX "IX_OpenIddictScopes_Name" ON "OpenIddictScopes" ("Name");

CREATE INDEX "IX_OpenIddictTokens_ApplicationId_Status_Subject_Type" ON "OpenIddictTokens" ("ApplicationId", "Status", "Subject", "Type");

CREATE INDEX "IX_OpenIddictTokens_AuthorizationId" ON "OpenIddictTokens" ("AuthorizationId");

CREATE INDEX "IX_OpenIddictTokens_ReferenceId" ON "OpenIddictTokens" ("ReferenceId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261009102627_Added_Phase0_AuthModules', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "TaxClassifications" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "TargetType" integer NOT NULL,
    "TargetId" uuid NOT NULL,
    "BaseRateCode" character varying(32) NOT NULL,
    "ReductionApplicable" boolean NOT NULL,
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "LegalBasisNote" character varying(512),
    "Status" integer NOT NULL,
    "ApprovedBy" uuid,
    "ApprovedAtUtc" timestamp with time zone,
    "Version" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_TaxClassifications" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_TaxClassifications_EffectiveRange" CHECK ("EffectiveTo" IS NULL OR "EffectiveTo" >= "EffectiveFrom")
);

CREATE TABLE "TaxRateSchedules" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "Rate" numeric(9,4) NOT NULL,
    "Kind" integer NOT NULL,
    "ReducedFromCode" character varying(32),
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "LegalBasis" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_TaxRateSchedules" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_TaxRateSchedules_EffectiveRange" CHECK ("EffectiveTo" IS NULL OR "EffectiveTo" >= "EffectiveFrom"),
    CONSTRAINT "CK_TaxRateSchedules_Rate" CHECK ("Rate" >= 0 AND "Rate" <= 100)
);

CREATE UNIQUE INDEX "IX_TaxClassifications_TenantId_TargetType_TargetId_EffectiveFr~" ON "TaxClassifications" ("TenantId", "TargetType", "TargetId", "EffectiveFrom");

CREATE INDEX "IX_TaxClassifications_TenantId_TargetType_TargetId_Status" ON "TaxClassifications" ("TenantId", "TargetType", "TargetId", "Status");

CREATE UNIQUE INDEX "IX_TaxRateSchedules_TenantId_Code" ON "TaxRateSchedules" ("TenantId", "Code");

CREATE INDEX "IX_TaxRateSchedules_TenantId_EffectiveFrom_EffectiveTo" ON "TaxRateSchedules" ("TenantId", "EffectiveFrom", "EffectiveTo");

CREATE EXTENSION IF NOT EXISTS btree_gist;

ALTER TABLE "TaxClassifications"
    ADD CONSTRAINT "EX_TaxClassifications_ChongChongKhung"
    EXCLUDE USING gist (
        (COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid)) WITH =,
        "TargetType" WITH =,
        "TargetId" WITH =,
        "IsDeleted" WITH =,
        daterange("EffectiveFrom", COALESCE("EffectiveTo", 'infinity'::date), '[]') WITH &&
    );

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261013012648_Add_Tax_Module', '10.0.11');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_CatProducts_TenantId_Code";
CREATE UNIQUE INDEX "IX_CatProducts_TenantId_Code"
    ON "CatProducts" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProductVariants_TenantId_Sku";
CREATE UNIQUE INDEX "IX_CatProductVariants_TenantId_Sku"
    ON "CatProductVariants" ("TenantId", "Sku") NULLS NOT DISTINCT;

DROP INDEX "IX_InvItems_TenantId_WarehouseId_Sku";
CREATE UNIQUE INDEX "IX_InvItems_TenantId_WarehouseId_Sku"
    ON "InvItems" ("TenantId", "WarehouseId", "Sku") NULLS NOT DISTINCT;

DROP INDEX "IX_OrdOrders_TenantId_Number";
CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_Number"
    ON "OrdOrders" ("TenantId", "Number") NULLS NOT DISTINCT;

DROP INDEX "IX_OrdOrders_TenantId_ChannelCode_ExternalOrderId";
CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_ChannelCode_ExternalOrderId"
    ON "OrdOrders" ("TenantId", "ChannelCode", "ExternalOrderId") NULLS NOT DISTINCT
    WHERE ("ExternalOrderId" IS NOT NULL);

DROP INDEX "IX_PayTransactions_TenantId_ProviderCode_MerchantReference";
CREATE UNIQUE INDEX "IX_PayTransactions_TenantId_ProviderCode_MerchantReference"
    ON "PayTransactions" ("TenantId", "ProviderCode", "MerchantReference") NULLS NOT DISTINCT;

DROP INDEX "IX_PayTransactions_TenantId_ProviderCode_IdempotencyKey";
CREATE UNIQUE INDEX "IX_PayTransactions_TenantId_ProviderCode_IdempotencyKey"
    ON "PayTransactions" ("TenantId", "ProviderCode", "IdempotencyKey") NULLS NOT DISTINCT
    WHERE ("IdempotencyKey" IS NOT NULL);

DROP INDEX "IX_ChnChannelShops_TenantId_ChannelCode_ExternalShopId";
CREATE UNIQUE INDEX "IX_ChnChannelShops_TenantId_ChannelCode_ExternalShopId"
    ON "ChnChannelShops" ("TenantId", "ChannelCode", "ExternalShopId") NULLS NOT DISTINCT;

DROP INDEX "IX_ChnChannelListings_TenantId_ChannelShopId_ProductVariantId";
CREATE UNIQUE INDEX "IX_ChnChannelListings_TenantId_ChannelShopId_ProductVariantId"
    ON "ChnChannelListings" ("TenantId", "ChannelShopId", "ProductVariantId") NULLS NOT DISTINCT;

DROP INDEX "IX_TaxRateSchedules_TenantId_Code";
CREATE UNIQUE INDEX "IX_TaxRateSchedules_TenantId_Code"
    ON "TaxRateSchedules" ("TenantId", "Code") NULLS NOT DISTINCT;

-- ⚠️ Tên index này bị EF CẮT ở 63 ký tự và kết thúc bằng '~' — đúng tên thật trong DB.
DROP INDEX "IX_TaxClassifications_TenantId_TargetType_TargetId_EffectiveFr~";
CREATE UNIQUE INDEX "IX_TaxClassifications_TenantId_TargetType_TargetId_EffectiveFr~"
    ON "TaxClassifications" ("TenantId", "TargetType", "TargetId", "EffectiveFrom") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261013024226_Fix_NullableTenantId_UniqueIndexes', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "MsgIdempotencyRecords" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Scope" character varying(64) NOT NULL,
    "KeyValue" character varying(256) NOT NULL,
    "PayloadHash" character varying(64) NOT NULL,
    "PayloadHashVersion" integer NOT NULL,
    "State" integer NOT NULL,
    "Result" text,
    "ErrorCode" character varying(64),
    "ErrorMessage" character varying(1024),
    "Attempts" integer NOT NULL,
    "CompletedAtUtc" timestamp with time zone,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_MsgIdempotencyRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_MsgIdempotencyRecords_Attempts" CHECK ("Attempts" >= 1)
);

CREATE INDEX "IX_MsgIdempotencyRecords_ExpiresAtUtc" ON "MsgIdempotencyRecords" ("ExpiresAtUtc");

CREATE UNIQUE INDEX "IX_MsgIdempotencyRecords_TenantId_Scope_KeyValue"
    ON "MsgIdempotencyRecords" ("TenantId", "Scope", "KeyValue")
    NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261013092108_Add_Messaging_Idempotency', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrAdministrativeUnits" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SchemaVersion" integer NOT NULL,
    "Level" integer NOT NULL,
    "Code" character varying(5) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "ParentCode" character varying(5),
    "IsActive" boolean NOT NULL,
    "LegalBasis" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_AddrAdministrativeUnits" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrAdministrativeUnits_SchemaVersion" CHECK ("SchemaVersion" in (1, 2))
);

CREATE INDEX "IX_AddrAdministrativeUnits_SchemaVersion_Level_ParentCode" ON "AddrAdministrativeUnits" ("SchemaVersion", "Level", "ParentCode");

CREATE INDEX "IX_AddrAdministrativeUnits_SchemaVersion_Name" ON "AddrAdministrativeUnits" ("SchemaVersion", "Name");

CREATE UNIQUE INDEX "IX_AddrAdministrativeUnits_TenantId_SchemaVersion_Level_Code"
    ON "AddrAdministrativeUnits" ("TenantId", "SchemaVersion", "Level", "Code")
    NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261013093715_Add_Address_AdministrativeUnits', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "EInvInvoices" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "KyHieuMauSo" character varying(32) NOT NULL,
    "SoHoaDon" character varying(8) NOT NULL,
    "NgayLap" timestamp with time zone NOT NULL,
    "Status" integer NOT NULL,
    "TaxAuthorityStatus" integer NOT NULL,
    "MaCQT" character varying(64),
    "LyDo" character varying(1024),
    "HoaDonBiDieuChinhId" uuid,
    "HoaDonBiThayTheId" uuid,
    "LoiCQT" character varying(2048),
    "XmlDaKy" text,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_EInvInvoices" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_EInvInvoices_PhaiKyTruocKhiPhatHanh" CHECK ("Status" = 0 OR "Status" = 5 OR "XmlDaKy" IS NOT NULL)
);

CREATE INDEX "IX_EInvInvoices_HoaDonBiDieuChinhId" ON "EInvInvoices" ("HoaDonBiDieuChinhId");

CREATE INDEX "IX_EInvInvoices_HoaDonBiThayTheId" ON "EInvInvoices" ("HoaDonBiThayTheId");

CREATE INDEX "IX_EInvInvoices_Status_TaxAuthorityStatus" ON "EInvInvoices" ("Status", "TaxAuthorityStatus");

CREATE UNIQUE INDEX "IX_EInvInvoices_TenantId_KyHieuMauSo_SoHoaDon"
    ON "EInvInvoices" ("TenantId", "KyHieuMauSo", "SoHoaDon")
    NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261013094411_Add_EInvoice_Invoices', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "SigCertificates" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SoSerial" character varying(128) NOT NULL,
    "ChuSoHuu" character varying(512) NOT NULL,
    "DonViPhatHanh" character varying(256) NOT NULL,
    "HieuLucTu" timestamp with time zone NOT NULL,
    "HieuLucDen" timestamp with time zone NOT NULL,
    "TrangThai" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SigCertificates" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_SigCertificates_HieuLuc" CHECK ("HieuLucDen" > "HieuLucTu")
);

CREATE TABLE "SigSigningRequests" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "MaTaiLieu" character varying(128) NOT NULL,
    "HashTaiLieu" character varying(128) NOT NULL,
    "ThuatToanBam" character varying(32) NOT NULL,
    "TrangThai" integer NOT NULL,
    "ChungThuSoId" uuid,
    "ChuKyDaKy" text,
    "ThoiDiemKy" timestamp with time zone,
    "NguoiKy" character varying(256),
    "LyDoHuy" character varying(1024),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SigSigningRequests" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_SigSigningRequests_DaKyPhaiCoDuBangChung" CHECK ("TrangThai" <> 1 OR ("ChuKyDaKy" IS NOT NULL AND "ThoiDiemKy" IS NOT NULL AND "NguoiKy" IS NOT NULL AND "ChungThuSoId" IS NOT NULL))
);

CREATE UNIQUE INDEX "IX_SigCertificates_TenantId_SoSerial" ON "SigCertificates" ("TenantId", "SoSerial") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_SigSigningRequests_TenantId_MaTaiLieu" ON "SigSigningRequests" ("TenantId", "MaTaiLieu") NULLS NOT DISTINCT;

CREATE INDEX "IX_SigSigningRequests_TrangThai" ON "SigSigningRequests" ("TrangThai");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261014012331_Add_Signing_Tables', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "EInvInvoices" ADD "LanGuiCuoiUtc" timestamp with time zone;

ALTER TABLE "EInvInvoices" ADD "SoLanGuiCQT" integer NOT NULL DEFAULT 0;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261014031859_Add_EInvoice_CqtRetryCounters', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrCarrierMappings" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CarrierCode" character varying(32) NOT NULL,
    "CarrierLevel" character varying(32) NOT NULL,
    "CarrierAddressCode" character varying(64) NOT NULL,
    "CarrierAddressName" character varying(256) NOT NULL,
    "OurAdministrativeUnitId" uuid NOT NULL,
    "MatchMethod" integer NOT NULL,
    "Status" integer NOT NULL,
    "Source" character varying(512),
    "SyncedAtUtc" timestamp with time zone NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_AddrCarrierMappings" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrCarrierMappings_Status" CHECK ("Status" in (0, 1, 2))
);

CREATE INDEX "IX_AddrCarrierMappings_Status_CarrierCode" ON "AddrCarrierMappings" ("Status", "CarrierCode");

CREATE UNIQUE INDEX "IX_AddrCarrierMappings_TenantId_CarrierCode_CarrierAddressCode" ON "AddrCarrierMappings" ("TenantId", "CarrierCode", "CarrierAddressCode") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261014042922_Add_Addr002_CarrierMappings', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE UNIQUE INDEX "IX_EInvInvoices_TenantId_HoaDonBiDieuChinhId" ON "EInvInvoices" ("TenantId", "HoaDonBiDieuChinhId") NULLS NOT DISTINCT WHERE "HoaDonBiDieuChinhId" IS NOT NULL AND NOT "IsDeleted";

CREATE UNIQUE INDEX "IX_EInvInvoices_TenantId_HoaDonBiThayTheId" ON "EInvInvoices" ("TenantId", "HoaDonBiThayTheId") NULLS NOT DISTINCT WHERE "HoaDonBiThayTheId" IS NOT NULL AND NOT "IsDeleted";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261014095047_Add_Einv003_UniqueReplacementLink', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "SalMarketplaceOrderIntakes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelCode" character varying(32) NOT NULL,
    "ExternalShopId" character varying(64) NOT NULL,
    "ExternalOrderId" character varying(64) NOT NULL,
    "OrderId" uuid,
    "MarketplacePlacedAtUtc" timestamp with time zone,
    "PayloadHash" character varying(64) NOT NULL,
    "ReceivedAtUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(64),
    "SkipReason" character varying(500),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SalMarketplaceOrderIntakes" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX "IX_SalMktIntakes_TenantId_ChannelCode_ExternalOrderId" ON "SalMarketplaceOrderIntakes" ("TenantId", "ChannelCode", "ExternalOrderId") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015082700_Add_Sal005_MarketplaceOrderIntake', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "CatProductVariants" DROP CONSTRAINT "FK_CatProductVariants_CatProducts_ProductId";

ALTER TABLE "CatProducts" ADD "Status" integer NOT NULL DEFAULT 0;

UPDATE "CatProducts" SET "Status" = 1 WHERE "IsPublished" = true;

ALTER TABLE "CatProducts" DROP COLUMN "IsPublished";

ALTER TABLE "CatProductVariants" ADD CONSTRAINT "FK_CatProductVariants_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015085029_Cat001_ProductStatus_And_RestrictVariantFk', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CatCategories" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ParentId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Slug" character varying(256),
    "Path" character varying(1024) NOT NULL,
    "Level" integer NOT NULL,
    "SortOrder" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "MaxVariantCombinations" integer,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatCategories" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CatCategories_Level_Khoang" CHECK ("Level" >= 0 AND "Level" <= 5),
    CONSTRAINT "CK_CatCategories_Path_DinhDang" CHECK ("Path" LIKE '/%/'),
    CONSTRAINT "FK_CatCategories_CatCategories_ParentId" FOREIGN KEY ("ParentId") REFERENCES "CatCategories" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_CatCategories_ParentId" ON "CatCategories" ("ParentId");

CREATE UNIQUE INDEX "IX_CatCategories_TenantId_Code" ON "CatCategories" ("TenantId", "Code");

CREATE INDEX "IX_CatCategories_TenantId_ParentId" ON "CatCategories" ("TenantId", "ParentId");

CREATE INDEX "IX_CatCategories_TenantId_Path" ON "CatCategories" ("TenantId", "Path");

DROP INDEX "IX_CatCategories_TenantId_Code";

CREATE UNIQUE INDEX "IX_CatCategories_TenantId_Code" ON "CatCategories" ("TenantId", "Code") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015092958_Cat002_CategoryTree', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CatProductCategories" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "CategoryId" uuid NOT NULL,
    "IsPrimary" boolean NOT NULL,
    "SortOrder" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductCategories" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductCategories_CatCategories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "CatCategories" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductCategories_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_CatProdCats_TenantId_CategoryId" ON "CatProductCategories" ("TenantId", "CategoryId");

CREATE UNIQUE INDEX "IX_CatProdCats_TenantId_ProductId_CategoryId" ON "CatProductCategories" ("TenantId", "ProductId", "CategoryId");

CREATE UNIQUE INDEX "IX_CatProdCats_TenantId_ProductId_ChiMotChinh" ON "CatProductCategories" ("TenantId", "ProductId") WHERE "IsPrimary";

CREATE INDEX "IX_CatProductCategories_CategoryId" ON "CatProductCategories" ("CategoryId");

CREATE INDEX "IX_CatProductCategories_ProductId" ON "CatProductCategories" ("ProductId");

DROP INDEX "IX_CatProdCats_TenantId_ProductId_CategoryId";

CREATE UNIQUE INDEX "IX_CatProdCats_TenantId_ProductId_CategoryId" ON "CatProductCategories" ("TenantId", "ProductId", "CategoryId") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdCats_TenantId_ProductId_ChiMotChinh";

CREATE UNIQUE INDEX "IX_CatProdCats_TenantId_ProductId_ChiMotChinh" ON "CatProductCategories" ("TenantId", "ProductId") NULLS NOT DISTINCT WHERE "IsPrimary";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015095145_Cat002b_ProductCategory', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "CatProductVariants" ADD "AttributeHash" character varying(128);

CREATE TABLE "CatAttributes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Usage" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatAttributes" PRIMARY KEY ("Id")
);

CREATE TABLE "CatAttributeValues" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AttributeId" uuid NOT NULL,
    "Value" character varying(256) NOT NULL,
    "SortOrder" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatAttributeValues" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatAttributeValues_CatAttributes_AttributeId" FOREIGN KEY ("AttributeId") REFERENCES "CatAttributes" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProductAttributeSelections" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "AttributeId" uuid NOT NULL,
    "AttributeValueId" uuid NOT NULL,
    "SortOrder" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductAttributeSelections" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductAttributeSelections_CatAttributeValues_AttributeV~" FOREIGN KEY ("AttributeValueId") REFERENCES "CatAttributeValues" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductAttributeSelections_CatAttributes_AttributeId" FOREIGN KEY ("AttributeId") REFERENCES "CatAttributes" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductAttributeSelections_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProductVariantAttributes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductVariantId" uuid NOT NULL,
    "AttributeId" uuid NOT NULL,
    "AttributeValueId" uuid NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductVariantAttributes" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductVariantAttributes_CatAttributeValues_AttributeVal~" FOREIGN KEY ("AttributeValueId") REFERENCES "CatAttributeValues" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductVariantAttributes_CatAttributes_AttributeId" FOREIGN KEY ("AttributeId") REFERENCES "CatAttributes" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductVariantAttributes_CatProductVariants_ProductVaria~" FOREIGN KEY ("ProductVariantId") REFERENCES "CatProductVariants" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_CatProdVariants_TenantId_ProductId_AttributeHash" ON "CatProductVariants" ("TenantId", "ProductId", "AttributeHash") WHERE "AttributeHash" IS NOT NULL;

CREATE UNIQUE INDEX "IX_CatAttributes_TenantId_Code" ON "CatAttributes" ("TenantId", "Code");

CREATE INDEX "IX_CatAttributeValues_AttributeId" ON "CatAttributeValues" ("AttributeId");

CREATE UNIQUE INDEX "IX_CatAttrValues_TenantId_AttributeId_Value" ON "CatAttributeValues" ("TenantId", "AttributeId", "Value");

CREATE UNIQUE INDEX "IX_CatProdAttrSel_TenantId_ProductId_AttributeId_ValueId" ON "CatProductAttributeSelections" ("TenantId", "ProductId", "AttributeId", "AttributeValueId");

CREATE INDEX "IX_CatProductAttributeSelections_AttributeId" ON "CatProductAttributeSelections" ("AttributeId");

CREATE INDEX "IX_CatProductAttributeSelections_AttributeValueId" ON "CatProductAttributeSelections" ("AttributeValueId");

CREATE INDEX "IX_CatProductAttributeSelections_ProductId" ON "CatProductAttributeSelections" ("ProductId");

CREATE INDEX "IX_CatProductVariantAttributes_AttributeId" ON "CatProductVariantAttributes" ("AttributeId");

CREATE INDEX "IX_CatProductVariantAttributes_AttributeValueId" ON "CatProductVariantAttributes" ("AttributeValueId");

CREATE INDEX "IX_CatProductVariantAttributes_ProductVariantId" ON "CatProductVariantAttributes" ("ProductVariantId");

CREATE UNIQUE INDEX "IX_CatProdVarAttr_TenantId_VariantId_AttributeId" ON "CatProductVariantAttributes" ("TenantId", "ProductVariantId", "AttributeId");

DROP INDEX "IX_CatAttributes_TenantId_Code";

CREATE UNIQUE INDEX "IX_CatAttributes_TenantId_Code" ON "CatAttributes" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX "IX_CatAttrValues_TenantId_AttributeId_Value";

CREATE UNIQUE INDEX "IX_CatAttrValues_TenantId_AttributeId_Value" ON "CatAttributeValues" ("TenantId", "AttributeId", "Value") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdAttrSel_TenantId_ProductId_AttributeId_ValueId";

CREATE UNIQUE INDEX "IX_CatProdAttrSel_TenantId_ProductId_AttributeId_ValueId" ON "CatProductAttributeSelections" ("TenantId", "ProductId", "AttributeId", "AttributeValueId") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdVarAttr_TenantId_VariantId_AttributeId";

CREATE UNIQUE INDEX "IX_CatProdVarAttr_TenantId_VariantId_AttributeId" ON "CatProductVariantAttributes" ("TenantId", "ProductVariantId", "AttributeId") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdVariants_TenantId_ProductId_AttributeHash";

CREATE UNIQUE INDEX "IX_CatProdVariants_TenantId_ProductId_AttributeHash" ON "CatProductVariants" ("TenantId", "ProductId", "AttributeHash") NULLS NOT DISTINCT WHERE "AttributeHash" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015100156_Cat002c_AttributesAndVariantGeneration', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PrcChannelPrices" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelCode" character varying(64) NOT NULL,
    "ChannelShopId" uuid,
    "Sku" character varying(64) NOT NULL,
    "MinQuantity" integer NOT NULL,
    "AmountValue" numeric(18,4) NOT NULL,
    "CurrencyCode" character varying(8) NOT NULL,
    "EffectiveFrom" timestamp with time zone NOT NULL,
    "EffectiveTo" timestamp with time zone,
    "Priority" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcChannelPrices" PRIMARY KEY ("Id")
);

CREATE TABLE "PrcPriceLists" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Scope" integer NOT NULL,
    "ChannelCode" character varying(64),
    "ChannelShopId" uuid,
    "Currency" character varying(8) NOT NULL,
    "EffectiveFrom" timestamp with time zone NOT NULL,
    "EffectiveTo" timestamp with time zone,
    "Priority" integer NOT NULL,
    "Status" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcPriceLists" PRIMARY KEY ("Id")
);

CREATE TABLE "PrcPriceListItems" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PriceListId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "AmountValue" numeric(18,4) NOT NULL,
    "CurrencyCode" character varying(8) NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcPriceListItems" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PrcPriceListItems_PrcPriceLists_PriceListId" FOREIGN KEY ("PriceListId") REFERENCES "PrcPriceLists" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_PrcChannelPrices_TenantId_Kenh_Shop_Sku_MinQty" ON "PrcChannelPrices" ("TenantId", "ChannelCode", "ChannelShopId", "Sku", "MinQuantity");

CREATE INDEX "IX_PrcChannelPrices_TenantId_Sku_ChannelCode" ON "PrcChannelPrices" ("TenantId", "Sku", "ChannelCode");

CREATE INDEX "IX_PrcPriceListItems_PriceListId" ON "PrcPriceListItems" ("PriceListId");

CREATE UNIQUE INDEX "IX_PrcPriceListItems_TenantId_PriceListId_Sku" ON "PrcPriceListItems" ("TenantId", "PriceListId", "Sku");

CREATE UNIQUE INDEX "IX_PrcPriceLists_TenantId_Code_EffectiveFrom" ON "PrcPriceLists" ("TenantId", "Code", "EffectiveFrom");

CREATE INDEX "IX_PrcPriceLists_TenantId_Status_Scope_ChannelCode" ON "PrcPriceLists" ("TenantId", "Status", "Scope", "ChannelCode");

DROP INDEX "IX_PrcPriceLists_TenantId_Code_EffectiveFrom";

CREATE UNIQUE INDEX "IX_PrcPriceLists_TenantId_Code_EffectiveFrom" ON "PrcPriceLists" ("TenantId", "Code", "EffectiveFrom") NULLS NOT DISTINCT;

DROP INDEX "IX_PrcPriceListItems_TenantId_PriceListId_Sku";

CREATE UNIQUE INDEX "IX_PrcPriceListItems_TenantId_PriceListId_Sku" ON "PrcPriceListItems" ("TenantId", "PriceListId", "Sku") NULLS NOT DISTINCT;

DROP INDEX "IX_PrcChannelPrices_TenantId_Kenh_Shop_Sku_MinQty";

CREATE UNIQUE INDEX "IX_PrcChannelPrices_TenantId_Kenh_Shop_Sku_MinQty" ON "PrcChannelPrices" ("TenantId", "ChannelCode", "ChannelShopId", "Sku", "MinQuantity") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015101649_Pricing_PriceList_And_ChannelPrice', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PrcTierPriceSets" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Scope" integer NOT NULL,
    "ChannelCode" character varying(64),
    "Currency" character varying(8) NOT NULL,
    "EffectiveFrom" timestamp with time zone NOT NULL,
    "EffectiveTo" timestamp with time zone,
    "Priority" integer NOT NULL,
    "Status" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcTierPriceSets" PRIMARY KEY ("Id")
);

CREATE TABLE "PrcTierPrices" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "TierPriceSetId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "MinQuantity" integer NOT NULL,
    "AmountValue" numeric(18,4) NOT NULL,
    "CurrencyCode" character varying(8) NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcTierPrices" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PrcTierPrices_PrcTierPriceSets_TierPriceSetId" FOREIGN KEY ("TierPriceSetId") REFERENCES "PrcTierPriceSets" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_PrcTierPrices_TenantId_SetId_Sku_MinQty" ON "PrcTierPrices" ("TenantId", "TierPriceSetId", "Sku", "MinQuantity");

CREATE INDEX "IX_PrcTierPrices_TierPriceSetId" ON "PrcTierPrices" ("TierPriceSetId");

CREATE UNIQUE INDEX "IX_PrcTierPriceSets_TenantId_Code_EffectiveFrom" ON "PrcTierPriceSets" ("TenantId", "Code", "EffectiveFrom");

CREATE INDEX "IX_PrcTierPriceSets_TenantId_Status_Scope_ChannelCode" ON "PrcTierPriceSets" ("TenantId", "Status", "Scope", "ChannelCode");

DROP INDEX "IX_PrcTierPriceSets_TenantId_Code_EffectiveFrom";

CREATE UNIQUE INDEX "IX_PrcTierPriceSets_TenantId_Code_EffectiveFrom" ON "PrcTierPriceSets" ("TenantId", "Code", "EffectiveFrom") NULLS NOT DISTINCT;

DROP INDEX "IX_PrcTierPrices_TenantId_SetId_Sku_MinQty";

CREATE UNIQUE INDEX "IX_PrcTierPrices_TenantId_SetId_Sku_MinQty" ON "PrcTierPrices" ("TenantId", "TierPriceSetId", "Sku", "MinQuantity") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015104259_Prc002_TierPrices', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "PrcTierPriceSets" ADD "ChannelShopId" uuid;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015105644_Prc002_TierPriceSet_ChannelShopId', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PrcPriceCalculationRecords" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "IdempotencyKey" character varying(128) NOT NULL,
    "ChannelCode" character varying(64) NOT NULL,
    "ChannelShopId" uuid,
    "CalculatedAt" timestamp with time zone NOT NULL,
    "RoundingPolicyCode" character varying(64) NOT NULL,
    "CurrencyCode" character varying(8) NOT NULL,
    "Subtotal" numeric(18,4) NOT NULL,
    "TotalDiscount" numeric(18,4) NOT NULL,
    "TotalFee" numeric(18,4) NOT NULL,
    "TotalTax" numeric(18,4) NOT NULL,
    "Total" numeric(18,4) NOT NULL,
    "Payload" text NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcPriceCalculationRecords" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_PrcPriceCalculationRecords_TenantId_CalculatedAt" ON "PrcPriceCalculationRecords" ("TenantId", "CalculatedAt");

CREATE UNIQUE INDEX "IX_PrcPriceCalculationRecords_TenantId_IdempotencyKey" ON "PrcPriceCalculationRecords" ("TenantId", "IdempotencyKey");

DROP INDEX "IX_PrcPriceCalculationRecords_TenantId_IdempotencyKey";

CREATE UNIQUE INDEX "IX_PrcPriceCalculationRecords_TenantId_IdempotencyKey" ON "PrcPriceCalculationRecords" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015110229_Prc002_PriceCalculationRecords', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "InvStockLedger" ADD "ReferenceLineId" uuid;

CREATE UNIQUE INDEX "IX_InvStockLedger_TenantId_ReferenceLineId" ON "InvStockLedger" ("TenantId", "ReferenceLineId") WHERE "ReferenceLineId" IS NOT NULL;

DROP INDEX "IX_InvStockLedger_TenantId_ReferenceLineId";

CREATE UNIQUE INDEX "IX_InvStockLedger_TenantId_ReferenceLineId" ON "InvStockLedger" ("TenantId", "ReferenceLineId") NULLS NOT DISTINCT WHERE "ReferenceLineId" IS NOT NULL;

ALTER TABLE "InvItems" ADD CONSTRAINT "CK_InvItems_OnHand_KhongAm" CHECK ("OnHand" >= 0);

ALTER TABLE "InvItems" ADD CONSTRAINT "CK_InvItems_Reserved_KhongAm" CHECK ("Reserved" >= 0);

ALTER TABLE "InvItems" ADD CONSTRAINT "CK_InvItems_Reserved_KhongVuotOnHand" CHECK ("Reserved" <= "OnHand");

ALTER TABLE "InvStockLedger" ADD CONSTRAINT "CK_InvStockLedger_Balance_KhongAm" CHECK ("BalanceAfter" >= 0);

ALTER TABLE "InvStockLedger" ADD CONSTRAINT "CK_InvStockLedger_Delta_KhacKhong" CHECK ("QuantityDelta" <> 0);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015111042_Inv001_ReferenceLineId_Checks_Unique', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "InvStockDocuments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Type" integer NOT NULL,
    "Status" integer NOT NULL,
    "Number" character varying(64) NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "ToWarehouseId" uuid,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "Note" character varying(2048),
    "IdempotencyKey" character varying(128),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockDocuments" PRIMARY KEY ("Id")
);

CREATE TABLE "InvWarehouses" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Address" character varying(512),
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvWarehouses" PRIMARY KEY ("Id")
);

CREATE TABLE "InvStockDocumentLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "StockDocumentId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Quantity" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockDocumentLines" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_InvStockDocumentLines_InvStockDocuments_StockDocumentId" FOREIGN KEY ("StockDocumentId") REFERENCES "InvStockDocuments" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_InvStockDocumentLines_StockDocumentId" ON "InvStockDocumentLines" ("StockDocumentId");

CREATE UNIQUE INDEX "IX_InvStockDocumentLines_TenantId_Doc_Sku" ON "InvStockDocumentLines" ("TenantId", "StockDocumentId", "Sku");

CREATE UNIQUE INDEX "IX_InvStockDocuments_TenantId_Number" ON "InvStockDocuments" ("TenantId", "Number");

CREATE INDEX "IX_InvStockDocuments_TenantId_Status_Type_OccurredAtUtc" ON "InvStockDocuments" ("TenantId", "Status", "Type", "OccurredAtUtc");

CREATE UNIQUE INDEX "IX_InvWarehouses_TenantId_Code" ON "InvWarehouses" ("TenantId", "Code");

DROP INDEX "IX_InvWarehouses_TenantId_Code";

CREATE UNIQUE INDEX "IX_InvWarehouses_TenantId_Code" ON "InvWarehouses" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX "IX_InvStockDocuments_TenantId_Number";

CREATE UNIQUE INDEX "IX_InvStockDocuments_TenantId_Number" ON "InvStockDocuments" ("TenantId", "Number") NULLS NOT DISTINCT;

DROP INDEX "IX_InvStockDocumentLines_TenantId_Doc_Sku";

CREATE UNIQUE INDEX "IX_InvStockDocumentLines_TenantId_Doc_Sku" ON "InvStockDocumentLines" ("TenantId", "StockDocumentId", "Sku") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015112247_Inv001_Warehouse_StockDocument', '10.0.11');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_InvStockLedger_TenantId_ReferenceLineId";

CREATE UNIQUE INDEX "IX_InvStockLedger_TenantId_ReferenceLineId" ON "InvStockLedger" ("TenantId", "ReferenceLineId", "MovementType") WHERE "ReferenceLineId" IS NOT NULL;

DROP INDEX "IX_InvStockLedger_TenantId_ReferenceLineId";

CREATE UNIQUE INDEX "IX_InvStockLedger_TenantId_ReferenceLineId" ON "InvStockLedger" ("TenantId", "ReferenceLineId", "MovementType") NULLS NOT DISTINCT WHERE "ReferenceLineId" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015113253_Inv001_Fix_SoCai_Unique_ThemMovementType', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "InvStockReservations" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Quantity" integer NOT NULL,
    "Status" integer NOT NULL,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    "ReferenceType" character varying(64),
    "ReferenceId" character varying(128),
    "ReleasedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockReservations" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX "IX_InvStockReservations_TenantId_Ref_Sku_Kho" ON "InvStockReservations" ("TenantId", "ReferenceId", "Sku", "WarehouseId") WHERE "ReferenceId" IS NOT NULL;

CREATE INDEX "IX_InvStockReservations_TenantId_Status_ExpiresAtUtc" ON "InvStockReservations" ("TenantId", "Status", "ExpiresAtUtc");

DROP INDEX "IX_InvStockReservations_TenantId_Ref_Sku_Kho";

CREATE UNIQUE INDEX "IX_InvStockReservations_TenantId_Ref_Sku_Kho" ON "InvStockReservations" ("TenantId", "ReferenceId", "Sku", "WarehouseId") NULLS NOT DISTINCT WHERE "ReferenceId" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015115023_Inv002_StockReservation', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrders" ADD "CheckoutIdempotencyKey" character varying(128);

CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_CheckoutIdempotencyKey" ON "OrdOrders" ("TenantId", "CheckoutIdempotencyKey") WHERE "CheckoutIdempotencyKey" IS NOT NULL;

DROP INDEX "IX_OrdOrders_TenantId_CheckoutIdempotencyKey";

CREATE UNIQUE INDEX "IX_OrdOrders_TenantId_CheckoutIdempotencyKey" ON "OrdOrders" ("TenantId", "CheckoutIdempotencyKey") NULLS NOT DISTINCT WHERE "CheckoutIdempotencyKey" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015121002_Sal001_Order_CheckoutKey', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "InvChannelLimits" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelCode" character varying(32) NOT NULL,
    "WarehouseId" uuid,
    "GiaTri" numeric(18,4) NOT NULL,
    "HanhDong" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvChannelLimits" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_InvChannelLimits_GiaTri_KhongAm" CHECK ("GiaTri" >= 0)
);

CREATE TABLE "ReconRuns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BatDauUtc" timestamp with time zone NOT NULL,
    "KetThucUtc" timestamp with time zone NOT NULL,
    "SoCapDaDo" integer NOT NULL,
    "SoLech" integer NOT NULL,
    "DonViNguong" integer NOT NULL,
    "GiaTriNguong" numeric(18,4) NOT NULL,
    "HanhDong" integer NOT NULL,
    "NguongHopLe" boolean NOT NULL,
    "SoLechVuotNguong" integer NOT NULL,
    "CoVuotNguong" boolean NOT NULL,
    "KetLuan" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ReconRuns" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ReconRuns_MocThoiGian_HopLe" CHECK ("KetThucUtc" >= "BatDauUtc"),
    CONSTRAINT "CK_ReconRuns_SoCapDaDo_KhongAm" CHECK ("SoCapDaDo" >= 0),
    CONSTRAINT "CK_ReconRuns_SoLechVuot_KhongVuotTong" CHECK ("SoLechVuotNguong" >= 0 AND "SoLech" >= 0 AND "SoLechVuotNguong" <= "SoLech")
);

CREATE TABLE "ReconRunMismatches" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ReconRunId" uuid NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "OnHand" integer NOT NULL,
    "TongSoCai" integer NOT NULL,
    "ChenhLech" integer NOT NULL,
    "VuotNguong" boolean NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ReconRunMismatches" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ReconRunMismatches_ReconRuns_ReconRunId" FOREIGN KEY ("ReconRunId") REFERENCES "ReconRuns" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_InvChannelLimits_TenantId_ChannelCode_WarehouseId" ON "InvChannelLimits" ("TenantId", "ChannelCode", "WarehouseId");

CREATE INDEX "IX_ReconRunMismatches_ReconRunId" ON "ReconRunMismatches" ("ReconRunId");

CREATE UNIQUE INDEX "IX_ReconRunMismatches_TenantId_Run_Kho_Sku" ON "ReconRunMismatches" ("TenantId", "ReconRunId", "WarehouseId", "Sku");

CREATE INDEX "IX_ReconRuns_TenantId_BatDauUtc" ON "ReconRuns" ("TenantId", "BatDauUtc");

CREATE INDEX "IX_ReconRuns_TenantId_CoVuotNguong_BatDauUtc" ON "ReconRuns" ("TenantId", "CoVuotNguong", "BatDauUtc");

DROP INDEX "IX_InvChannelLimits_TenantId_ChannelCode_WarehouseId";

CREATE UNIQUE INDEX "IX_InvChannelLimits_TenantId_ChannelCode_WarehouseId" ON "InvChannelLimits" ("TenantId", "ChannelCode", "WarehouseId") NULLS NOT DISTINCT;

DROP INDEX "IX_ReconRunMismatches_TenantId_Run_Kho_Sku";

CREATE UNIQUE INDEX "IX_ReconRunMismatches_TenantId_Run_Kho_Sku" ON "ReconRunMismatches" ("TenantId", "ReconRunId", "WarehouseId", "Sku") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016034601_Inv003_ChannelLimits_Rec001_ReconRuns', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE UNIQUE INDEX "IX_CatProducts_TenantId_Slug" ON "CatProducts" ("TenantId", "Slug") WHERE "Slug" IS NOT NULL;

DROP INDEX "IX_CatProducts_TenantId_Slug";

CREATE UNIQUE INDEX "IX_CatProducts_TenantId_Slug" ON "CatProducts" ("TenantId", "Slug") NULLS NOT DISTINCT WHERE "Slug" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016070004_Cat003_ProductSlug_Unique', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CusCustomers" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Name" character varying(256) NOT NULL,
    "Email" character varying(256),
    "Phone" character varying(32),
    "IdentityUserId" uuid,
    "Status" integer NOT NULL,
    "CustomerGroupId" uuid,
    "LifetimeValueAmount" numeric(18,2),
    "LifetimeValueCurrency" character varying(3),
    "IdempotencyKey" character varying(128),
    "Note" character varying(1024),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CusCustomers" PRIMARY KEY ("Id")
);

CREATE TABLE "CusGroups" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "Description" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CusGroups" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX "IX_CusCustomers_TenantId_IdempotencyKey" ON "CusCustomers" ("TenantId", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;

CREATE UNIQUE INDEX "IX_CusCustomers_TenantId_IdentityUserId" ON "CusCustomers" ("TenantId", "IdentityUserId") WHERE "IdentityUserId" IS NOT NULL;

CREATE INDEX "IX_CusCustomers_TenantId_Status" ON "CusCustomers" ("TenantId", "Status");

CREATE UNIQUE INDEX "IX_CusGroups_TenantId_Code" ON "CusGroups" ("TenantId", "Code");

DROP INDEX "IX_CusGroups_TenantId_Code";

CREATE UNIQUE INDEX "IX_CusGroups_TenantId_Code" ON "CusGroups" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX "IX_CusCustomers_TenantId_IdentityUserId";

CREATE UNIQUE INDEX "IX_CusCustomers_TenantId_IdentityUserId" ON "CusCustomers" ("TenantId", "IdentityUserId") NULLS NOT DISTINCT WHERE "IdentityUserId" IS NOT NULL;

DROP INDEX "IX_CusCustomers_TenantId_IdempotencyKey";

CREATE UNIQUE INDEX "IX_CusCustomers_TenantId_IdempotencyKey" ON "CusCustomers" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT WHERE "IdempotencyKey" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016081435_Cus001_Customers_CustomerGroups', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "SalMarketplaceOrderIntakes" ADD "AppliedPayloadHash" text;

ALTER TABLE "SalMarketplaceOrderIntakes" ADD "AppliedSourceUpdatedAtUtc" timestamp with time zone;

ALTER TABLE "SalMarketplaceOrderIntakes" ADD "AppliedSourceVersion" bigint;

ALTER TABLE "SalMarketplaceOrderIntakes" ADD "GapSuspected" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "SalMarketplaceOrderIntakes" ADD "LastReconciledAtUtc" timestamp with time zone;

CREATE INDEX "IX_SalMktIntakes_TenantId_GapSuspected" ON "SalMarketplaceOrderIntakes" ("TenantId", "GapSuspected");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016084519_Sal005_Watermark_Intake', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ReconRunMismatches" ADD "DaXuLy" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "ReconRunMismatches" ADD "LyDoXuLy" character varying(1024);

ALTER TABLE "ReconRunMismatches" ADD "NguoiXuLy" character varying(256);

ALTER TABLE "ReconRunMismatches" ADD "XuLyLucUtc" timestamp with time zone;

CREATE INDEX "IX_ReconRunMismatches_TenantId_Run_ChuaXuLy" ON "ReconRunMismatches" ("TenantId", "ReconRunId") WHERE NOT "DaXuLy";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016104803_Rec001_XuLyLech', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CatProductMedia" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "KhoaLuuTru" character varying(512) NOT NULL,
    "DinhDangDaKiem" integer NOT NULL,
    "KichThuocByte" bigint NOT NULL,
    "Alt" character varying(512),
    "ThuTu" integer NOT NULL,
    "LaAnhChinh" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductMedia" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductMedia_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

DROP INDEX IF EXISTS "IX_CatProductMedia_MotAnhChinh";

CREATE UNIQUE INDEX "IX_CatProductMedia_MotAnhChinh" ON "CatProductMedia" ("TenantId", "ProductId") NULLS NOT DISTINCT WHERE "LaAnhChinh";

CREATE INDEX "IX_CatProductMedia_ProductId" ON "CatProductMedia" ("ProductId");

CREATE INDEX "IX_CatProductMedia_TenantId_ProductId_ThuTu" ON "CatProductMedia" ("TenantId", "ProductId", "ThuTu");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016112214_Cat003_ProductMedia', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CatProductChannelVisibilities" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "TrangThai" integer NOT NULL,
    "LyDo" character varying(1024),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductChannelVisibilities" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductChannelVisibilities_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_CatProductChannelVisibilities_ProductId" ON "CatProductChannelVisibilities" ("ProductId");

CREATE INDEX "IX_CatProductChannelVisibilities_TenantId_Kenh_TrangThai" ON "CatProductChannelVisibilities" ("TenantId", "ChannelCode", "TrangThai");

DROP INDEX IF EXISTS "IX_CatProductChannelVisibilities_TenantId_SanPham_Kenh";

CREATE UNIQUE INDEX "IX_CatProductChannelVisibilities_TenantId_SanPham_Kenh" ON "CatProductChannelVisibilities" ("TenantId", "ProductId", "ChannelCode") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016135724_Cat003_ProductChannelVisibility', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "MsgDeadLetters" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "TenSuKien" character varying(512) NOT NULL,
    "KhoaNghiepVu" character varying(256) NOT NULL,
    "PayloadJson" text NOT NULL,
    "PayloadHash" character varying(64) NOT NULL,
    "LyDo" integer NOT NULL,
    "MoTaLyDo" character varying(2000) NOT NULL,
    "Loi" text,
    "VaoDlqLucUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(128),
    "DaXuLy" boolean NOT NULL,
    "XuLyLucUtc" timestamp with time zone,
    "NguoiXuLy" character varying(256),
    "LyDoXuLy" character varying(2000),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_MsgDeadLetters" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_MsgDeadLetters_TenantId_ChuaXuLy" ON "MsgDeadLetters" ("TenantId", "VaoDlqLucUtc") WHERE NOT "DaXuLy";

CREATE INDEX "IX_MsgDeadLetters_TenantId_Khoa" ON "MsgDeadLetters" ("TenantId", "KhoaNghiepVu");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016145709_Xc002_DeadLetterQueue', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "InvChannelLimits" ADD "DonVi" integer;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016175736_Inv003_DonViTheoTungDong', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CusDataExportLogs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CustomerId" uuid NOT NULL,
    "NguoiXuat" character varying(256) NOT NULL,
    "XuatLucUtc" timestamp with time zone NOT NULL,
    "SoDongHoSo" integer NOT NULL,
    "SoDonHang" integer NOT NULL,
    "DonHangBiCat" boolean NOT NULL,
    "LyDo" character varying(512),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_CusDataExportLogs" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_CusDataExportLogs_TenantId_CustomerId" ON "CusDataExportLogs" ("TenantId", "CustomerId");

CREATE INDEX "IX_CusDataExportLogs_TenantId_XuatLucUtc" ON "CusDataExportLogs" ("TenantId", "XuatLucUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016204226_Cus001_NhatKyXuatDuLieuCaNhan', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrAddresses" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "TrangThai" integer NOT NULL,
    "NguonTao" integer NOT NULL,
    "SchemaVersion" integer NOT NULL,
    "TinhCode" character(2),
    "HuyenCode" character(3),
    "XaCode" character(5),
    "SoNhaDuong" character varying(256),
    "DiaChiDayDu" character varying(512) NOT NULL,
    "ContentHash" character(64) NOT NULL,
    "NormalizedAtUtc" timestamp with time zone,
    "XacMinhLucUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_AddrAddresses" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrAddresses_ContentHashHex" CHECK ("ContentHash" ~ '^[0-9a-f]{64}$'),
    CONSTRAINT "CK_AddrAddresses_DaChuanHoaCoMa" CHECK (("TrangThai" = 0) OR ("TinhCode" IS NOT NULL AND "XaCode" IS NOT NULL AND "NormalizedAtUtc" IS NOT NULL)),
    CONSTRAINT "CK_AddrAddresses_DinhDangMa" CHECK (("TinhCode" IS NULL OR "TinhCode" ~ '^[0-9]{2}$') AND ("XaCode" IS NULL OR "XaCode" ~ '^[0-9]{5}$') AND ("HuyenCode" IS NULL OR "HuyenCode" ~ '^[0-9]{3}$')),
    CONSTRAINT "CK_AddrAddresses_SchemaVersion" CHECK ("SchemaVersion" in (1, 2)),
    CONSTRAINT "CK_AddrAddresses_ThoKhongCoMa" CHECK (("TrangThai" <> 0) OR ("TinhCode" IS NULL AND "HuyenCode" IS NULL AND "XaCode" IS NULL AND "NormalizedAtUtc" IS NULL)),
    CONSTRAINT "CK_AddrAddresses_TrangThai" CHECK ("TrangThai" in (0, 1, 2, 3)),
    CONSTRAINT "CK_AddrAddresses_V2KhongCoHuyen" CHECK ("SchemaVersion" <> 2 OR "HuyenCode" IS NULL)
);

DROP INDEX IF EXISTS "IX_AddrAddresses_TenantId_ContentHash";

CREATE UNIQUE INDEX "IX_AddrAddresses_TenantId_ContentHash"
                    ON "AddrAddresses" ("TenantId", "ContentHash") NULLS NOT DISTINCT
                    WHERE NOT "IsDeleted";

CREATE INDEX "IX_AddrAddresses_TenantId_TinhCode_XaCode" ON "AddrAddresses" ("TenantId", "TinhCode", "XaCode");

CREATE INDEX "IX_AddrAddresses_TenantId_TrangThai" ON "AddrAddresses" ("TenantId", "TrangThai");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261018023611_Addr004_SoDiaChi_Address', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CusAddressLinks" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CustomerId" uuid NOT NULL,
    "AddressId" uuid NOT NULL,
    "AddressType" integer NOT NULL,
    "Label" character varying(128),
    "IsDefault" boolean NOT NULL,
    "LastUsedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CusAddressLinks" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CusAddressLinks_AddressType" CHECK ("AddressType" in (0, 1)),
    CONSTRAINT "CK_CusAddressLinks_NhanDoDai" CHECK (char_length("Label") <= 128)
);

CREATE INDEX "IX_CusAddressLinks_TenantId_AddressId" ON "CusAddressLinks" ("TenantId", "AddressId");

CREATE INDEX "IX_CusAddressLinks_TenantId_CustomerId_IsDeleted_AddressType" ON "CusAddressLinks" ("TenantId", "CustomerId", "IsDeleted", "AddressType");

DROP INDEX IF EXISTS "IX_CusAddressLinks_TenantId_CustomerId_AddressType_MacDinh";

CREATE UNIQUE INDEX "IX_CusAddressLinks_TenantId_CustomerId_AddressType_MacDinh"
                    ON "CusAddressLinks" ("TenantId", "CustomerId", "AddressType") NULLS NOT DISTINCT
                    WHERE "IsDefault" AND NOT "IsDeleted";

DROP INDEX IF EXISTS "IX_CusAddressLinks_TenantId_CustomerId_AddressId_AddressType";

CREATE UNIQUE INDEX "IX_CusAddressLinks_TenantId_CustomerId_AddressId_AddressType"
                    ON "CusAddressLinks" ("TenantId", "CustomerId", "AddressId", "AddressType") NULLS NOT DISTINCT
                    WHERE NOT "IsDeleted";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261018030540_Addr004_SoDiaChi_Address_Va_LienKet', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PayRefunds" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PaymentTransactionId" uuid NOT NULL,
    "RefundRequestId" character varying(64) NOT NULL,
    "Amount" numeric(18,4) NOT NULL,
    "Reason" character varying(2000) NOT NULL,
    "PerformedBy" character varying(256) NOT NULL,
    "Status" integer NOT NULL,
    "ProviderResponseCode" character varying(32),
    "ProviderRefundTransactionId" character varying(128),
    "FailureReason" character varying(2000),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PayRefunds" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PayRefunds_Amount_Duong" CHECK ("Amount" > 0)
);

ALTER TABLE "PayTransactions" ADD CONSTRAINT "CK_PayTransactions_RefundedAmount_KhongAm" CHECK ("RefundedAmount" >= 0);

ALTER TABLE "PayTransactions" ADD CONSTRAINT "CK_PayTransactions_RefundedAmount_KhongVuotAmount" CHECK ("RefundedAmount" <= "Amount");

CREATE INDEX "IX_PayRefunds_PaymentTransactionId" ON "PayRefunds" ("PaymentTransactionId");

CREATE UNIQUE INDEX "IX_PayRefunds_TenantId_PaymentTransactionId_RefundRequestId" ON "PayRefunds" ("TenantId", "PaymentTransactionId", "RefundRequestId");

DROP INDEX IF EXISTS "IX_PayRefunds_TenantId_PaymentTransactionId_RefundRequestId";
CREATE UNIQUE INDEX "IX_PayRefunds_TenantId_PaymentTransactionId_RefundRequestId"
    ON "PayRefunds" ("TenantId", "PaymentTransactionId", "RefundRequestId") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261018052714_S5_PayRefunds_VaRangBuocHoanTien', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "SalMarketplaceEventLogs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ChannelCode" character varying(32) NOT NULL,
    "ChannelShopId" uuid,
    "ExternalOrderId" character varying(64) NOT NULL,
    "SourceVersion" bigint,
    "PayloadHash" character varying(64) NOT NULL,
    "Outcome" integer NOT NULL,
    "EventKind" character varying(24),
    "MarketplaceStatusRaw" character varying(64),
    "IsFromWebhook" boolean NOT NULL,
    "SourceUpdatedAtUtc" timestamp with time zone,
    "ReceivedAtUtc" timestamp with time zone NOT NULL,
    "FailureCode" character varying(64),
    "FailureMessage" character varying(2000),
    "CorrelationId" character varying(64),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_SalMarketplaceEventLogs" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_SalMktEventLogs_PayloadHash_Hex" CHECK ("PayloadHash" ~ '^[0-9a-f]{64}$'),
    CONSTRAINT "CK_SalMktEventLogs_SourceVersion" CHECK ("SourceVersion" IS NULL OR "SourceVersion" > 0)
);

CREATE INDEX "IX_SalMktEventLogs_TenantId_Channel_Order_Received" ON "SalMarketplaceEventLogs" ("TenantId", "ChannelCode", "ExternalOrderId", "ReceivedAtUtc");

DROP INDEX IF EXISTS "IX_SalMktEventLogs_TenantId_Channel_Order_Ver_Hash_Outcome";

CREATE UNIQUE INDEX "IX_SalMktEventLogs_TenantId_Channel_Order_Ver_Hash_Outcome" ON "SalMarketplaceEventLogs" ("TenantId", "ChannelCode", "ExternalOrderId", "SourceVersion", "PayloadHash", "Outcome") NULLS NOT DISTINCT;

CREATE INDEX "IX_SalMktEventLogs_TenantId_Outcome_Received" ON "SalMarketplaceEventLogs" ("TenantId", "Outcome", "ReceivedAtUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261018082801_Sal005_MarketplaceEventLogs', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ReconRuns" ADD "ConfirmNote" character varying(1024);

ALTER TABLE "ReconRuns" ADD "ConfirmedAtUtc" timestamp with time zone;

ALTER TABLE "ReconRuns" ADD "ConfirmedByUserId" uuid;

ALTER TABLE "ReconRuns" ADD CONSTRAINT "CK_ReconRuns_XacNhan_DuBo" CHECK (("ConfirmedAtUtc" IS NULL) = ("ConfirmedByUserId" IS NULL) AND ("ConfirmedAtUtc" IS NULL OR "ConfirmNote" IS NOT NULL));

CREATE INDEX "IX_ReconRunMismatches_TenantId_DaXuLy_CreationTime" ON "ReconRunMismatches" ("TenantId", "DaXuLy", "CreationTime");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261018104518_S7_XacNhanVaRetentionDoiSoat', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrders" ADD "ClosureVersion" bigint NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "FulfillmentStatus" integer NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "FulfillmentVersion" bigint NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "IsCancelled" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "OrdOrders" ADD "PaymentVersion" bigint NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "ReconciliationStatus" integer NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "ReconciliationVersion" bigint NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "ReturnStatus" integer NOT NULL DEFAULT 0;

CREATE TABLE "OrdStatusHistory" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "OrderId" uuid NOT NULL,
    "Axis" character varying(24) NOT NULL,
    "FromStatus" integer NOT NULL,
    "ToStatus" integer NOT NULL,
    "ActorType" character varying(24) NOT NULL,
    "ActorId" uuid,
    "ReasonCode" character varying(64) NOT NULL,
    "ReasonText" character varying(512),
    "CorrelationId" character varying(64) NOT NULL,
    "EventId" uuid NOT NULL,
    "VersionAfter" bigint NOT NULL,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdStatusHistory" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_OrdStatusHistory_From_Khac_To" CHECK ("FromStatus" <> "ToStatus"),
    CONSTRAINT "FK_OrdStatusHistory_OrdOrders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "OrdOrders" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_OrdOrders_TenantId_FulfillmentStatus_CreationTime" ON "OrdOrders" ("TenantId", "FulfillmentStatus", "CreationTime");

CREATE INDEX "IX_OrdOrders_TenantId_PaymentStatus_CreationTime" ON "OrdOrders" ("TenantId", "PaymentStatus", "CreationTime");

CREATE INDEX "IX_OrdOrders_TenantId_ReconciliationStatus_CreationTime" ON "OrdOrders" ("TenantId", "ReconciliationStatus", "CreationTime");

CREATE INDEX "IX_OrdOrders_TenantId_ReturnStatus_CreationTime" ON "OrdOrders" ("TenantId", "ReturnStatus", "CreationTime");

ALTER TABLE "OrdOrders" ADD CONSTRAINT "CK_OrdOrders_StatusVersions_KhongAm" CHECK ("FulfillmentVersion" >= 0 AND "PaymentVersion" >= 0 AND "ReconciliationVersion" >= 0 AND "ClosureVersion" >= 0);

CREATE INDEX "IX_OrdStatusHistory_OrderId" ON "OrdStatusHistory" ("OrderId");

CREATE INDEX "IX_OrdStatusHistory_TenantId_ActorType_OccurredAtUtc" ON "OrdStatusHistory" ("TenantId", "ActorType", "OccurredAtUtc");

CREATE INDEX "IX_OrdStatusHistory_TenantId_Axis_OccurredAtUtc" ON "OrdStatusHistory" ("TenantId", "Axis", "OccurredAtUtc");

CREATE UNIQUE INDEX "IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter" ON "OrdStatusHistory" ("TenantId", "OrderId", "Axis", "VersionAfter");

CREATE INDEX "IX_OrdStatusHistory_TenantId_OrderId_OccurredAtUtc" ON "OrdStatusHistory" ("TenantId", "OrderId", "OccurredAtUtc");

DROP INDEX IF EXISTS "IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter";

CREATE UNIQUE INDEX "IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter"
                  ON "OrdStatusHistory" ("TenantId", "OrderId", "Axis", "VersionAfter")
                  NULLS NOT DISTINCT;

UPDATE "OrdOrders" SET
                    "FulfillmentStatus" = CASE "Status"
                        WHEN 0 THEN 0 WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 4
                        WHEN 4 THEN 5 WHEN 5 THEN 0 WHEN 6 THEN 8 ELSE 0 END,
                    "ReturnStatus" = CASE "Status" WHEN 5 THEN 5 WHEN 6 THEN 4 ELSE 0 END,
                    "IsCancelled" = ("Status" = 5),
                    "ReconciliationStatus" = CASE WHEN "GrandTotal" > 0 THEN 1 ELSE 0 END;

INSERT INTO "OrdStatusHistory"
                    ("Id", "TenantId", "OrderId", "Axis", "FromStatus", "ToStatus",
                     "ActorType", "ActorId", "ReasonCode", "ReasonText", "CorrelationId",
                     "EventId", "VersionAfter", "OccurredAtUtc", "CreationTime", "IsDeleted")
                  SELECT gen_random_uuid(), o."TenantId", o."Id", 'Fulfillment', 0, o."FulfillmentStatus",
                         'SystemJob', NULL, 'BackfillMigration', 'Backfill SAL-003', 'migration-sal003',
                         gen_random_uuid(), 1, now(), now(), false
                  FROM "OrdOrders" o WHERE o."FulfillmentStatus" <> 0;

INSERT INTO "OrdStatusHistory"
                    ("Id", "TenantId", "OrderId", "Axis", "FromStatus", "ToStatus",
                     "ActorType", "ActorId", "ReasonCode", "ReasonText", "CorrelationId",
                     "EventId", "VersionAfter", "OccurredAtUtc", "CreationTime", "IsDeleted")
                  SELECT gen_random_uuid(), o."TenantId", o."Id", 'Closure', 0, o."ReturnStatus",
                         'SystemJob', NULL, 'BackfillMigration', 'Backfill SAL-003', 'migration-sal003',
                         gen_random_uuid(), 1, now(), now(), false
                  FROM "OrdOrders" o WHERE o."ReturnStatus" IN (4, 5);

INSERT INTO "OrdStatusHistory"
                    ("Id", "TenantId", "OrderId", "Axis", "FromStatus", "ToStatus",
                     "ActorType", "ActorId", "ReasonCode", "ReasonText", "CorrelationId",
                     "EventId", "VersionAfter", "OccurredAtUtc", "CreationTime", "IsDeleted")
                  SELECT gen_random_uuid(), o."TenantId", o."Id", 'Payment', 0, o."PaymentStatus",
                         'SystemJob', NULL, 'BackfillMigration', 'Backfill SAL-003', 'migration-sal003',
                         gen_random_uuid(), 1, now(), now(), false
                  FROM "OrdOrders" o WHERE o."PaymentStatus" <> 0;

UPDATE "OrdOrders" SET "FulfillmentVersion" = 1 WHERE "FulfillmentStatus" <> 0;

UPDATE "OrdOrders" SET "ClosureVersion" = 1 WHERE "ReturnStatus" IN (4, 5);

UPDATE "OrdOrders" SET "PaymentVersion" = 1 WHERE "PaymentStatus" <> 0;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261024021355_Sal003_OrderStateMachine_History', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AbpEventInbox" (
    "Id" uuid NOT NULL,
    "ExtraProperties" text NOT NULL,
    "MessageId" text NOT NULL,
    "EventName" character varying(256) NOT NULL,
    "EventData" bytea NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "Status" integer NOT NULL,
    "HandledTime" timestamp with time zone,
    "RetryCount" integer NOT NULL,
    "NextRetryTime" timestamp with time zone,
    CONSTRAINT "PK_AbpEventInbox" PRIMARY KEY ("Id")
);

CREATE TABLE "AbpEventOutbox" (
    "Id" uuid NOT NULL,
    "ExtraProperties" text NOT NULL,
    "EventName" character varying(256) NOT NULL,
    "EventData" bytea NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AbpEventOutbox" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_AbpEventInbox_MessageId" ON "AbpEventInbox" ("MessageId");

CREATE INDEX "IX_AbpEventInbox_Status_CreationTime" ON "AbpEventInbox" ("Status", "CreationTime");

CREATE INDEX "IX_AbpEventOutbox_CreationTime" ON "AbpEventOutbox" ("CreationTime");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261024045237_AbpEventBusOutboxInbox', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrders" DROP CONSTRAINT "CK_OrdOrders_StatusVersions_KhongAm";

ALTER TABLE "OrdOrders" ADD "RowVersion" bigint NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD CONSTRAINT "CK_OrdOrders_StatusVersions_KhongAm" CHECK ("FulfillmentVersion" >= 0 AND "PaymentVersion" >= 0 AND "ReconciliationVersion" >= 0 AND "ClosureVersion" >= 0 AND "RowVersion" >= 0);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261024053040_Sal003_RowVersion', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "CatBrands" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Slug" character varying(256) NOT NULL,
    "Description" character varying(2048),
    "LogoUrl" character varying(1024),
    "IsActive" boolean NOT NULL,
    "SortOrder" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatBrands" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_CatProducts_BrandId" ON "CatProducts" ("BrandId");

CREATE UNIQUE INDEX "IX_CatBrands_TenantId_Code" ON "CatBrands" ("TenantId", "Code");

DROP INDEX "IX_CatBrands_TenantId_Code";

CREATE UNIQUE INDEX "IX_CatBrands_TenantId_Code"
ON "CatBrands" ("TenantId", "Code") NULLS NOT DISTINCT;

CREATE INDEX "IX_CatBrands_TenantId_HoatDong_ThuTu" ON "CatBrands" ("TenantId", "IsActive", "SortOrder");

CREATE UNIQUE INDEX "IX_CatBrands_TenantId_Slug" ON "CatBrands" ("TenantId", "Slug");

DROP INDEX "IX_CatBrands_TenantId_Slug";

CREATE UNIQUE INDEX "IX_CatBrands_TenantId_Slug"
ON "CatBrands" ("TenantId", "Slug") NULLS NOT DISTINCT;

ALTER TABLE "CatProducts" ADD CONSTRAINT "FK_CatProducts_CatBrands_BrandId" FOREIGN KEY ("BrandId") REFERENCES "CatBrands" ("Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261027023328_Brand_CatBrands', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "PayTransactions" ADD "ProviderCreateDateGmt7" character(14);

ALTER TABLE "PayTransactions" ADD "ProviderCreateDateUtc" timestamp with time zone;

CREATE TABLE "RecPaymentReconciliationRuns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Status" integer NOT NULL,
    "TriggeredBy" integer NOT NULL,
    "TriggeredByUserId" uuid,
    "PeriodFromUtc" timestamp with time zone NOT NULL,
    "PeriodToUtc" timestamp with time zone NOT NULL,
    "StartedAtUtc" timestamp with time zone NOT NULL,
    "FinishedAtUtc" timestamp with time zone,
    "LineTotal" integer NOT NULL,
    "LineMatched" integer NOT NULL,
    "LineSkipped" integer NOT NULL,
    "DiscrepancyCount" integer NOT NULL,
    "FailureCode" character varying(64),
    "CorrelationId" character varying(128),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_RecPaymentReconciliationRuns" PRIMARY KEY ("Id")
);

CREATE TABLE "RecPaymentDiscrepancies" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RunId" uuid NOT NULL,
    "LineId" uuid NOT NULL,
    "PaymentTransactionId" uuid NOT NULL,
    "OrderId" uuid,
    "ProviderCode" character varying(32) NOT NULL,
    "MerchantReference" character varying(64) NOT NULL,
    "Kind" integer NOT NULL,
    "Severity" integer NOT NULL,
    "LocalAmountMinorUnits" bigint,
    "ProviderAmountMinorUnits" bigint,
    "Currency" character(3) NOT NULL,
    "Status" integer NOT NULL,
    "AcknowledgedBy" uuid,
    "AcknowledgedAtUtc" timestamp with time zone,
    "ResolvedBy" uuid,
    "ResolvedAtUtc" timestamp with time zone,
    "ResolutionNote" character varying(2048),
    "IgnoreReason" character varying(64),
    "DetectedAtUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(128),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_RecPaymentDiscrepancies" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RecPaymentDiscrepancies_RecPaymentReconciliationRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "RecPaymentReconciliationRuns" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "RecPaymentReconciliationLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RunId" uuid NOT NULL,
    "PaymentTransactionId" uuid NOT NULL,
    "ProviderCode" character varying(32) NOT NULL,
    "MerchantReference" character varying(64) NOT NULL,
    "RequestId" character varying(32) NOT NULL,
    "Status" integer NOT NULL,
    "SkipReason" character varying(64),
    "AttemptCount" integer NOT NULL,
    "LocalStatus" integer NOT NULL,
    "LocalAmountMinorUnits" bigint NOT NULL,
    "ProviderResponseCode" character varying(8),
    "ProviderTransactionStatus" character varying(8),
    "ProviderAmountMinorUnits" bigint,
    "ProviderTransactionNo" character varying(32),
    "ProviderPayDateUtc" timestamp with time zone,
    "ProviderPayDateGmt7" character(14),
    "ProviderTransactionType" character varying(8),
    "FailureCode" character varying(64),
    "FailureMessage" character varying(1024),
    "DiscrepancyId" uuid,
    "CheckedAtUtc" timestamp with time zone,
    "CorrelationId" character varying(128),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_RecPaymentReconciliationLines" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RecPaymentReconciliationLines_RecPaymentReconciliationRuns_~" FOREIGN KEY ("RunId") REFERENCES "RecPaymentReconciliationRuns" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_RecPayDiscrepancies_TenantId_Run" ON "RecPaymentDiscrepancies" ("TenantId", "RunId");

CREATE INDEX "IX_RecPayDiscrepancies_TenantId_Status_Severity" ON "RecPaymentDiscrepancies" ("TenantId", "Status", "Severity");

CREATE INDEX "IX_RecPaymentDiscrepancies_RunId" ON "RecPaymentDiscrepancies" ("RunId");

CREATE UNIQUE INDEX "IX_RecPayLines_TenantId_Run_GiaoDich" ON "RecPaymentReconciliationLines" ("TenantId", "RunId", "PaymentTransactionId");

DROP INDEX "IX_RecPayLines_TenantId_Run_GiaoDich";

CREATE UNIQUE INDEX "IX_RecPayLines_TenantId_Run_GiaoDich"
ON "RecPaymentReconciliationLines" ("TenantId", "RunId", "PaymentTransactionId") NULLS NOT DISTINCT;

CREATE INDEX "IX_RecPayLines_TenantId_Run_Status" ON "RecPaymentReconciliationLines" ("TenantId", "RunId", "Status");

CREATE INDEX "IX_RecPaymentReconciliationLines_RunId" ON "RecPaymentReconciliationLines" ("RunId");

CREATE INDEX "IX_RecPayRuns_TenantId_PeriodFrom" ON "RecPaymentReconciliationRuns" ("TenantId", "PeriodFromUtc");

CREATE INDEX "IX_RecPayRuns_TenantId_Status_Started" ON "RecPaymentReconciliationRuns" ("TenantId", "Status", "StartedAtUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261027063648_Rec001_PaymentReconciliation', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PrcCostPrices" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Sku" character varying(64) NOT NULL,
    "AmountValue" numeric(18,4) NOT NULL,
    "CurrencyCode" character varying(8) NOT NULL,
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "ApprovedBy" uuid,
    "ApprovedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcCostPrices" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PrcCostPrices_Amount_KhongAm" CHECK ("AmountValue" >= 0),
    CONSTRAINT "CK_PrcCostPrices_Currency_HopLe" CHECK ("CurrencyCode" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_PrcCostPrices_EffectiveRange" CHECK ("EffectiveTo" IS NULL OR "EffectiveTo" >= "EffectiveFrom")
);

CREATE UNIQUE INDEX "IX_PrcCostPrices_TenantId_Sku_EffectiveFrom" ON "PrcCostPrices" ("TenantId", "Sku", "EffectiveFrom");

CREATE INDEX "IX_PrcCostPrices_TenantId_Sku_EffectiveTo" ON "PrcCostPrices" ("TenantId", "Sku", "EffectiveTo");

DROP INDEX "IX_PrcCostPrices_TenantId_Sku_EffectiveFrom";

CREATE UNIQUE INDEX "IX_PrcCostPrices_TenantId_Sku_EffectiveFrom" ON "PrcCostPrices" ("TenantId", "Sku", "EffectiveFrom") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261028031842_Gd1S12_CostPrice', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "InvStockReservations" ADD "ChannelCode" character varying(32);

CREATE TABLE "InvStockAllotmentLedgers" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "StockAllotmentId" uuid NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "QuantityDelta" integer NOT NULL,
    "AllottedAfter" integer NOT NULL,
    "Reason" integer NOT NULL,
    "ReferenceType" character varying(64),
    "ReferenceId" character varying(128),
    "IdempotencyKey" character varying(256),
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "PerformedByUserId" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockAllotmentLedgers" PRIMARY KEY ("Id")
);

CREATE TABLE "InvStockAllotments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "AllottedQuantity" integer NOT NULL,
    "ReservedQuantity" integer NOT NULL,
    "Priority" integer NOT NULL,
    "Status" integer NOT NULL,
    "FrozenAtUtc" timestamp with time zone,
    "FrozenByUserId" uuid,
    "ReleasedAtUtc" timestamp with time zone,
    "ReleaseReason" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_InvStockAllotments" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_InvStockAllotments_DongBang_CoDauVet" CHECK ("Status" <> 1 OR ("FrozenAtUtc" IS NOT NULL AND "FrozenByUserId" IS NOT NULL)),
    CONSTRAINT "CK_InvStockAllotments_Nha_CoLyDo" CHECK ("Status" <> 2 OR "ReleaseReason" IS NOT NULL),
    CONSTRAINT "CK_InvStockAllotments_Reserved_KhongVuotAllotted" CHECK ("ReservedQuantity" <= "AllottedQuantity"),
    CONSTRAINT "CK_InvStockAllotments_SoLuong_KhongAm" CHECK ("AllottedQuantity" >= 0 AND "ReservedQuantity" >= 0)
);

CREATE UNIQUE INDEX "IX_InvStockAllotmentLedgers_TenantId_IdempotencyKey" ON "InvStockAllotmentLedgers" ("TenantId", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;

CREATE INDEX "IX_InvStockAllotmentLedgers_TenantId_Kenh_OccurredAtUtc" ON "InvStockAllotmentLedgers" ("TenantId", "ChannelCode", "OccurredAtUtc");

CREATE INDEX "IX_InvStockAllotmentLedgers_TenantId_Kho_Sku_OccurredAtUtc" ON "InvStockAllotmentLedgers" ("TenantId", "WarehouseId", "Sku", "OccurredAtUtc");

CREATE INDEX "IX_InvStockAllotments_TenantId_Kenh_Status" ON "InvStockAllotments" ("TenantId", "ChannelCode", "Status");

CREATE INDEX "IX_InvStockAllotments_TenantId_Kho_Sku" ON "InvStockAllotments" ("TenantId", "WarehouseId", "Sku");

CREATE UNIQUE INDEX "IX_InvStockAllotments_TenantId_Kho_Sku_Kenh" ON "InvStockAllotments" ("TenantId", "WarehouseId", "Sku", "ChannelCode");

DROP INDEX "IX_InvStockAllotments_TenantId_Kho_Sku_Kenh";

CREATE UNIQUE INDEX "IX_InvStockAllotments_TenantId_Kho_Sku_Kenh" ON "InvStockAllotments" ("TenantId", "WarehouseId", "Sku", "ChannelCode") NULLS NOT DISTINCT;

DROP INDEX "IX_InvStockAllotmentLedgers_TenantId_IdempotencyKey";

CREATE UNIQUE INDEX "IX_InvStockAllotmentLedgers_TenantId_IdempotencyKey" ON "InvStockAllotmentLedgers" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT WHERE "IdempotencyKey" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261028035801_Gd1S13_StockAllotment', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrderLines" ADD "ReturnedQuantity" integer NOT NULL DEFAULT 0;

CREATE TABLE "OrdReturns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "OrderId" uuid NOT NULL,
    "ReturnNumber" character varying(64) NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "Status" integer NOT NULL,
    "GoodsStatus" integer NOT NULL,
    "ReasonCode" character varying(64) NOT NULL,
    "ReasonText" character varying(512),
    "WarehouseId" uuid NOT NULL,
    "RefundMethod" integer NOT NULL,
    "RefundedAmount" numeric(18,4) NOT NULL,
    "RefundCurrency" character varying(8) NOT NULL,
    "RequestedByActorType" character varying(24) NOT NULL,
    "RequestedByActorId" uuid,
    "IdempotencyKey" character varying(256) NOT NULL,
    "PayloadHash" character varying(64) NOT NULL,
    "Version" bigint NOT NULL,
    "CorrelationId" character varying(64) NOT NULL,
    "ReceivedAtUtc" timestamp with time zone,
    "ClosedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdReturns" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_OrdReturns_Dong_CoMoc" CHECK ("Status" <> 5 OR "ClosedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_OrdReturns_NhanHang_CoMoc" CHECK ("Status" <> 4 OR "ReceivedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_OrdReturns_RefundedAmount_KhongAm" CHECK ("RefundedAmount" >= 0)
);

CREATE TABLE "OrdReturnHistory" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ReturnId" uuid NOT NULL,
    "Axis" character varying(24) NOT NULL,
    "FromStatus" integer NOT NULL,
    "ToStatus" integer NOT NULL,
    "ActorType" character varying(24) NOT NULL,
    "ActorId" uuid,
    "ReasonCode" character varying(64) NOT NULL,
    "ReasonText" character varying(512),
    "CorrelationId" character varying(64) NOT NULL,
    "EventId" uuid NOT NULL,
    "VersionAfter" bigint NOT NULL,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdReturnHistory" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_OrdReturnHistory_PhaiDoiTrangThai" CHECK ("FromStatus" <> "ToStatus"),
    CONSTRAINT "FK_OrdReturnHistory_OrdReturns_ReturnId" FOREIGN KEY ("ReturnId") REFERENCES "OrdReturns" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "OrdReturnLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ReturnId" uuid NOT NULL,
    "OrderLineId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Quantity" integer NOT NULL,
    "ReceivedQuantity" integer NOT NULL,
    "Disposition" integer NOT NULL,
    "UnitPriceSnapshot" numeric(18,4) NOT NULL,
    "DiscountAmountSnapshot" numeric(18,4) NOT NULL,
    "TaxAmountSnapshot" numeric(18,4) NOT NULL,
    "RefundAmount" numeric(18,4) NOT NULL,
    "LedgerEntryId" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_OrdReturnLines" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_OrdReturnLines_Disposition_ChiSauKhiNhan" CHECK ("Disposition" = 0 OR "ReceivedQuantity" > 0),
    CONSTRAINT "CK_OrdReturnLines_Nhan_HopLe" CHECK ("ReceivedQuantity" >= 0 AND "ReceivedQuantity" <= "Quantity"),
    CONSTRAINT "CK_OrdReturnLines_SoLuong_HopLe" CHECK ("Quantity" > 0),
    CONSTRAINT "FK_OrdReturnLines_OrdReturns_ReturnId" FOREIGN KEY ("ReturnId") REFERENCES "OrdReturns" ("Id") ON DELETE RESTRICT
);

ALTER TABLE "OrdOrderLines" ADD CONSTRAINT "CK_OrdOrderLines_ReturnedQuantity_HopLe" CHECK ("ReturnedQuantity" >= 0 AND "ReturnedQuantity" <= "Quantity");

CREATE INDEX "IX_OrdReturnHistory_ReturnId" ON "OrdReturnHistory" ("ReturnId");

CREATE UNIQUE INDEX "IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter" ON "OrdReturnHistory" ("TenantId", "ReturnId", "Axis", "VersionAfter");

CREATE INDEX "IX_OrdReturnHistory_TenantId_ReturnId_OccurredAtUtc" ON "OrdReturnHistory" ("TenantId", "ReturnId", "OccurredAtUtc");

CREATE INDEX "IX_OrdReturnLines_ReturnId" ON "OrdReturnLines" ("ReturnId");

CREATE UNIQUE INDEX "IX_OrdReturnLines_TenantId_ReturnId_OrderLineId" ON "OrdReturnLines" ("TenantId", "ReturnId", "OrderLineId");

CREATE UNIQUE INDEX "IX_OrdReturns_TenantId_IdempotencyKey" ON "OrdReturns" ("TenantId", "IdempotencyKey");

CREATE INDEX "IX_OrdReturns_TenantId_OrderId_CreationTime" ON "OrdReturns" ("TenantId", "OrderId", "CreationTime");

CREATE UNIQUE INDEX "IX_OrdReturns_TenantId_ReturnNumber" ON "OrdReturns" ("TenantId", "ReturnNumber");

CREATE INDEX "IX_OrdReturns_TenantId_Status_GoodsStatus" ON "OrdReturns" ("TenantId", "Status", "GoodsStatus");

DROP INDEX "IX_OrdReturns_TenantId_ReturnNumber";

CREATE UNIQUE INDEX "IX_OrdReturns_TenantId_ReturnNumber" ON "OrdReturns" ("TenantId", "ReturnNumber") NULLS NOT DISTINCT;

DROP INDEX "IX_OrdReturns_TenantId_IdempotencyKey";

CREATE UNIQUE INDEX "IX_OrdReturns_TenantId_IdempotencyKey" ON "OrdReturns" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

DROP INDEX "IX_OrdReturnLines_TenantId_ReturnId_OrderLineId";

CREATE UNIQUE INDEX "IX_OrdReturnLines_TenantId_ReturnId_OrderLineId" ON "OrdReturnLines" ("TenantId", "ReturnId", "OrderLineId") NULLS NOT DISTINCT;

DROP INDEX "IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter";

CREATE UNIQUE INDEX "IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter" ON "OrdReturnHistory" ("TenantId", "ReturnId", "Axis", "VersionAfter") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261028041254_Gd1S14_OrderReturn', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "MsgDeadLetters" ADD "ReplayCount" integer NOT NULL DEFAULT 0;

ALTER TABLE "MsgDeadLetters" ADD "ReplayedAtUtc" timestamp with time zone;

ALTER TABLE "MsgDeadLetters" ADD "ReplayedBy" character varying(256);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261029033402_Xc002_DlqReplay', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "CatProducts" ADD "ExternalId" character varying(64);

ALTER TABLE "CatProducts" ADD "IsHot" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "CatProducts" ADD "IsNew" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "CatProducts" ADD "ParentId" uuid;

ALTER TABLE "CatProducts" ADD "StorageTimeDays" integer;

ALTER TABLE "CatProducts" ADD "Type" integer NOT NULL DEFAULT 1;

ALTER TABLE "CatProducts" ADD "VatMode" integer NOT NULL DEFAULT 2;

ALTER TABLE "CatProducts" ADD "VatPercent" numeric(5,2);

ALTER TABLE "CatProducts" ADD "WarrantyMonths" integer;

ALTER TABLE "CatProducts" ADD "WeightGram" integer;

CREATE TABLE "CatComboComponents" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ComboProductId" uuid NOT NULL,
    "ComponentProductId" uuid NOT NULL,
    "Quantity" numeric(18,3) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatComboComponents" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CatComboComponents_Quantity_Duong" CHECK ("Quantity" > 0),
    CONSTRAINT "FK_CatComboComponents_CatProducts_ComboProductId" FOREIGN KEY ("ComboProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatComboComponents_CatProducts_ComponentProductId" FOREIGN KEY ("ComponentProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatPackageComponents" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PackageProductId" uuid NOT NULL,
    "ComponentProductId" uuid NOT NULL,
    "Quantity" numeric(18,3) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatPackageComponents" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CatPackageComponents_Quantity_Duong" CHECK ("Quantity" > 0),
    CONSTRAINT "FK_CatPackageComponents_CatProducts_ComponentProductId" FOREIGN KEY ("ComponentProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatPackageComponents_CatProducts_PackageProductId" FOREIGN KEY ("PackageProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProdBatches" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "Code" character varying(64) NOT NULL,
    "ManufactureDate" timestamp with time zone,
    "ExpiredDate" timestamp with time zone,
    "PriorWarningDays" integer,
    "IsActive" boolean NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProdBatches" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CatProdBatches_Ngay_Khoang" CHECK ("ManufactureDate" IS NULL OR "ExpiredDate" IS NULL OR "ManufactureDate" <= "ExpiredDate"),
    CONSTRAINT "FK_CatProdBatches_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProductTags" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "Name" character varying(64) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductTags" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductTags_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProductUnits" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "Name" character varying(64) NOT NULL,
    "ConversionFactor" numeric(18,4) NOT NULL,
    "Barcode" character varying(64),
    "IsBase" boolean NOT NULL,
    "SalePrice" numeric(18,4) NOT NULL,
    "ImportPrice" numeric(18,4),
    "WholesalePrice" numeric(18,4),
    "OldPrice" numeric(18,4),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductUnits" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CatProdUnits_ConversionFactor_Duong" CHECK ("ConversionFactor" > 0),
    CONSTRAINT "CK_CatProdUnits_SalePrice_KhongAm" CHECK ("SalePrice" >= 0),
    CONSTRAINT "FK_CatProductUnits_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "CatProductImeis" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProductId" uuid NOT NULL,
    "Serial" character varying(64) NOT NULL,
    "Status" integer NOT NULL,
    "WarehouseId" uuid,
    "BatchId" uuid,
    "ImportBillId" uuid,
    "SoldBillId" uuid,
    "WarrantyUntil" timestamp with time zone,
    "Note" character varying(512),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatProductImeis" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatProductImeis_CatProdBatches_BatchId" FOREIGN KEY ("BatchId") REFERENCES "CatProdBatches" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CatProductImeis_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_CatProducts_ParentId" ON "CatProducts" ("ParentId");

CREATE INDEX "IX_CatProducts_TenantId_ExternalId" ON "CatProducts" ("TenantId", "ExternalId");

CREATE INDEX "IX_CatProducts_TenantId_ParentId" ON "CatProducts" ("TenantId", "ParentId");

ALTER TABLE "CatProducts" ADD CONSTRAINT "CK_CatProducts_VatPercent_Khoang" CHECK ("VatPercent" IS NULL OR ("VatPercent" >= -100 AND "VatPercent" <= 100));

CREATE INDEX "IX_CatComboComponents_ComboProductId" ON "CatComboComponents" ("ComboProductId");

CREATE INDEX "IX_CatComboComponents_ComponentProductId" ON "CatComboComponents" ("ComponentProductId");

CREATE UNIQUE INDEX "IX_CatComboComponents_TenantId_Combo_Component" ON "CatComboComponents" ("TenantId", "ComboProductId", "ComponentProductId");

CREATE INDEX "IX_CatPackageComponents_ComponentProductId" ON "CatPackageComponents" ("ComponentProductId");

CREATE INDEX "IX_CatPackageComponents_PackageProductId" ON "CatPackageComponents" ("PackageProductId");

CREATE UNIQUE INDEX "IX_CatPackageComponents_TenantId_Package_Component" ON "CatPackageComponents" ("TenantId", "PackageProductId", "ComponentProductId");

CREATE INDEX "IX_CatProdBatches_ProductId" ON "CatProdBatches" ("ProductId");

CREATE INDEX "IX_CatProdBatches_TenantId_ExpiredDate" ON "CatProdBatches" ("TenantId", "ExpiredDate");

CREATE UNIQUE INDEX "IX_CatProdBatches_TenantId_ProductId_Code" ON "CatProdBatches" ("TenantId", "ProductId", "Code");

CREATE INDEX "IX_CatProdImeis_TenantId_ProductId_Status" ON "CatProductImeis" ("TenantId", "ProductId", "Status");

CREATE UNIQUE INDEX "IX_CatProdImeis_TenantId_Serial" ON "CatProductImeis" ("TenantId", "Serial");

CREATE INDEX "IX_CatProductImeis_BatchId" ON "CatProductImeis" ("BatchId");

CREATE INDEX "IX_CatProductImeis_ProductId" ON "CatProductImeis" ("ProductId");

CREATE INDEX "IX_CatProductTags_ProductId" ON "CatProductTags" ("ProductId");

CREATE INDEX "IX_CatProductTags_TenantId_Name" ON "CatProductTags" ("TenantId", "Name");

CREATE UNIQUE INDEX "IX_CatProductTags_TenantId_ProductId_Name" ON "CatProductTags" ("TenantId", "ProductId", "Name");

CREATE INDEX "IX_CatProductUnits_ProductId" ON "CatProductUnits" ("ProductId");

CREATE UNIQUE INDEX "IX_CatProdUnits_MotDonViGoc" ON "CatProductUnits" ("TenantId", "ProductId") WHERE "IsBase";

CREATE UNIQUE INDEX "IX_CatProdUnits_TenantId_Barcode" ON "CatProductUnits" ("TenantId", "Barcode") WHERE "Barcode" IS NOT NULL;

CREATE UNIQUE INDEX "IX_CatProdUnits_TenantId_ProductId_Name" ON "CatProductUnits" ("TenantId", "ProductId", "Name");

ALTER TABLE "CatProducts" ADD CONSTRAINT "FK_CatProducts_CatProducts_ParentId" FOREIGN KEY ("ParentId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT;

DROP INDEX "IX_CatProdUnits_TenantId_ProductId_Name";

CREATE UNIQUE INDEX "IX_CatProdUnits_TenantId_ProductId_Name" ON "CatProductUnits" ("TenantId", "ProductId", "Name") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdUnits_TenantId_Barcode";

CREATE UNIQUE INDEX "IX_CatProdUnits_TenantId_Barcode" ON "CatProductUnits" ("TenantId", "Barcode") NULLS NOT DISTINCT WHERE "Barcode" IS NOT NULL;

DROP INDEX "IX_CatProdUnits_MotDonViGoc";

CREATE UNIQUE INDEX "IX_CatProdUnits_MotDonViGoc" ON "CatProductUnits" ("TenantId", "ProductId") NULLS NOT DISTINCT WHERE "IsBase";

DROP INDEX "IX_CatProdImeis_TenantId_Serial";

CREATE UNIQUE INDEX "IX_CatProdImeis_TenantId_Serial" ON "CatProductImeis" ("TenantId", "Serial") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProdBatches_TenantId_ProductId_Code";

CREATE UNIQUE INDEX "IX_CatProdBatches_TenantId_ProductId_Code" ON "CatProdBatches" ("TenantId", "ProductId", "Code") NULLS NOT DISTINCT;

DROP INDEX "IX_CatComboComponents_TenantId_Combo_Component";

CREATE UNIQUE INDEX "IX_CatComboComponents_TenantId_Combo_Component" ON "CatComboComponents" ("TenantId", "ComboProductId", "ComponentProductId") NULLS NOT DISTINCT;

DROP INDEX "IX_CatPackageComponents_TenantId_Package_Component";

CREATE UNIQUE INDEX "IX_CatPackageComponents_TenantId_Package_Component" ON "CatPackageComponents" ("TenantId", "PackageProductId", "ComponentProductId") NULLS NOT DISTINCT;

DROP INDEX "IX_CatProductTags_TenantId_ProductId_Name";

CREATE UNIQUE INDEX "IX_CatProductTags_TenantId_ProductId_Name" ON "CatProductTags" ("TenantId", "ProductId", "Name") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261102085805_Wp03_Catalog_NhanhModel', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrderLines" ADD "ProductId" uuid;

CREATE TABLE "CatVariantMaps" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "VariantId" uuid NOT NULL,
    "ProductId" uuid NOT NULL,
    "UnitId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CatVariantMaps" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CatVariantMaps_CatProducts_ProductId" FOREIGN KEY ("ProductId") REFERENCES "CatProducts" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_OrdOrderLines_TenantId_ProductId" ON "OrdOrderLines" ("TenantId", "ProductId");

CREATE INDEX "IX_CatVariantMaps_ProductId" ON "CatVariantMaps" ("ProductId");

CREATE INDEX "IX_CatVariantMaps_TenantId_ProductId" ON "CatVariantMaps" ("TenantId", "ProductId");

CREATE INDEX "IX_CatVariantMaps_TenantId_Sku" ON "CatVariantMaps" ("TenantId", "Sku");

CREATE UNIQUE INDEX "IX_CatVariantMaps_TenantId_VariantId" ON "CatVariantMaps" ("TenantId", "VariantId");

DROP INDEX "IX_CatVariantMaps_TenantId_VariantId";

CREATE UNIQUE INDEX "IX_CatVariantMaps_TenantId_VariantId" ON "CatVariantMaps" ("TenantId", "VariantId") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261102093528_Wp03_Catalog_Backfill_OrderLineProductId', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "InvStockDocuments" ADD "CounterpartyId" uuid;

ALTER TABLE "InvStockDocuments" ADD "CounterpartyType" integer;

ALTER TABLE "InvStockDocuments" ADD "Direction" integer;

ALTER TABLE "InvStockDocuments" ADD "DiscountAmount" numeric(18,4);

ALTER TABLE "InvStockDocuments" ADD "Mode" integer;

ALTER TABLE "InvStockDocuments" ADD "PaidAmount" numeric(18,4);

ALTER TABLE "InvStockDocuments" ADD "RefId" character varying(128);

ALTER TABLE "InvStockDocuments" ADD "RefType" character varying(64);

ALTER TABLE "InvStockDocumentLines" ADD "BatchId" uuid;

ALTER TABLE "InvStockDocumentLines" ADD "ImeiSerials" character varying(4000);

ALTER TABLE "InvStockDocumentLines" ADD "UnitId" uuid;

ALTER TABLE "InvStockDocumentLines" ADD "VatPercent" numeric(5,2);

ALTER TABLE "InvItems" ADD "Damaged" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "Holding" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "PreOrder" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "Shipping" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "Transferring" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "WaitingInbound" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "Warranty" integer NOT NULL DEFAULT 0;

ALTER TABLE "InvItems" ADD "WarrantyHolding" integer NOT NULL DEFAULT 0;

CREATE INDEX "IX_InvStockDocuments_TenantId_Huong_Status_OccurredAtUtc" ON "InvStockDocuments" ("TenantId", "Direction", "Status", "OccurredAtUtc");

CREATE UNIQUE INDEX "IX_InvStockDocuments_TenantId_IdempotencyKey" ON "InvStockDocuments" ("TenantId", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;

DROP INDEX IF EXISTS "IX_InvStockDocuments_TenantId_IdempotencyKey";

CREATE UNIQUE INDEX "IX_InvStockDocuments_TenantId_IdempotencyKey" ON "InvStockDocuments" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT WHERE "IdempotencyKey" IS NOT NULL;

ALTER TABLE "InvStockDocuments" ADD CONSTRAINT "CK_InvStockDocuments_Direction_HopLe" CHECK ("Direction" IS NULL OR "Direction" IN (1, 2));

ALTER TABLE "InvStockDocuments" ADD CONSTRAINT "CK_InvStockDocuments_Mode_HopLe" CHECK ("Mode" IS NULL OR "Mode" IN (1, 2, 3, 4, 5, 6, 8, 10, 13, 14, 15, 16, 17, 18, 19));

ALTER TABLE "InvStockDocuments" ADD CONSTRAINT "CK_InvStockDocuments_Tien_KhongAm" CHECK (("DiscountAmount" IS NULL OR "DiscountAmount" >= 0) AND ("PaidAmount" IS NULL OR "PaidAmount" >= 0));

ALTER TABLE "InvStockDocumentLines" ADD CONSTRAINT "CK_InvStockDocumentLines_VatPercent_HopLe" CHECK ("VatPercent" IS NULL OR ("VatPercent" >= 0 AND "VatPercent" <= 100));

ALTER TABLE "InvItems" ADD CONSTRAINT "CK_InvItems_Chieu_KhongAm" CHECK ("Transferring" >= 0 AND "Shipping" >= 0 AND "Holding" >= 0 AND "Damaged" >= 0 AND "Warranty" >= 0 AND "WarrantyHolding" >= 0 AND "PreOrder" >= 0 AND "WaitingInbound" >= 0);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261102095854_Wp04_Inventory_Buckets_Mode', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ReconRunMismatches" ALTER COLUMN "TongSoCai" TYPE numeric(18,3);

ALTER TABLE "ReconRunMismatches" ALTER COLUMN "OnHand" TYPE numeric(18,3);

ALTER TABLE "ReconRunMismatches" ALTER COLUMN "ChenhLech" TYPE numeric(18,3);

ALTER TABLE "InvStockLedger" ALTER COLUMN "QuantityDelta" TYPE numeric(18,3);

ALTER TABLE "InvStockLedger" ALTER COLUMN "BalanceAfter" TYPE numeric(18,3);

ALTER TABLE "InvStockDocumentLines" ALTER COLUMN "Quantity" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "WarrantyHolding" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Warranty" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "WaitingInbound" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Transferring" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Shipping" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Reserved" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "PreOrder" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "OnHand" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Holding" TYPE numeric(18,3);

ALTER TABLE "InvItems" ALTER COLUMN "Damaged" TYPE numeric(18,3);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261102102215_Wp04b_SoLuong_Decimal', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "InvStockDocumentLines" ADD "UnitPrice" numeric(18,2);

ALTER TABLE "InvStockDocumentLines" ADD CONSTRAINT "CK_InvStockDocumentLines_UnitPrice_KhongAm" CHECK ("UnitPrice" IS NULL OR "UnitPrice" >= 0);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261103033818_Wp04c_Tien_PhieuKho', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdOrders" ADD "CarrierCode" character varying(32);

ALTER TABLE "OrdOrders" ADD "CodAmount" numeric(18,4);

ALTER TABLE "OrdOrders" ADD "PackerId" uuid;

ALTER TABLE "OrdOrders" ADD "ReasonCode" integer;

ALTER TABLE "OrdOrders" ADD "SaleStaffId" uuid;

ALTER TABLE "OrdOrders" ADD "ShippingFeeActual" numeric(18,4);

ALTER TABLE "OrdOrders" ADD "ShippingFeeCustomer" numeric(18,4);

ALTER TABLE "OrdOrders" ADD "Source" integer NOT NULL DEFAULT 1;

ALTER TABLE "OrdOrders" ADD "TrackingNumber" character varying(64);

ALTER TABLE "OrdOrders" ADD "Type" integer NOT NULL DEFAULT 1;

ALTER TABLE "OrdOrders" ADD "WarehouseId" uuid;

ALTER TABLE "OrdOrders" ADD "WeightGram" integer;

CREATE INDEX "IX_OrdOrders_TenantId_TrackingNumber" ON "OrdOrders" ("TenantId", "TrackingNumber") WHERE "TrackingNumber" IS NOT NULL;

CREATE INDEX "IX_OrdOrders_TenantId_WarehouseId_CreationTime" ON "OrdOrders" ("TenantId", "WarehouseId", "CreationTime");

ALTER TABLE "OrdOrders" ADD CONSTRAINT "CK_OrdOrders_TienVaKhoiLuong_KhongAm" CHECK (("CodAmount" IS NULL OR "CodAmount" >= 0) AND ("ShippingFeeCustomer" IS NULL OR "ShippingFeeCustomer" >= 0) AND ("ShippingFeeActual" IS NULL OR "ShippingFeeActual" >= 0) AND ("WeightGram" IS NULL OR "WeightGram" >= 0));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261103040705_Wp05_DonHang_Nhanh', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "PosCashSessions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Number" character varying(64) NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "CashierId" uuid,
    "Status" integer NOT NULL,
    "OpeningCash" numeric(18,2) NOT NULL,
    "OpenedAtUtc" timestamp with time zone NOT NULL,
    "ClosedAtUtc" timestamp with time zone,
    "ClosedBy" uuid,
    "CashRevenue" numeric(18,2) NOT NULL,
    "CashRefund" numeric(18,2) NOT NULL,
    "OtherExpense" numeric(18,2) NOT NULL,
    "ExpectedCash" numeric(18,2) NOT NULL,
    "HandoverCash" numeric(18,2) NOT NULL,
    "Variance" numeric(18,2) NOT NULL,
    "Note" character varying(1024),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosCashSessions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosCashSessions_KetCa_CoMoc" CHECK ("Status" <> 1 OR ("ClosedAtUtc" IS NOT NULL AND "ClosedBy" IS NOT NULL)),
    CONSTRAINT "CK_PosCashSessions_Tien_KhongAm" CHECK ("OpeningCash" >= 0 AND "CashRevenue" >= 0 AND "CashRefund" >= 0 AND "OtherExpense" >= 0 AND "ExpectedCash" >= 0 AND "HandoverCash" >= 0)
);

CREATE TABLE "PosRetailBills" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Number" character varying(64) NOT NULL,
    "ClientBillId" uuid NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "CashSessionId" uuid NOT NULL,
    "CustomerId" uuid,
    "SaleStaffId" uuid,
    "Status" integer NOT NULL,
    "Subtotal" numeric(18,2) NOT NULL,
    "LineDiscountTotal" numeric(18,2) NOT NULL,
    "DiscountTotal" numeric(18,2) NOT NULL,
    "VatTotal" numeric(18,2) NOT NULL,
    "CustomerGivenAmount" numeric(18,2) NOT NULL,
    "PointsUsed" numeric(18,3) NOT NULL,
    "PointsUsedAmount" numeric(18,2) NOT NULL,
    "PointsEarned" numeric(18,3) NOT NULL,
    "TotalPayment" numeric(18,2) NOT NULL,
    "PaidAmount" numeric(18,2) NOT NULL,
    "ChangeAmount" numeric(18,2) NOT NULL,
    "DebtAmount" numeric(18,2) NOT NULL,
    "DueDateUtc" timestamp with time zone,
    "Note" character varying(2048),
    "StockDocumentId" uuid,
    "VoidedAtUtc" timestamp with time zone,
    "VoidedBy" uuid,
    "VoidReason" character varying(512),
    "VoidStockDocumentId" uuid,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosRetailBills" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosRetailBills_ChietKhau_MotTang" CHECK (NOT ("DiscountTotal" > 0 AND "LineDiscountTotal" > 0)),
    CONSTRAINT "CK_PosRetailBills_Huy_CoMoc" CHECK ("Status" <> 1 OR ("VoidedAtUtc" IS NOT NULL AND "VoidReason" IS NOT NULL)),
    CONSTRAINT "CK_PosRetailBills_No_CoHan" CHECK ("DebtAmount" = 0 OR "DueDateUtc" IS NOT NULL),
    CONSTRAINT "CK_PosRetailBills_Tien_KhongAm" CHECK ("Subtotal" >= 0 AND "LineDiscountTotal" >= 0 AND "DiscountTotal" >= 0 AND "VatTotal" >= 0 AND "PointsUsed" >= 0 AND "PointsUsedAmount" >= 0 AND "PointsEarned" >= 0 AND "TotalPayment" >= 0 AND "PaidAmount" >= 0 AND "ChangeAmount" >= 0 AND "DebtAmount" >= 0 AND "CustomerGivenAmount" >= 0)
);

CREATE TABLE "PosRetailReturns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Number" character varying(64) NOT NULL,
    "RetailBillId" uuid NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "CashSessionId" uuid,
    "CustomerId" uuid,
    "Status" integer NOT NULL,
    "GoodsAmount" numeric(18,2) NOT NULL,
    "ReturnFeeAmount" numeric(18,2) NOT NULL,
    "DebtReductionAmount" numeric(18,2) NOT NULL,
    "RefundAmount" numeric(18,2) NOT NULL,
    "RefundMethod" integer NOT NULL,
    "PointsReversed" numeric(18,3) NOT NULL,
    "Note" character varying(1024),
    "StockDocumentId" uuid,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosRetailReturns" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosRetailReturns_Tien_CanBang" CHECK ("GoodsAmount" = "DebtReductionAmount" + "RefundAmount" + "ReturnFeeAmount"),
    CONSTRAINT "CK_PosRetailReturns_Tien_KhongAm" CHECK ("GoodsAmount" >= 0 AND "ReturnFeeAmount" >= 0 AND "DebtReductionAmount" >= 0 AND "RefundAmount" >= 0 AND "PointsReversed" >= 0)
);

CREATE TABLE "PosRetailBillLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RetailBillId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Quantity" numeric(18,3) NOT NULL,
    "UnitPrice" numeric(18,2) NOT NULL,
    "DiscountAmount" numeric(18,2) NOT NULL,
    "VatPercent" numeric(18,2),
    "Amount" numeric(18,2) NOT NULL,
    "VatAmount" numeric(18,2),
    "ReturnedQuantity" numeric(18,3) NOT NULL,
    "ProductName" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosRetailBillLines" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosRetailBillLines_DaTra_HopLe" CHECK ("ReturnedQuantity" >= 0 AND "ReturnedQuantity" <= "Quantity"),
    CONSTRAINT "CK_PosRetailBillLines_SoLuong_Duong" CHECK ("Quantity" > 0),
    CONSTRAINT "CK_PosRetailBillLines_Tien_KhongAm" CHECK ("UnitPrice" >= 0 AND "DiscountAmount" >= 0 AND "Amount" >= 0 AND ("VatAmount" IS NULL OR "VatAmount" >= 0)),
    CONSTRAINT "FK_PosRetailBillLines_PosRetailBills_RetailBillId" FOREIGN KEY ("RetailBillId") REFERENCES "PosRetailBills" ("Id") ON DELETE CASCADE
);

CREATE TABLE "PosRetailBillPayments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RetailBillId" uuid NOT NULL,
    "Method" integer NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    "ReferenceCode" character varying(128),
    "Note" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosRetailBillPayments" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosRetailBillPayments_Tien_KhongAm" CHECK ("Amount" >= 0),
    CONSTRAINT "FK_PosRetailBillPayments_PosRetailBills_RetailBillId" FOREIGN KEY ("RetailBillId") REFERENCES "PosRetailBills" ("Id") ON DELETE CASCADE
);

CREATE TABLE "PosRetailReturnLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RetailReturnId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "Quantity" numeric(18,3) NOT NULL,
    "UnitPriceSnapshot" numeric(18,2) NOT NULL,
    "RefundAmount" numeric(18,2) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PosRetailReturnLines" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PosRetailReturnLines_SoLuong_Duong" CHECK ("Quantity" > 0),
    CONSTRAINT "CK_PosRetailReturnLines_Tien_KhongAm" CHECK ("UnitPriceSnapshot" >= 0 AND "RefundAmount" >= 0),
    CONSTRAINT "FK_PosRetailReturnLines_PosRetailReturns_RetailReturnId" FOREIGN KEY ("RetailReturnId") REFERENCES "PosRetailReturns" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_PosCashSessions_TenantId_Number" ON "PosCashSessions" ("TenantId", "Number") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_PosCashSessions_TenantId_WarehouseId_DangMo" ON "PosCashSessions" ("TenantId", "WarehouseId") NULLS NOT DISTINCT WHERE "Status" = 0;

CREATE INDEX "IX_PosCashSessions_TenantId_WarehouseId_OpenedAtUtc" ON "PosCashSessions" ("TenantId", "WarehouseId", "OpenedAtUtc");

CREATE INDEX "IX_PosRetailBillLines_RetailBillId" ON "PosRetailBillLines" ("RetailBillId");

CREATE INDEX "IX_PosRetailBillLines_TenantId_RetailBillId" ON "PosRetailBillLines" ("TenantId", "RetailBillId");

CREATE INDEX "IX_PosRetailBillLines_TenantId_Sku" ON "PosRetailBillLines" ("TenantId", "Sku");

CREATE INDEX "IX_PosRetailBillPayments_RetailBillId" ON "PosRetailBillPayments" ("RetailBillId");

CREATE INDEX "IX_PosRetailBillPayments_TenantId_ReferenceCode" ON "PosRetailBillPayments" ("TenantId", "ReferenceCode") WHERE "ReferenceCode" IS NOT NULL;

CREATE INDEX "IX_PosRetailBillPayments_TenantId_RetailBillId" ON "PosRetailBillPayments" ("TenantId", "RetailBillId");

CREATE INDEX "IX_PosRetailBills_TenantId_CashSessionId" ON "PosRetailBills" ("TenantId", "CashSessionId");

CREATE UNIQUE INDEX "IX_PosRetailBills_TenantId_ClientBillId" ON "PosRetailBills" ("TenantId", "ClientBillId") NULLS NOT DISTINCT;

CREATE INDEX "IX_PosRetailBills_TenantId_CustomerId_DebtAmount" ON "PosRetailBills" ("TenantId", "CustomerId", "DebtAmount");

CREATE UNIQUE INDEX "IX_PosRetailBills_TenantId_Number" ON "PosRetailBills" ("TenantId", "Number") NULLS NOT DISTINCT;

CREATE INDEX "IX_PosRetailBills_TenantId_WarehouseId_CreationTime" ON "PosRetailBills" ("TenantId", "WarehouseId", "CreationTime");

CREATE INDEX "IX_PosRetailReturnLines_RetailReturnId" ON "PosRetailReturnLines" ("RetailReturnId");

CREATE INDEX "IX_PosRetailReturnLines_TenantId_RetailReturnId" ON "PosRetailReturnLines" ("TenantId", "RetailReturnId");

CREATE INDEX "IX_PosRetailReturns_TenantId_CashSessionId" ON "PosRetailReturns" ("TenantId", "CashSessionId");

CREATE UNIQUE INDEX "IX_PosRetailReturns_TenantId_Number" ON "PosRetailReturns" ("TenantId", "Number") NULLS NOT DISTINCT;

CREATE INDEX "IX_PosRetailReturns_TenantId_RetailBillId" ON "PosRetailReturns" ("TenantId", "RetailBillId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261104015230_Wp06_Pos_BanLe', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "CusCustomers" ADD "AccumulatedAmount" numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE "CusCustomers" ADD "Birthday" date;

ALTER TABLE "CusCustomers" ADD "DebtBalance" numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE "CusCustomers" ADD "DebtLimit" numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE "CusCustomers" ADD "LevelId" uuid;

ALTER TABLE "CusCustomers" ADD "Points" numeric(18,3) NOT NULL DEFAULT 0.0;

ALTER TABLE "CusCustomers" ADD "ReferrerId" uuid;

ALTER TABLE "CusCustomers" ADD "SaleStaffId" uuid;

ALTER TABLE "CusCustomers" ADD "TaxCode" character varying(32);

ALTER TABLE "CusCustomers" ADD "Type" integer NOT NULL DEFAULT 0;

CREATE TABLE "CusCares" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CustomerId" uuid NOT NULL,
    "Type" integer NOT NULL,
    "Content" character varying(2048) NOT NULL,
    "StaffId" uuid,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "NextFollowUpAtUtc" timestamp with time zone,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_CusCares" PRIMARY KEY ("Id")
);

CREATE TABLE "CusLevels" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "MinAccumulatedAmount" numeric(18,2) NOT NULL,
    "DiscountPercent" numeric(5,2) NOT NULL,
    "SortOrder" integer NOT NULL,
    "IsActive" boolean NOT NULL,
    "Note" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_CusLevels" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_CusLevels_ChietKhau_0_100" CHECK ("DiscountPercent" >= 0 AND "DiscountPercent" <= 100),
    CONSTRAINT "CK_CusLevels_Nguong_KhongAm" CHECK ("MinAccumulatedAmount" >= 0)
);

CREATE TABLE "SetDepartments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "StoreId" uuid,
    "ParentId" uuid,
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SetDepartments" PRIMARY KEY ("Id")
);

CREATE TABLE "SetRoleDataScopes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RoleName" character varying(256) NOT NULL,
    "Scope" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SetRoleDataScopes" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_SetRoleDataScopes_PhamVi_HopLe" CHECK ("Scope" in (0, 1, 2))
);

CREATE TABLE "SetStaffs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "IdentityUserId" uuid,
    "StoreId" uuid,
    "DepartmentId" uuid,
    "RoleName" character varying(256),
    "Phone" character varying(32),
    "Note" character varying(1024),
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SetStaffs" PRIMARY KEY ("Id")
);

CREATE TABLE "SetStores" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(32) NOT NULL,
    "Name" character varying(128) NOT NULL,
    "WarehouseId" uuid,
    "AddressText" character varying(512),
    "Phone" character varying(32),
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_SetStores" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_CusCustomers_TenantId_LevelId" ON "CusCustomers" ("TenantId", "LevelId");

CREATE INDEX "IX_CusCustomers_TenantId_Type" ON "CusCustomers" ("TenantId", "Type");

ALTER TABLE "CusCustomers" ADD CONSTRAINT "CK_CusCustomers_SoDu_KhongAm" CHECK ("Points" >= 0 AND "AccumulatedAmount" >= 0 AND "DebtBalance" >= 0 AND "DebtLimit" >= 0);

CREATE INDEX "IX_CusCares_TenantId_CustomerId_OccurredAtUtc" ON "CusCares" ("TenantId", "CustomerId", "OccurredAtUtc");

CREATE INDEX "IX_CusCares_TenantId_NextFollowUpAtUtc" ON "CusCares" ("TenantId", "NextFollowUpAtUtc") WHERE "NextFollowUpAtUtc" IS NOT NULL;

CREATE INDEX "IX_CusLevels_TenantId_MinAccumulatedAmount" ON "CusLevels" ("TenantId", "MinAccumulatedAmount");

CREATE UNIQUE INDEX "IX_CusLevels_TenantId_Code" ON "CusLevels" ("TenantId", "Code") NULLS NOT DISTINCT;

CREATE INDEX "IX_SetDepartments_TenantId_StoreId" ON "SetDepartments" ("TenantId", "StoreId");

CREATE UNIQUE INDEX "IX_SetDepartments_TenantId_Code" ON "SetDepartments" ("TenantId", "Code") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_SetRoleDataScopes_TenantId_RoleName" ON "SetRoleDataScopes" ("TenantId", "RoleName") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_SetStaffs_TenantId_Code" ON "SetStaffs" ("TenantId", "Code") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_SetStaffs_TenantId_IdentityUserId" ON "SetStaffs" ("TenantId", "IdentityUserId") NULLS NOT DISTINCT WHERE "IdentityUserId" IS NOT NULL;

CREATE INDEX "IX_SetStaffs_TenantId_StoreId" ON "SetStaffs" ("TenantId", "StoreId");

CREATE UNIQUE INDEX "IX_SetStores_TenantId_Code" ON "SetStores" ("TenantId", "Code") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261104025249_Wp07_KhachHang_NhanVien', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "RptAggDailySales" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BusinessDate" date NOT NULL,
    "Nguon" integer NOT NULL,
    "DocumentCount" integer NOT NULL,
    "LineCount" integer NOT NULL,
    "Quantity" numeric(18,3) NOT NULL,
    "LineAmountTotal" numeric(18,2) NOT NULL,
    "DocumentDiscountTotal" numeric(18,2) NOT NULL,
    "Revenue" numeric(18,2) NOT NULL,
    "VatTotal" numeric(18,2) NOT NULL,
    "AggregatedAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptAggDailySales" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptAggDailySales_Nguon_HopLe" CHECK ("Nguon" IN (0, 1)),
    CONSTRAINT "CK_RptAggDailySales_Tien_KhongAm" CHECK ("LineAmountTotal" >= 0 AND "DocumentDiscountTotal" >= 0 AND "Revenue" >= 0 AND "VatTotal" >= 0 AND "Quantity" >= 0 AND "DocumentCount" >= 0 AND "LineCount" >= 0)
);

CREATE TABLE "RptDimDates" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BusinessDate" date NOT NULL,
    "Year" integer NOT NULL,
    "Quarter" integer NOT NULL,
    "Month" integer NOT NULL,
    "Day" integer NOT NULL,
    "DayOfWeek" integer NOT NULL,
    "IsWeekend" boolean NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptDimDates" PRIMARY KEY ("Id")
);

CREATE TABLE "RptDimProducts" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Sku" character varying(64) NOT NULL,
    "ProductName" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptDimProducts" PRIMARY KEY ("Id")
);

CREATE TABLE "RptDimStaffs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "StaffId" uuid NOT NULL,
    "DisplayName" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptDimStaffs" PRIMARY KEY ("Id")
);

CREATE TABLE "RptDimStores" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "WarehouseId" uuid NOT NULL,
    "Code" character varying(64),
    "Name" character varying(256),
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptDimStores" PRIMARY KEY ("Id")
);

CREATE TABLE "RptFactInventorySnapshots" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SnapshotDate" date NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "OnHand" numeric(18,3) NOT NULL,
    "Reserved" numeric(18,3) NOT NULL,
    "Transferring" numeric(18,3) NOT NULL,
    "Shipping" numeric(18,3) NOT NULL,
    "Holding" numeric(18,3) NOT NULL,
    "Damaged" numeric(18,3) NOT NULL,
    "Warranty" numeric(18,3) NOT NULL,
    "WarrantyHolding" numeric(18,3) NOT NULL,
    "PreOrder" numeric(18,3) NOT NULL,
    "WaitingInbound" numeric(18,3) NOT NULL,
    "InWarehouse" numeric(18,3) NOT NULL,
    "Available" numeric(18,3) NOT NULL,
    "CapturedAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptFactInventorySnapshots" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptFactInventorySnapshots_Chieu_KhongAm" CHECK ("OnHand" >= 0 AND "Reserved" >= 0 AND "Transferring" >= 0 AND "Shipping" >= 0 AND "Holding" >= 0 AND "Damaged" >= 0 AND "Warranty" >= 0 AND "WarrantyHolding" >= 0 AND "PreOrder" >= 0 AND "WaitingInbound" >= 0 AND "Available" >= 0)
);

CREATE TABLE "RptFactSalesLines" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BusinessDate" date NOT NULL,
    "Nguon" integer NOT NULL,
    "DocumentId" uuid NOT NULL,
    "SourceLineId" uuid NOT NULL,
    "DocumentNumber" character varying(64) NOT NULL,
    "WarehouseId" uuid,
    "StaffId" uuid,
    "CustomerId" uuid,
    "Sku" character varying(64) NOT NULL,
    "ProductName" character varying(256),
    "Quantity" numeric(18,3) NOT NULL,
    "UnitPrice" numeric(18,2) NOT NULL,
    "LineDiscount" numeric(18,2) NOT NULL,
    "LineAmount" numeric(18,2) NOT NULL,
    "VatPercent" numeric(18,2),
    "VatAmount" numeric(18,2) NOT NULL,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RptFactSalesLines" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptFactSalesLines_Nguon_HopLe" CHECK ("Nguon" IN (0, 1)),
    CONSTRAINT "CK_RptFactSalesLines_SoLuong_KhongAm" CHECK ("Quantity" >= 0),
    CONSTRAINT "CK_RptFactSalesLines_Tien_KhongAm" CHECK ("UnitPrice" >= 0 AND "LineDiscount" >= 0 AND "LineAmount" >= 0 AND "VatAmount" >= 0 AND ("VatPercent" IS NULL OR "VatPercent" >= 0))
);

CREATE TABLE "RptWatermarks" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Nguon" integer NOT NULL,
    "LastAggregatedDate" date,
    "LastRunAtUtc" timestamp with time zone,
    "LastRowCount" bigint NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_RptWatermarks" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptWatermarks_SoDong_KhongAm" CHECK ("LastRowCount" >= 0)
);

CREATE UNIQUE INDEX "IX_RptFactSalesLines_TenantId_Nguon_DongNguon" ON "RptFactSalesLines" ("TenantId", "Nguon", "SourceLineId") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptAggDailySales_TenantId_Ngay_Nguon" ON "RptAggDailySales" ("TenantId", "BusinessDate", "Nguon") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptFactInventorySnapshots_TenantId_Ngay_Kho_Sku" ON "RptFactInventorySnapshots" ("TenantId", "SnapshotDate", "WarehouseId", "Sku") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptWatermarks_TenantId_Nguon" ON "RptWatermarks" ("TenantId", "Nguon") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptDimDates_TenantId_Ngay" ON "RptDimDates" ("TenantId", "BusinessDate") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptDimProducts_TenantId_Sku" ON "RptDimProducts" ("TenantId", "Sku") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptDimStores_TenantId_Kho" ON "RptDimStores" ("TenantId", "WarehouseId") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_RptDimStaffs_TenantId_NhanVien" ON "RptDimStaffs" ("TenantId", "StaffId") NULLS NOT DISTINCT;

CREATE INDEX "IX_RptFactInventorySnapshots_TenantId_Ngay" ON "RptFactInventorySnapshots" ("TenantId", "SnapshotDate");

CREATE INDEX "IX_RptFactSalesLines_TenantId_Ngay_Nguon" ON "RptFactSalesLines" ("TenantId", "BusinessDate", "Nguon");

CREATE INDEX "IX_RptFactSalesLines_TenantId_Sku" ON "RptFactSalesLines" ("TenantId", "Sku");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261104033300_Wp08_BaoCao_Reporting', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrCatalogSyncRuns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SchemaVersion" integer NOT NULL,
    "Trigger" integer NOT NULL,
    "SourceName" character varying(512),
    "SourceHash" character varying(64),
    "StartedAtUtc" timestamp with time zone NOT NULL,
    "ImportedAtUtc" timestamp with time zone NOT NULL,
    "ImportedBy" character varying(128) NOT NULL,
    "Outcome" integer NOT NULL,
    "ErrorCode" character varying(64),
    "ErrorType" character varying(256),
    "SoThemMoi" integer NOT NULL,
    "SoDoiTen" integer NOT NULL,
    "SoMoLai" integer NOT NULL,
    "SoDong" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AddrCatalogSyncRuns" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrCatalogSyncRuns_Outcome" CHECK ("Outcome" in (0, 1, 2)),
    CONSTRAINT "CK_AddrCatalogSyncRuns_SchemaVersion" CHECK ("SchemaVersion" in (1, 2)),
    CONSTRAINT "CK_AddrCatalogSyncRuns_SourceHashHex" CHECK ("SourceHash" IS NULL OR "SourceHash" ~ '^[0-9a-f]{64}$')
);

CREATE INDEX "IX_AddrCatalogSyncRuns_TenantId_SchemaVersion_ImportedAtUtc" ON "AddrCatalogSyncRuns" ("TenantId", "SchemaVersion", "ImportedAtUtc");

CREATE INDEX "IX_AddrCatalogSyncRuns_TenantId_SchemaVersion_Outcome_ImportedAtUtc" ON "AddrCatalogSyncRuns" ("TenantId", "SchemaVersion", "Outcome", "ImportedAtUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261125191757_Add_Addr001_CatalogSyncRuns', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrCarrierSyncRuns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CarrierCode" character varying(32) NOT NULL,
    "Source" character varying(512),
    "SourceHash" character varying(64),
    "StartedAtUtc" timestamp with time zone NOT NULL,
    "FinishedAtUtc" timestamp with time zone NOT NULL,
    "TriggeredBy" character varying(128) NOT NULL,
    "Outcome" integer NOT NULL,
    "ErrorCode" character varying(64),
    "ErrorType" character varying(256),
    "SoMaNhan" integer NOT NULL,
    "SoCapNhatTen" integer NOT NULL,
    "SoDanhDauNghiNgo" integer NOT NULL,
    "SoCanNguoiAnhXa" integer NOT NULL,
    "MauCanNguoiAnhXa" text[],
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AddrCarrierSyncRuns" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrCarrierSyncRuns_Outcome" CHECK ("Outcome" in (0, 1, 2))
);

CREATE TABLE "AddrCarrierSyncRunUnmappedCodes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SyncRunId" uuid NOT NULL,
    "CarrierCode" character varying(32) NOT NULL,
    "CarrierLevel" character varying(32) NOT NULL,
    "CarrierAddressCode" character varying(64) NOT NULL,
    "CarrierAddressName" character varying(256) NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AddrCarrierSyncRunUnmappedCodes" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AddrCarrierSyncRunUnmappedCodes_AddrCarrierSyncRuns_SyncRun~" FOREIGN KEY ("SyncRunId") REFERENCES "AddrCarrierSyncRuns" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_AddrCarrierSyncRuns_Tenant_Carrier_Outcome_FinishedAt" ON "AddrCarrierSyncRuns" ("TenantId", "CarrierCode", "Outcome", "FinishedAtUtc");

CREATE INDEX "IX_AddrCarrierSyncRuns_Tenant_Carrier_StartedAt" ON "AddrCarrierSyncRuns" ("TenantId", "CarrierCode", "StartedAtUtc");

CREATE INDEX "IX_AddrCarrierSyncRunUnmappedCodes_Sync_Level_Code" ON "AddrCarrierSyncRunUnmappedCodes" ("SyncRunId", "CarrierLevel", "CarrierAddressCode");

CREATE UNIQUE INDEX "UX_AddrCarrierSyncRunUnmappedCodes_Tenant_SyncRun_Code" ON "AddrCarrierSyncRunUnmappedCodes" ("TenantId", "SyncRunId", "CarrierAddressCode") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261125193330_Add_Addr002_CarrierSyncRuns', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "NotificationTemplates" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "ChannelKind" integer NOT NULL,
    "Locale" character varying(8) NOT NULL,
    "Purpose" integer NOT NULL,
    "CoalesceWindowSeconds" integer NOT NULL,
    "DefaultExpiresAfterSeconds" integer,
    "Status" integer NOT NULL,
    "CurrentPublishedVersionId" uuid,
    "IsSystem" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_NotificationTemplates" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_NotificationTemplates_ChannelKind" CHECK ("ChannelKind" in (0, 1, 2)),
    CONSTRAINT "CK_NotificationTemplates_ChiMarketingKhuTrung" CHECK ("Purpose" = 1 OR "CoalesceWindowSeconds" = 0),
    CONSTRAINT "CK_NotificationTemplates_CoalesceWindow" CHECK ("CoalesceWindowSeconds" >= 0),
    CONSTRAINT "CK_NotificationTemplates_Purpose" CHECK ("Purpose" in (0, 1, 2))
);

CREATE TABLE "NotificationTemplateVersions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "TemplateId" uuid NOT NULL,
    "Version" integer NOT NULL,
    "Subject" character varying(512),
    "BodyText" text NOT NULL,
    "BodyFormat" integer NOT NULL,
    "Placeholders" jsonb NOT NULL,
    "ContentHash" character(64) NOT NULL,
    "PublishedAtUtc" timestamp with time zone NOT NULL,
    "PublishedByUserId" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_NotificationTemplateVersions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_NotificationTemplateVersions_BodyFormat" CHECK ("BodyFormat" in (0, 1)),
    CONSTRAINT "CK_NotificationTemplateVersions_Version" CHECK ("Version" >= 1),
    CONSTRAINT "FK_NotificationTemplateVersions_NotificationTemplates_Template~" FOREIGN KEY ("TemplateId") REFERENCES "NotificationTemplates" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "NotificationBatches" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "TemplateId" uuid NOT NULL,
    "TemplateVersionId" uuid NOT NULL,
    "IdempotencyKey" character varying(256) NOT NULL,
    "Status" integer NOT NULL,
    "TotalItems" integer NOT NULL,
    "CreatedByUserId" uuid,
    "ApprovedByUserId" uuid,
    "ApprovedAtUtc" timestamp with time zone,
    "CorrelationId" character varying(64) NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_NotificationBatches" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_NotificationBatches_CoNguoiDuyet" CHECK ("ApprovedAtUtc" IS NULL OR "ApprovedByUserId" IS NOT NULL),
    CONSTRAINT "CK_NotificationBatches_Status" CHECK ("Status" in (0, 1, 2, 3)),
    CONSTRAINT "CK_NotificationBatches_TotalItems" CHECK ("TotalItems" >= 0),
    CONSTRAINT "FK_NotificationBatches_NotificationTemplateVersions_TemplateVe~" FOREIGN KEY ("TemplateVersionId") REFERENCES "NotificationTemplateVersions" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_NotificationBatches_NotificationTemplates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES "NotificationTemplates" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "NotificationQueueItems" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "IdempotencyKey" character varying(256) NOT NULL,
    "RootItemId" uuid,
    "BatchId" uuid,
    "SourceEventType" character varying(256),
    "SourceAggregateId" character varying(128),
    "ChannelKind" integer NOT NULL,
    "TemplateId" uuid NOT NULL,
    "TemplateVersionId" uuid NOT NULL,
    "RecipientEncrypted" text NOT NULL,
    "RecipientHash" character(64) NOT NULL,
    "RenderedSubject" character varying(512),
    "RenderedBodyMasked" text,
    "ContentFingerprint" character(64) NOT NULL,
    "CoalesceBucketStartUtc" timestamp with time zone,
    "Priority" integer NOT NULL,
    "Status" integer NOT NULL,
    "AttemptCount" integer NOT NULL,
    "ScheduledAtUtc" timestamp with time zone NOT NULL,
    "ExpiresAtUtc" timestamp with time zone,
    "DispatchLeaseExpiresAtUtc" timestamp with time zone,
    "DispatchedAtUtc" timestamp with time zone,
    "LastErrorCode" character varying(64),
    "LastReasonMasked" character varying(512),
    "CorrelationId" character varying(64) NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_NotificationQueueItems" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_NotificationQueueItems_AttemptCount" CHECK ("AttemptCount" >= 0),
    CONSTRAINT "CK_NotificationQueueItems_ChannelKind" CHECK ("ChannelKind" in (0, 1, 2)),
    CONSTRAINT "CK_NotificationQueueItems_HanSauLich" CHECK ("ExpiresAtUtc" IS NULL OR "ExpiresAtUtc" > "ScheduledAtUtc"),
    CONSTRAINT "CK_NotificationQueueItems_Priority" CHECK ("Priority" in (0, 1, 2, 3)),
    CONSTRAINT "CK_NotificationQueueItems_Status" CHECK ("Status" in (0, 1, 2, 3, 4, 5, 6, 7)),
    CONSTRAINT "FK_NotificationQueueItems_NotificationBatches_BatchId" FOREIGN KEY ("BatchId") REFERENCES "NotificationBatches" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_NotificationQueueItems_NotificationTemplateVersions_Templat~" FOREIGN KEY ("TemplateVersionId") REFERENCES "NotificationTemplateVersions" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_NotificationQueueItems_NotificationTemplates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES "NotificationTemplates" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "NotificationQueueEvents" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "QueueItemId" uuid NOT NULL,
    "EventType" integer NOT NULL,
    "FromStatus" integer,
    "ToStatus" integer,
    "ReasonMasked" character varying(512),
    "ErrorCode" character varying(64),
    "CorrelationId" character varying(64) NOT NULL,
    "ActorUserId" uuid,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_NotificationQueueEvents" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_NotificationQueueEvents_EventType" CHECK ("EventType" in (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12)),
    CONSTRAINT "CK_NotificationQueueEvents_FromStatus" CHECK (("EventType" = 0 AND "FromStatus" IS NULL) OR ("EventType" <> 0 AND "FromStatus" IS NOT NULL)),
    CONSTRAINT "FK_NotificationQueueEvents_NotificationQueueItems_QueueItemId" FOREIGN KEY ("QueueItemId") REFERENCES "NotificationQueueItems" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_NotificationBatches_TemplateId" ON "NotificationBatches" ("TemplateId");

CREATE INDEX "IX_NotificationBatches_TemplateVersionId" ON "NotificationBatches" ("TemplateVersionId");

CREATE INDEX "IX_NotificationBatches_Tenant_Status_CreationTime" ON "NotificationBatches" ("TenantId", "Status", "CreationTime");

CREATE INDEX "IX_NotificationQueueEvents_QueueItemId" ON "NotificationQueueEvents" ("QueueItemId");

CREATE INDEX "IX_NotificationQueueEvents_Tenant_Item_Time" ON "NotificationQueueEvents" ("TenantId", "QueueItemId", "OccurredAtUtc");

CREATE INDEX "IX_NotificationQueueEvents_Tenant_Type_Time" ON "NotificationQueueEvents" ("TenantId", "EventType", "OccurredAtUtc");

CREATE INDEX "IX_NotificationQueueItems_BatchId" ON "NotificationQueueItems" ("BatchId");

CREATE INDEX "IX_NotificationQueueItems_TemplateId" ON "NotificationQueueItems" ("TemplateId");

CREATE INDEX "IX_NotificationQueueItems_TemplateVersionId" ON "NotificationQueueItems" ("TemplateVersionId");

CREATE INDEX "IX_NotificationQueueItems_Tenant_Batch" ON "NotificationQueueItems" ("TenantId", "BatchId");

CREATE INDEX "IX_NotificationQueueItems_Tenant_Source" ON "NotificationQueueItems" ("TenantId", "SourceEventType", "SourceAggregateId");

CREATE INDEX "IX_NotificationQueueItems_Tenant_Status_Lease" ON "NotificationQueueItems" ("TenantId", "Status", "DispatchLeaseExpiresAtUtc");

CREATE INDEX "IX_NotificationQueueItems_Tenant_Status_Scheduled" ON "NotificationQueueItems" ("TenantId", "Status", "ScheduledAtUtc") WHERE "Status" IN (0, 1, 2);

CREATE INDEX "IX_NotificationTemplates_Tenant_Status_Channel" ON "NotificationTemplates" ("TenantId", "Status", "ChannelKind");

CREATE INDEX "IX_NotificationTemplateVersions_Template_Version" ON "NotificationTemplateVersions" ("TemplateId", "Version" DESC);

CREATE UNIQUE INDEX "IX_NotificationTemplates_Tenant_Code_Channel_Locale"
    ON "NotificationTemplates" ("TenantId", "Code", "ChannelKind", "Locale") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationTemplateVersions_Tenant_Template_Version"
    ON "NotificationTemplateVersions" ("TenantId", "TemplateId", "Version") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationTemplateVersions_Tenant_Template_Hash"
    ON "NotificationTemplateVersions" ("TenantId", "TemplateId", "ContentHash") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationBatches_Tenant_IdempotencyKey"
    ON "NotificationBatches" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationBatches_Tenant_Code"
    ON "NotificationBatches" ("TenantId", "Code") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationQueueItems_Tenant_IdempotencyKey"
    ON "NotificationQueueItems" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_NotificationQueueItems_Tenant_Recipient_Fingerprint_Bucket"
    ON "NotificationQueueItems" ("TenantId", "RecipientHash", "ChannelKind", "ContentFingerprint", "CoalesceBucketStartUtc")
    NULLS NOT DISTINCT
    WHERE "CoalesceBucketStartUtc" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126132231_Added_Notification_Template_Queue', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "RepConsistencyChecks" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "FactDate" date NOT NULL,
    "Projection" smallint NOT NULL,
    "MismatchKind" smallint NOT NULL,
    "FactKey" character varying(128) NOT NULL,
    "ExpectedValue" numeric(18,4),
    "ActualValue" numeric(18,4),
    "Delta" numeric(18,4),
    "AutoCorrected" boolean NOT NULL,
    "DetectedByRunId" uuid,
    "DetectedAtUtc" timestamp with time zone NOT NULL,
    "ResolvedAtUtc" timestamp with time zone,
    "ResolvedBy" uuid,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RepConsistencyChecks" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RepConsistencyChecks_Delta_Khop" CHECK (("Delta" IS NULL) = ("ExpectedValue" IS NULL OR "ActualValue" IS NULL)),
    CONSTRAINT "CK_RepConsistencyChecks_FactKey_KhongRong" CHECK (length(btrim("FactKey")) > 0),
    CONSTRAINT "CK_RepConsistencyChecks_MismatchKind_HopLe" CHECK ("MismatchKind" IN (0, 1, 2, 3, 4)),
    CONSTRAINT "CK_RepConsistencyChecks_Projection_HopLe" CHECK ("Projection" IN (0, 1))
);

CREATE TABLE "RepPeriodCloses" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "FromDate" date NOT NULL,
    "ToDate" date NOT NULL,
    "Status" smallint NOT NULL,
    "SnapshotHash" character(64),
    "CloseReason" character varying(512) NOT NULL,
    "ClosedBy" uuid,
    "ClosedAtUtc" timestamp with time zone,
    "ReopenedBy" uuid,
    "ReopenReason" character varying(512),
    "ReopenedAtUtc" timestamp with time zone,
    "IdempotencyKey" character varying(256) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RepPeriodCloses" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RepPeriodCloses_CloseReason_ToiThieu" CHECK (length(btrim("CloseReason")) >= 10),
    CONSTRAINT "CK_RepPeriodCloses_DaChot_DuChungTu" CHECK ("Status" <> 2 OR ("SnapshotHash" IS NOT NULL AND "ClosedBy" IS NOT NULL AND "ClosedAtUtc" IS NOT NULL)),
    CONSTRAINT "CK_RepPeriodCloses_Khoang_HopLe" CHECK ("ToDate" >= "FromDate"),
    CONSTRAINT "CK_RepPeriodCloses_ReopenReason_ToiThieu" CHECK ("ReopenReason" IS NULL OR length(btrim("ReopenReason")) >= 20),
    CONSTRAINT "CK_RepPeriodCloses_Status_HopLe" CHECK ("Status" IN (0, 1, 2, 3))
);

CREATE TABLE "RepRunLogs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "JobName" character varying(64) NOT NULL,
    "Projection" smallint NOT NULL,
    "Status" smallint NOT NULL,
    "FromDate" date NOT NULL,
    "ToDate" date NOT NULL,
    "WindowsTotal" integer NOT NULL,
    "WindowsDone" integer NOT NULL,
    "CheckpointDate" date,
    "RowsWritten" bigint NOT NULL,
    "Reason" character varying(512) NOT NULL,
    "RequestedBy" uuid,
    "StartedAtUtc" timestamp with time zone,
    "FinishedAtUtc" timestamp with time zone,
    "HostName" character varying(128),
    "CorrelationId" character varying(64),
    "LastErrorCode" character varying(64),
    "IdempotencyKey" character varying(256) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_RepRunLogs" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RepRunLogs_Checkpoint_Khoang" CHECK ("CheckpointDate" IS NULL OR ("CheckpointDate" >= "FromDate" AND "CheckpointDate" <= "ToDate")),
    CONSTRAINT "CK_RepRunLogs_JobName_HopLe" CHECK ("JobName" IN ('Rebuild', 'Reconcile', 'Aggregate')),
    CONSTRAINT "CK_RepRunLogs_Khoang_HopLe" CHECK ("ToDate" >= "FromDate"),
    CONSTRAINT "CK_RepRunLogs_Projection_HopLe" CHECK ("Projection" IN (0, 1)),
    CONSTRAINT "CK_RepRunLogs_Reason_ToiThieu" CHECK (length(btrim("Reason")) >= 10),
    CONSTRAINT "CK_RepRunLogs_RowsWritten_KhongAm" CHECK ("RowsWritten" >= 0),
    CONSTRAINT "CK_RepRunLogs_Status_HopLe" CHECK ("Status" IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT "CK_RepRunLogs_Windows_KhongAm" CHECK ("WindowsTotal" >= 0 AND "WindowsDone" >= 0 AND "WindowsDone" <= "WindowsTotal")
);

CREATE INDEX "IX_RepConsistencyChecks_TenantId_ChuaXuLy" ON "RepConsistencyChecks" ("TenantId", "ResolvedAtUtc");

CREATE INDEX "IX_RepConsistencyChecks_TenantId_Ngay" ON "RepConsistencyChecks" ("TenantId", "FactDate");

CREATE INDEX "IX_RepPeriodCloses_TenantId_TrangThai" ON "RepPeriodCloses" ("TenantId", "Status");

CREATE INDEX "IX_RepRunLogs_TenantId_ThoiDiem" ON "RepRunLogs" ("TenantId", "CreationTime");

CREATE UNIQUE INDEX "IX_RepRunLogs_TenantId_KhoaIdempotency" ON "RepRunLogs" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT WHERE "RequestedBy" IS NOT NULL;

CREATE UNIQUE INDEX "UX_RepRunLogs_TenantId_Job_Projection_DangChay" ON "RepRunLogs" ("TenantId", "JobName", "Projection") NULLS NOT DISTINCT WHERE "Status" IN (0, 1);

CREATE UNIQUE INDEX "UX_RepConsistencyChecks_DangMo" ON "RepConsistencyChecks" ("TenantId", "Projection", "FactDate", "MismatchKind", "FactKey") NULLS NOT DISTINCT WHERE "ResolvedAtUtc" IS NULL;

CREATE UNIQUE INDEX "IX_RepPeriodCloses_TenantId_KhoaIdempotency" ON "RepPeriodCloses" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE EXTENSION IF NOT EXISTS btree_gist;

ALTER TABLE "RepPeriodCloses"
    ADD CONSTRAINT "EX_RepPeriodCloses_KyDaChot_KhongChong"
    EXCLUDE USING gist (
        (COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid)) WITH =,
        (CASE WHEN "Status" = 2 THEN '00000000-0000-0000-0000-000000000000'::uuid
              ELSE "Id" END) WITH =,
        daterange("FromDate", "ToDate", '[]') WITH &&
    );

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126181842_Wp26_VanHanh_BaoCao', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "ProPromotionRuleCosts" (
    "Id" character varying(128) NOT NULL,
    "CostKind" character varying(16) NOT NULL,
    "DeclaredCostFactor" integer NOT NULL,
    "RequiresVerifiedCod" boolean NOT NULL,
    "RetiredAtUtc" timestamp with time zone,
    CONSTRAINT "PK_ProPromotionRuleCosts" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProPromotionRuleCosts_DeclaredCostFactor" CHECK ("DeclaredCostFactor" >= 1)
);

CREATE TABLE "ProPromotions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Code" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Kind" character varying(32) NOT NULL,
    "Status" character varying(32) NOT NULL,
    "IsCumulative" boolean NOT NULL,
    "Priority" integer NOT NULL,
    "ChannelScope" character varying(64),
    "StartsAtUtc" timestamp with time zone NOT NULL,
    "EndsAtUtc" timestamp with time zone,
    "TreeVersion" integer NOT NULL,
    "MaxUsageTotal" integer,
    "UsedCount" integer NOT NULL,
    "ReservedCount" integer NOT NULL,
    "MaxUsagePerCustomer" integer,
    "DiscountKind" character varying(16) NOT NULL,
    "DiscountValue" numeric(18,4) NOT NULL,
    "MaxDiscountAmount" numeric(18,4),
    "MinOrderAmount" numeric(18,4),
    "Currency" character(3) NOT NULL,
    "RowVersion" bytea,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_ProPromotions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProPromotions_Currency" CHECK ("Currency" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_ProPromotions_DiscountKind_NotFreeShipping" CHECK ("DiscountKind" <> 'FreeShipping'),
    CONSTRAINT "CK_ProPromotions_DiscountValue" CHECK ("DiscountValue" >= 0),
    CONSTRAINT "CK_ProPromotions_Kind_NotFlashSale" CHECK ("Kind" <> 'FlashSale'),
    CONSTRAINT "CK_ProPromotions_Percentage" CHECK ("DiscountKind" <> 'Percentage' OR ("DiscountValue" <= 100 AND "MaxDiscountAmount" IS NOT NULL)),
    CONSTRAINT "CK_ProPromotions_Usage" CHECK ("UsedCount" >= 0 AND "ReservedCount" >= 0 AND ("MaxUsageTotal" IS NULL OR "UsedCount" + "ReservedCount" <= "MaxUsageTotal")),
    CONSTRAINT "CK_ProPromotions_Window" CHECK ("EndsAtUtc" IS NULL OR "EndsAtUtc" > "StartsAtUtc")
);

CREATE TABLE "ProFlashSaleSlots" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PromotionId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "SalePrice" numeric(18,4) NOT NULL,
    "Currency" character(3) NOT NULL,
    "QuantityLimit" numeric(18,3) NOT NULL,
    "SoldCount" numeric(18,3) NOT NULL,
    CONSTRAINT "PK_ProFlashSaleSlots" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProFlashSaleSlots_Slot" CHECK ("SalePrice" >= 0 AND "SoldCount" >= 0 AND "SoldCount" <= "QuantityLimit"),
    CONSTRAINT "FK_ProFlashSaleSlots_ProPromotions_PromotionId" FOREIGN KEY ("PromotionId") REFERENCES "ProPromotions" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ProPromotionConditions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PromotionId" uuid NOT NULL,
    "ParentId" uuid,
    "IsGroup" boolean NOT NULL,
    "InteractionType" character varying(8),
    "RuleSystemName" character varying(128),
    "ConfigJson" jsonb,
    "SortOrder" integer NOT NULL,
    "Depth" integer NOT NULL,
    CONSTRAINT "PK_ProPromotionConditions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProPromotionConditions_Depth" CHECK ("Depth" BETWEEN 1 AND 8),
    CONSTRAINT "CK_ProPromotionConditions_InteractionType" CHECK (NOT "IsGroup" OR "InteractionType" IN ('And','Or')),
    CONSTRAINT "CK_ProPromotionConditions_NodeLai" CHECK (("IsGroup" AND "InteractionType" IS NOT NULL AND "RuleSystemName" IS NULL) OR (NOT "IsGroup" AND "InteractionType" IS NULL AND "RuleSystemName" IS NOT NULL)),
    CONSTRAINT "CK_ProPromotionConditions_ParentKhacId" CHECK ("ParentId" IS NULL OR "ParentId" <> "Id"),
    CONSTRAINT "CK_ProPromotionConditions_SortOrder" CHECK ("SortOrder" >= 0),
    CONSTRAINT "FK_ProPromotionConditions_ProPromotionConditions_ParentId" FOREIGN KEY ("ParentId") REFERENCES "ProPromotionConditions" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ProPromotionConditions_ProPromotions_PromotionId" FOREIGN KEY ("PromotionId") REFERENCES "ProPromotions" ("Id") ON DELETE CASCADE
);

CREATE TABLE "ProPromotionMappings" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PromotionId" uuid NOT NULL,
    "TargetType" character varying(16) NOT NULL,
    "TargetId" uuid NOT NULL,
    "Mode" character varying(16) NOT NULL,
    CONSTRAINT "PK_ProPromotionMappings" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProPromotionMappings_TargetType" CHECK ("TargetType" NOT IN ('Sku','Category','Brand')),
    CONSTRAINT "FK_ProPromotionMappings_ProPromotions_PromotionId" FOREIGN KEY ("PromotionId") REFERENCES "ProPromotions" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ProVoucherCodes" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PromotionId" uuid NOT NULL,
    "Code" character varying(64) NOT NULL,
    "MaxUsage" integer NOT NULL,
    "UsedCount" integer NOT NULL,
    "ReservedCount" integer NOT NULL,
    "Status" character varying(16) NOT NULL,
    "RowVersion" bytea,
    CONSTRAINT "PK_ProVoucherCodes" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProVoucherCodes_Usage" CHECK ("UsedCount" >= 0 AND "ReservedCount" >= 0 AND "UsedCount" + "ReservedCount" <= "MaxUsage"),
    CONSTRAINT "FK_ProVoucherCodes_ProPromotions_PromotionId" FOREIGN KEY ("PromotionId") REFERENCES "ProPromotions" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ProPromotionRedemptions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PromotionId" uuid NOT NULL,
    "VoucherCodeId" uuid,
    "OrderId" uuid,
    "Status" integer NOT NULL,
    "ExpiresAtUtc" timestamp with time zone,
    "UsageSequence" integer NOT NULL,
    "ReasonCode" character varying(32),
    "CustomerId" uuid,
    "AppliedAtUtc" timestamp with time zone,
    "ReleasedAtUtc" timestamp with time zone,
    "ReversedAtUtc" timestamp with time zone,
    "IdempotencyKey" character varying(256) NOT NULL,
    "DiscountAmount" numeric(18,4) NOT NULL,
    "Currency" character(3) NOT NULL,
    "BreakdownJson" jsonb NOT NULL,
    "TreeVersion" integer NOT NULL,
    "EvaluatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ProPromotionRedemptions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ProPromotionRedemptions_AppliedAt" CHECK ("Status" <> 1 OR "AppliedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ProPromotionRedemptions_Currency" CHECK ("Currency" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_ProPromotionRedemptions_DiscountAmount" CHECK ("DiscountAmount" >= 0),
    CONSTRAINT "CK_ProPromotionRedemptions_ReasonCode" CHECK ("Status" NOT IN (2, 3) OR "ReasonCode" IS NOT NULL),
    CONSTRAINT "CK_ProPromotionRedemptions_ReleasedAt" CHECK ("Status" <> 2 OR "ReleasedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ProPromotionRedemptions_ReservedExpires" CHECK ("Status" <> 0 OR "ExpiresAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ProPromotionRedemptions_ReversedAt" CHECK ("Status" <> 3 OR "ReversedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ProPromotionRedemptions_UsageSequence" CHECK ("UsageSequence" >= 1),
    CONSTRAINT "FK_ProPromotionRedemptions_ProPromotions_PromotionId" FOREIGN KEY ("PromotionId") REFERENCES "ProPromotions" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ProPromotionRedemptions_ProVoucherCodes_VoucherCodeId" FOREIGN KEY ("VoucherCodeId") REFERENCES "ProVoucherCodes" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_ProFlashSaleSlots_PromotionId" ON "ProFlashSaleSlots" ("PromotionId");

CREATE INDEX "IX_ProFlashSaleSlots_TenantId_PromotionId" ON "ProFlashSaleSlots" ("TenantId", "PromotionId");

CREATE UNIQUE INDEX "IX_ProPromotionConditions_MotGoc" ON "ProPromotionConditions" ("TenantId", "PromotionId") WHERE "ParentId" IS NULL;

CREATE INDEX "IX_ProPromotionConditions_ParentId" ON "ProPromotionConditions" ("ParentId");

CREATE INDEX "IX_ProPromotionConditions_PromotionId" ON "ProPromotionConditions" ("PromotionId");

CREATE UNIQUE INDEX "IX_ProPromotionConditions_Tenant_Promotion_Parent_Sort" ON "ProPromotionConditions" ("TenantId", "PromotionId", "ParentId", "SortOrder");

CREATE INDEX "IX_ProPromotionMappings_PromotionId" ON "ProPromotionMappings" ("PromotionId");

CREATE INDEX "IX_ProPromotionMappings_TenantId_PromotionId" ON "ProPromotionMappings" ("TenantId", "PromotionId");

CREATE INDEX "IX_ProPromotionRedemptions_PromotionId" ON "ProPromotionRedemptions" ("PromotionId");

CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_IdempotencyKey" ON "ProPromotionRedemptions" ("TenantId", "IdempotencyKey");

CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_OrderId_Voucher" ON "ProPromotionRedemptions" ("TenantId", "OrderId") WHERE "OrderId" IS NOT NULL AND "VoucherCodeId" IS NOT NULL;

CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_PromotionId_OrderId_TuDong" ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "OrderId") WHERE "OrderId" IS NOT NULL AND "VoucherCodeId" IS NULL;

CREATE INDEX "IX_ProPromotionRedemptions_TenantId_Status_ExpiresAtUtc" ON "ProPromotionRedemptions" ("TenantId", "Status", "ExpiresAtUtc");

CREATE INDEX "IX_ProPromotionRedemptions_VoucherCodeId" ON "ProPromotionRedemptions" ("VoucherCodeId");

CREATE UNIQUE INDEX "IX_ProPromRedemptions_Tenant_Prom_Cust_Seq" ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "CustomerId", "UsageSequence") WHERE "CustomerId" IS NOT NULL AND "Status" <> 2;

CREATE UNIQUE INDEX "IX_ProPromRedemptions_Tenant_Prom_Order_Voucher" ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "OrderId", "VoucherCodeId") WHERE "VoucherCodeId" IS NOT NULL AND "OrderId" IS NOT NULL;

CREATE UNIQUE INDEX "IX_ProPromotions_TenantId_Code" ON "ProPromotions" ("TenantId", "Code");

CREATE INDEX "IX_ProPromotions_TenantId_Status_StartsAtUtc_EndsAtUtc" ON "ProPromotions" ("TenantId", "Status", "StartsAtUtc", "EndsAtUtc");

CREATE INDEX "IX_ProVoucherCodes_PromotionId" ON "ProVoucherCodes" ("PromotionId");

CREATE UNIQUE INDEX "IX_ProVoucherCodes_TenantId_Code" ON "ProVoucherCodes" ("TenantId", "Code");

DROP INDEX IF EXISTS "IX_ProPromotions_TenantId_Code";
CREATE UNIQUE INDEX "IX_ProPromotions_TenantId_Code"
    ON "ProPromotions" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX IF EXISTS "IX_ProPromotionConditions_Tenant_Promotion_Parent_Sort";
CREATE UNIQUE INDEX "IX_ProPromotionConditions_Tenant_Promotion_Parent_Sort"
    ON "ProPromotionConditions" ("TenantId", "PromotionId", "ParentId", "SortOrder") NULLS NOT DISTINCT;

DROP INDEX IF EXISTS "IX_ProPromotionConditions_MotGoc";
CREATE UNIQUE INDEX "IX_ProPromotionConditions_MotGoc"
    ON "ProPromotionConditions" ("TenantId", "PromotionId")
    NULLS NOT DISTINCT
    WHERE "ParentId" IS NULL;

DROP INDEX IF EXISTS "IX_ProVoucherCodes_TenantId_Code";
CREATE UNIQUE INDEX "IX_ProVoucherCodes_TenantId_Code"
    ON "ProVoucherCodes" ("TenantId", "Code") NULLS NOT DISTINCT;

DROP INDEX IF EXISTS "IX_ProPromotionRedemptions_TenantId_IdempotencyKey";
CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_IdempotencyKey"
    ON "ProPromotionRedemptions" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

DROP INDEX IF EXISTS "IX_ProPromRedemptions_Tenant_Prom_Order_Voucher";
CREATE UNIQUE INDEX "IX_ProPromRedemptions_Tenant_Prom_Order_Voucher"
    ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "OrderId", "VoucherCodeId")
    NULLS NOT DISTINCT
    WHERE "VoucherCodeId" IS NOT NULL AND "OrderId" IS NOT NULL;

DROP INDEX IF EXISTS "IX_ProPromRedemptions_Tenant_Prom_Cust_Seq";
CREATE UNIQUE INDEX "IX_ProPromRedemptions_Tenant_Prom_Cust_Seq"
    ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "CustomerId", "UsageSequence")
    NULLS NOT DISTINCT
    WHERE "CustomerId" IS NOT NULL AND "Status" <> 2;

DROP INDEX IF EXISTS "IX_ProPromotionRedemptions_TenantId_OrderId_Voucher";
CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_OrderId_Voucher"
    ON "ProPromotionRedemptions" ("TenantId", "OrderId")
    NULLS NOT DISTINCT
    WHERE "OrderId" IS NOT NULL AND "VoucherCodeId" IS NOT NULL;

DROP INDEX IF EXISTS "IX_ProPromotionRedemptions_TenantId_PromotionId_OrderId_TuDong";
CREATE UNIQUE INDEX "IX_ProPromotionRedemptions_TenantId_PromotionId_OrderId_TuDong"
    ON "ProPromotionRedemptions" ("TenantId", "PromotionId", "OrderId")
    NULLS NOT DISTINCT
    WHERE "OrderId" IS NOT NULL AND "VoucherCodeId" IS NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126224627_Add_Promotion_Module', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ProVoucherCodes" ADD CONSTRAINT "CK_ProVoucherCodes_Status" CHECK ("Status" IN ('Generated','Issued','Revoked'));

ALTER TABLE "ProPromotionRedemptions" ADD CONSTRAINT "CK_ProPromotionRedemptions_Status" CHECK ("Status" BETWEEN 0 AND 3);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261127153549_Add_Voucher_Status_Check', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "PrcCostPrices" ADD "ComputedAtUtc" timestamp with time zone;

ALTER TABLE "PrcCostPrices" ADD "IdempotencyKey" character varying(128);

ALTER TABLE "PrcCostPrices" ADD "NguonTinh" integer;

ALTER TABLE "PrcCostPrices" ADD "RunId" uuid;

CREATE TABLE "PrcCostEngineRuns" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RunKey" character varying(128) NOT NULL,
    "FromDate" date NOT NULL,
    "ToDate" date NOT NULL,
    "Trigger" character varying(64) NOT NULL,
    "TrangThai" integer NOT NULL,
    "Attempt" integer NOT NULL,
    "StartedAtUtc" timestamp with time zone NOT NULL,
    "FinishedAtUtc" timestamp with time zone,
    "RowsUpserted" integer NOT NULL,
    "RowsSkippedApproved" integer NOT NULL,
    "RowsFlaggedMissing" integer NOT NULL,
    "ErrorMessage" character varying(2048),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_PrcCostEngineRuns" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX "IX_PrcCostPrices_TenantId_IdempotencyKey" ON "PrcCostPrices" ("TenantId", "IdempotencyKey") WHERE "IdempotencyKey" IS NOT NULL;

CREATE UNIQUE INDEX "IX_PrcCostEngineRuns_TenantId_RunKey" ON "PrcCostEngineRuns" ("TenantId", "RunKey");

CREATE INDEX "IX_PrcCostEngineRuns_TenantId_StartedAtUtc" ON "PrcCostEngineRuns" ("TenantId", "StartedAtUtc");

DROP INDEX IF EXISTS "IX_PrcCostEngineRuns_TenantId_RunKey";
CREATE UNIQUE INDEX "IX_PrcCostEngineRuns_TenantId_RunKey"
    ON "PrcCostEngineRuns" ("TenantId", "RunKey") NULLS NOT DISTINCT;

DROP INDEX IF EXISTS "IX_PrcCostPrices_TenantId_IdempotencyKey";
CREATE UNIQUE INDEX "IX_PrcCostPrices_TenantId_IdempotencyKey"
    ON "PrcCostPrices" ("TenantId", "IdempotencyKey")
    NULLS NOT DISTINCT
    WHERE "IdempotencyKey" IS NOT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261128052137_Added_Pricing_CostEngine', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "AddrNormalizationInputTexts" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "LedgerId" uuid NOT NULL,
    "RawText" character varying(512),
    "StreetLine" character varying(256),
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AddrNormalizationInputTexts" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrNormInputTexts_KhongRong" CHECK (("RawText" IS NULL OR btrim("RawText") <> '') AND ("StreetLine" IS NULL OR btrim("StreetLine") <> '') AND ("RawText" IS NOT NULL OR "StreetLine" IS NOT NULL))
);

CREATE TABLE "AddrNormalizationLedger" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "IdempotencyKey" character varying(256) NOT NULL,
    "SourceEntityType" character varying(32) NOT NULL,
    "SourceEntityId" uuid NOT NULL,
    "InputSnapshot" jsonb NOT NULL,
    "InputHash" character(64),
    "Outcome" smallint NOT NULL,
    "Method" smallint NOT NULL,
    "FromSchemaVersion" smallint,
    "ToSchemaVersion" smallint,
    "MappingImportId" uuid,
    "ReasonCode" smallint,
    "Candidates" jsonb,
    "ReviewDeadlineUtc" timestamp with time zone,
    "ReviewLedgerId" uuid,
    "SourceLedgerId" uuid,
    "HasFreeText" boolean NOT NULL,
    "ActorUserId" uuid,
    "ResultAddressId" uuid,
    "FromProvinceCode" character varying(5),
    "FromDistrictCode" character varying(5),
    "FromWardCode" character varying(5),
    "ToProvinceCode" character varying(5),
    "ToWardCode" character varying(5),
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(128) NOT NULL,
    "Note" character varying(2048),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AddrNormalizationLedger" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrNormalizationLedger_InputHashHex" CHECK ("InputHash" IS NULL OR "InputHash" ~ '^[0-9a-f]{64}$'),
    CONSTRAINT "CK_AddrNormalizationLedger_Method" CHECK ("Method" in (0, 1, 2, 3, 4, 5)),
    CONSTRAINT "CK_AddrNormalizationLedger_Outcome" CHECK ("Outcome" in (0, 1, 2, 3)),
    CONSTRAINT "CK_AddrNormalizationLedger_ReasonCode" CHECK ("ReasonCode" IS NULL OR ("Outcome" = 1 AND "ReasonCode" in (0, 1, 2, 3, 4, 5))),
    CONSTRAINT "CK_AddrNormalizationLedger_RejectNote" CHECK ("Method" <> 4 OR btrim(coalesce("Note", '')) <> ''),
    CONSTRAINT "CK_AddrNormalizationLedger_SchemaVersion" CHECK (("FromSchemaVersion" IS NULL OR "FromSchemaVersion" in (1, 2)) AND ("ToSchemaVersion" IS NULL OR "ToSchemaVersion" in (1, 2))),
    CONSTRAINT "CK_AddrNormalizationLedger_SourceLedgerId" CHECK (("SourceLedgerId" IS NULL) = ("ReviewLedgerId" IS NULL AND "ReasonCode" IS DISTINCT FROM 5))
);

CREATE TABLE "AddrUnitMappingImports" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "SourceName" character varying(128) NOT NULL,
    "SourceHash" character(64) NOT NULL,
    "LegalBasis" character varying(512) NOT NULL,
    "EffectiveFrom" date NOT NULL,
    "ImportedAtUtc" timestamp with time zone NOT NULL,
    "ImportedBy" character varying(128) NOT NULL,
    "Outcome" smallint NOT NULL,
    "ErrorCode" character varying(64),
    "SoNhomMoi" integer NOT NULL,
    "SoNhomThayThe" integer NOT NULL,
    "SoNhomGiuNguyen" integer NOT NULL,
    "SoDongThem" integer NOT NULL,
    "SoDongNgungHieuLuc" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_AddrUnitMappingImports" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrUnitMappingImports_LegalBasis" CHECK (btrim("LegalBasis") <> ''),
    CONSTRAINT "CK_AddrUnitMappingImports_Outcome" CHECK ("Outcome" in (0, 1, 2)),
    CONSTRAINT "CK_AddrUnitMappingImports_SoDem" CHECK ("SoNhomMoi" >= 0 AND "SoNhomThayThe" >= 0 AND "SoNhomGiuNguyen" >= 0 AND "SoDongThem" >= 0 AND "SoDongNgungHieuLuc" >= 0),
    CONSTRAINT "CK_AddrUnitMappingImports_SourceHashHex" CHECK ("SourceHash" ~ '^[0-9a-f]{64}$')
);

CREATE TABLE "AddrUnitMappings" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ImportId" uuid NOT NULL,
    "FromSchemaVersion" smallint NOT NULL,
    "ToSchemaVersion" smallint NOT NULL,
    "FromLevel" smallint NOT NULL,
    "ToLevel" smallint NOT NULL,
    "FromCode" character varying(5) NOT NULL,
    "ToCode" character varying(5) NOT NULL,
    "MappingKind" smallint NOT NULL,
    "CoverageNote" character varying(512),
    "LegalBasis" character varying(512) NOT NULL,
    "IsActive" boolean NOT NULL,
    "SupersededByImportId" uuid,
    CONSTRAINT "PK_AddrUnitMappings" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_AddrUnitMappings_CoverageNote" CHECK ("MappingKind" <> 1 OR btrim(coalesce("CoverageNote", '')) <> ''),
    CONSTRAINT "CK_AddrUnitMappings_FromCode" CHECK (("FromLevel" = 1 AND "FromCode" ~ '^[0-9]{2}$') OR ("FromLevel" = 2 AND "FromCode" ~ '^[0-9]{5}$') OR ("FromLevel" = 3 AND "FromCode" ~ '^[0-9]{3}$')),
    CONSTRAINT "CK_AddrUnitMappings_IsActiveSupersededBy" CHECK ("IsActive" = ("SupersededByImportId" IS NULL)),
    CONSTRAINT "CK_AddrUnitMappings_LegalBasis" CHECK (btrim("LegalBasis") <> ''),
    CONSTRAINT "CK_AddrUnitMappings_Level" CHECK ("FromLevel" in (1, 2, 3) AND "ToLevel" in (1, 2)),
    CONSTRAINT "CK_AddrUnitMappings_MappingKind" CHECK ("MappingKind" in (0, 1, 2)),
    CONSTRAINT "CK_AddrUnitMappings_SchemaVersion" CHECK ("FromSchemaVersion" in (1, 2) AND "ToSchemaVersion" in (1, 2)),
    CONSTRAINT "CK_AddrUnitMappings_ToCode" CHECK (("ToLevel" = 1 AND "ToCode" ~ '^[0-9]{2}$') OR ("ToLevel" = 2 AND "ToCode" ~ '^[0-9]{5}$')),
    CONSTRAINT "FK_AddrUnitMappings_AddrUnitMappingImports_ImportId" FOREIGN KEY ("ImportId") REFERENCES "AddrUnitMappingImports" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_AddrNormLedger_CXN_Huyen" ON "AddrNormalizationLedger" ("TenantId", "FromSchemaVersion", "FromDistrictCode") WHERE "Outcome" = 1;

CREATE INDEX "IX_AddrNormLedger_CXN_Tinh" ON "AddrNormalizationLedger" ("TenantId", "FromSchemaVersion", "FromProvinceCode") WHERE "Outcome" = 1;

CREATE INDEX "IX_AddrNormLedger_CXN_Xa" ON "AddrNormalizationLedger" ("TenantId", "FromSchemaVersion", "FromWardCode") WHERE "Outcome" = 1;

CREATE INDEX "IX_AddrNormLedger_KQ_Tinh" ON "AddrNormalizationLedger" ("TenantId", "ToSchemaVersion", "ToProvinceCode") WHERE "Outcome" = 0;

CREATE INDEX "IX_AddrNormLedger_KQ_Xa" ON "AddrNormalizationLedger" ("TenantId", "ToSchemaVersion", "ToWardCode") WHERE "Outcome" = 0;

CREATE INDEX "IX_AddrNormLedger_Tenant_MappingImport" ON "AddrNormalizationLedger" ("TenantId", "MappingImportId") WHERE "Outcome" = 0;

CREATE INDEX "IX_AddrNormLedger_Tenant_ResultAddress" ON "AddrNormalizationLedger" ("TenantId", "ResultAddressId") WHERE "ResultAddressId" IS NOT NULL;

CREATE INDEX "IX_AddrNormLedger_Tenant_ReviewLedger" ON "AddrNormalizationLedger" ("TenantId", "ReviewLedgerId") WHERE "ReviewLedgerId" IS NOT NULL;

CREATE INDEX "IX_AddrNormLedger_Tenant_Source_OccurredAt" ON "AddrNormalizationLedger" ("TenantId", "SourceEntityId", "OccurredAtUtc");

CREATE INDEX "IX_AddrUnitMappingImports_ImportedAtUtc" ON "AddrUnitMappingImports" ("ImportedAtUtc");

CREATE INDEX "IX_AddrUnitMappings_Group_Active" ON "AddrUnitMappings" ("FromSchemaVersion", "ToSchemaVersion", "FromLevel", "FromCode") WHERE "IsActive";

CREATE INDEX "IX_AddrUnitMappings_ImportId" ON "AddrUnitMappings" ("ImportId");

CREATE INDEX "IX_AddrUnitMappings_SupersededBy" ON "AddrUnitMappings" ("SupersededByImportId") WHERE "SupersededByImportId" IS NOT NULL;

CREATE UNIQUE INDEX "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied" ON "AddrUnitMappingImports" ("TenantId", "SourceHash") NULLS NOT DISTINCT WHERE "Outcome" = 0;

CREATE UNIQUE INDEX "UX_AddrUnitMappings_Tenant_Import_FromTo" ON "AddrUnitMappings" ("TenantId", "ImportId", "FromSchemaVersion", "ToSchemaVersion", "FromLevel", "FromCode", "ToLevel", "ToCode") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_AddrUnitMappings_Tenant_FromTo_Active" ON "AddrUnitMappings" ("TenantId", "FromSchemaVersion", "ToSchemaVersion", "FromLevel", "FromCode", "ToLevel", "ToCode") NULLS NOT DISTINCT WHERE "IsActive";

CREATE UNIQUE INDEX "UX_AddrNormLedger_Tenant_IdempotencyKey" ON "AddrNormalizationLedger" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_AddrNormInputTexts_Tenant_Ledger" ON "AddrNormalizationInputTexts" ("TenantId", "LedgerId") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261211032958_Add_Addr003_ChuanHoaDiaChi', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "LoyAccounts" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CustomerId" uuid NOT NULL,
    "Status" integer NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_LoyAccounts" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyAccounts_Status" CHECK ("Status" IN (0, 1, 2))
);

CREATE TABLE "LoyAdjustmentRequests" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AccountId" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    "Reason" character varying(512) NOT NULL,
    "TicketId" character varying(64) NOT NULL,
    "Status" integer NOT NULL,
    "RequestedBy" uuid NOT NULL,
    "DecidedBy" uuid,
    "DecidedAtUtc" timestamp with time zone,
    "AppliedAtUtc" timestamp with time zone,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_LoyAdjustmentRequests" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyAdjustmentRequests_Amount" CHECK ("Amount" <> 0),
    CONSTRAINT "CK_LoyAdjustmentRequests_Status" CHECK ("Status" IN (0, 1, 2, 3, 4))
);

CREATE TABLE "LoyConsumptions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "RedemptionId" uuid NOT NULL,
    "CreditLotId" uuid NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    CONSTRAINT "PK_LoyConsumptions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyConsumptions_Amount" CHECK ("Amount" > 0)
);

CREATE TABLE "LoyCreditLots" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AccountId" uuid NOT NULL,
    "SourceLedgerEntryId" uuid NOT NULL,
    "OriginalAmount" numeric(18,2) NOT NULL,
    "RemainingAmount" numeric(18,2) NOT NULL,
    "EarnedAtUtc" timestamp with time zone NOT NULL,
    "ExpiresAtUtc" timestamp with time zone,
    CONSTRAINT "PK_LoyCreditLots" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyCreditLots_Amount" CHECK ("OriginalAmount" > 0 AND "RemainingAmount" >= 0 AND "RemainingAmount" <= "OriginalAmount")
);

CREATE TABLE "LoyLedgerEntries" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AccountId" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "EntryType" integer NOT NULL,
    "AmountDelta" numeric(18,2) NOT NULL,
    "BalanceAfter" numeric(18,2) NOT NULL,
    "ReferenceType" character varying(64) NOT NULL,
    "ReferenceId" character varying(128) NOT NULL,
    "RuleId" uuid,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "Note" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_LoyLedgerEntries" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyLedgerEntries_EntryType" CHECK ("EntryType" IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT "CK_LoyLedgerEntries_Sign" CHECK (("EntryType" IN (0, 2) AND "AmountDelta" > 0) OR ("EntryType" IN (1, 4) AND "AmountDelta" < 0) OR ("EntryType" = 3 AND "AmountDelta" <= 0) OR ("EntryType" = 5 AND "AmountDelta" <> 0))
);

CREATE TABLE "LoyProgramRules" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Name" character varying(128) NOT NULL,
    "EarningRate" numeric(18,6) NOT NULL,
    "MinRedeemAmount" numeric(18,2) NOT NULL,
    "MaxRedeemPercentOfOrder" integer NOT NULL,
    "PointExpiryDays" integer,
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "IsActive" boolean NOT NULL,
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_LoyProgramRules" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyProgramRules_Values" CHECK ("EarningRate" >= 0 AND "MinRedeemAmount" >= 0 AND "MaxRedeemPercentOfOrder" BETWEEN 0 AND 100 AND ("PointExpiryDays" IS NULL OR "PointExpiryDays" > 0)),
    CONSTRAINT "CK_LoyProgramRules_Window" CHECK ("EffectiveTo" IS NULL OR "EffectiveTo" > "EffectiveFrom")
);

CREATE TABLE "LoyRedemptions" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "AccountId" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    "Status" integer NOT NULL,
    "IdempotencyKey" character varying(256) NOT NULL,
    "OrderId" uuid,
    "RetailBillId" uuid,
    "AppliedAtUtc" timestamp with time zone NOT NULL,
    "VoidedAtUtc" timestamp with time zone,
    "OrphanCheckedAtUtc" timestamp with time zone,
    "BalanceAfter" numeric(18,2) NOT NULL,
    "VoidReason" character varying(512),
    "ExtraProperties" text NOT NULL,
    "ConcurrencyStamp" character varying(40) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    "LastModificationTime" timestamp with time zone,
    "LastModifierId" uuid,
    "IsDeleted" boolean NOT NULL DEFAULT FALSE,
    "DeleterId" uuid,
    "DeletionTime" timestamp with time zone,
    CONSTRAINT "PK_LoyRedemptions" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_LoyRedemptions_Amount" CHECK ("Amount" > 0),
    CONSTRAINT "CK_LoyRedemptions_MotNguon" CHECK (NOT ("OrderId" IS NOT NULL AND "RetailBillId" IS NOT NULL)),
    CONSTRAINT "CK_LoyRedemptions_Status" CHECK ("Status" IN (0, 1, 2, 3))
);

CREATE UNIQUE INDEX "UX_LoyAccounts_TenantId_CustomerId" ON "LoyAccounts" ("TenantId", "CustomerId") NULLS NOT DISTINCT;

CREATE INDEX "IX_LoyAdjustmentRequests_TenantId_Status_CreationTime" ON "LoyAdjustmentRequests" ("TenantId", "Status", "CreationTime");

CREATE UNIQUE INDEX "UX_LoyConsumptions_RedemptionId_CreditLotId" ON "LoyConsumptions" ("RedemptionId", "CreditLotId");

CREATE INDEX "IX_LoyCreditLots_AccountId_Fifo" ON "LoyCreditLots" ("AccountId", "ExpiresAtUtc", "EarnedAtUtc", "Id") WHERE "RemainingAmount" > 0;

CREATE INDEX "IX_LoyCreditLots_TenantId_ExpiresAtUtc_Remaining" ON "LoyCreditLots" ("TenantId", "ExpiresAtUtc", "RemainingAmount");

CREATE UNIQUE INDEX "UX_LoyCreditLots_SourceLedgerEntryId" ON "LoyCreditLots" ("SourceLedgerEntryId");

CREATE INDEX "IX_LoyLedgerEntries_TenantId_AccountId_OccurredAtUtc" ON "LoyLedgerEntries" ("TenantId", "AccountId", "OccurredAtUtc");

CREATE UNIQUE INDEX "UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType" ON "LoyLedgerEntries" ("TenantId", "ReferenceType", "ReferenceId", "EntryType") NULLS NOT DISTINCT;

CREATE INDEX "IX_LoyRedemptions_Orphan" ON "LoyRedemptions" ("TenantId", "AppliedAtUtc") WHERE "Status" = 1 AND "OrderId" IS NOT NULL AND "OrphanCheckedAtUtc" IS NULL;

CREATE UNIQUE INDEX "UX_LoyRedemptions_TenantId_IdempotencyKey" ON "LoyRedemptions" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_LoyRedemptions_TenantId_OrderId" ON "LoyRedemptions" ("TenantId", "OrderId") NULLS NOT DISTINCT WHERE "OrderId" IS NOT NULL;

CREATE UNIQUE INDEX "UX_LoyRedemptions_TenantId_RetailBillId" ON "LoyRedemptions" ("TenantId", "RetailBillId") NULLS NOT DISTINCT WHERE "RetailBillId" IS NOT NULL;

CREATE EXTENSION IF NOT EXISTS btree_gist;

ALTER TABLE "LoyProgramRules"
    ADD CONSTRAINT "EX_LoyProgramRules_Tenant_Window"
    EXCLUDE USING gist (
        (COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid)) WITH =,
        daterange("EffectiveFrom", "EffectiveTo", '[)') WITH &&
    ) WHERE ("IsActive" AND NOT "IsDeleted");

CREATE FUNCTION loy_ledger_entries_append_only() RETURNS trigger AS $$
BEGIN
    RAISE EXCEPTION 'LoyLedgerEntries là append-only (%): không được UPDATE/DELETE', TG_OP
        USING ERRCODE = 'restrict_violation';
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER "LoyLedgerEntries_AppendOnly"
    BEFORE UPDATE OR DELETE ON "LoyLedgerEntries"
    FOR EACH ROW EXECUTE FUNCTION loy_ledger_entries_append_only();

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261212003706_Added_Loyalty_Points', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE UNIQUE INDEX "UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId" ON "LoyAdjustmentRequests" ("TenantId", "CustomerId", "TicketId") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261212163116_Added_LoyAdjustmentRequests_Ticket_Unique', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "ShpCarriers" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProviderCode" character varying(32) NOT NULL,
    "DisplayName" character varying(256) NOT NULL,
    "IsEnabled" boolean NOT NULL,
    "AddressModel" integer NOT NULL,
    "ConfigKey" character varying(64) NOT NULL,
    CONSTRAINT "PK_ShpCarriers" PRIMARY KEY ("Id")
);

CREATE TABLE "ShpShipments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "OrderId" uuid NOT NULL,
    "OrderNumber" character varying(64),
    "Generation" integer NOT NULL,
    "ChannelCode" character varying(32),
    "ProviderCode" character varying(32) NOT NULL,
    "ClientOrderCode" character varying(64) NOT NULL,
    "ProviderTrackingCode" character varying(64),
    "Status" integer NOT NULL,
    "StatusSource" integer NOT NULL,
    "ConfirmedAtUtc" timestamp with time zone,
    "PendingConfirmStatus" integer,
    "ProviderStatusCode" character varying(64),
    "LastProviderEventAtUtc" timestamp with time zone,
    "SlaDueAtUtc" timestamp with time zone,
    "ReconcileAttemptCount" integer NOT NULL,
    "LastReconciledAtUtc" timestamp with time zone,
    "CodAmount" numeric(18,4) NOT NULL,
    "CodCurrency" character(3) NOT NULL,
    "ShippingFee" numeric(18,4),
    "ShippingFeeCurrency" character(3),
    "EstimatedShippingFee" numeric(18,4),
    "SubmitAttemptCount" integer NOT NULL,
    "TotalWeightGrams" integer,
    "RecipientName" character varying(256),
    "RecipientPhone" character varying(32),
    "DeliverySchemaVersion" integer,
    "DeliveryTinhCode" character varying(32),
    "DeliveryHuyenCode" character varying(32),
    "DeliveryXaCode" character varying(32),
    "DeliveryTenTinh" character varying(256),
    "DeliveryTenHuyen" character varying(256),
    "DeliveryTenXa" character varying(256),
    "DeliverySoNhaDuong" character varying(512),
    "DeliveryDiaChiDayDu" character varying(1024),
    "FailureCode" character varying(64),
    "FailureReason" character varying(2048),
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ShpShipments" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ShpShipments_BR004" CHECK (("Status" NOT IN (7, 8)) OR ("ConfirmedAtUtc" IS NOT NULL AND "StatusSource" = 1)),
    CONSTRAINT "CK_ShpShipments_ClientOrderCode" CHECK ("ClientOrderCode" <> ''),
    CONSTRAINT "CK_ShpShipments_CodCurrency" CHECK ("CodCurrency" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_ShpShipments_Created_TrackingCode" CHECK ("Status" <> 0 OR "ProviderTrackingCode" IS NOT NULL),
    CONSTRAINT "CK_ShpShipments_Generation" CHECK ("Generation" >= 1),
    CONSTRAINT "CK_ShpShipments_PhiKhiCoTrangThaiHang" CHECK ("Status" IN (9, 10, 11, 12) OR ("ShippingFee" IS NOT NULL AND "ShippingFeeCurrency" IS NOT NULL)),
    CONSTRAINT "CK_ShpShipments_ShippingFeeCurrency" CHECK ("ShippingFeeCurrency" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_ShpShipments_TienKhongAm" CHECK ("CodAmount" >= 0 AND "ShippingFee" >= 0 AND "EstimatedShippingFee" >= 0)
);

CREATE TABLE "ShpShippingServices" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "CarrierId" uuid NOT NULL,
    "ProviderServiceId" character varying(64) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "IsEnabled" boolean NOT NULL,
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    CONSTRAINT "PK_ShpShippingServices" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ShpShippingServices_ShpCarriers_CarrierId" FOREIGN KEY ("CarrierId") REFERENCES "ShpCarriers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ShpShipmentCreateAttempts" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ShipmentId" uuid NOT NULL,
    "AttemptNo" integer NOT NULL,
    "ClientOrderCode" character varying(64) NOT NULL,
    "Result" integer NOT NULL,
    "ProviderTrackingCode" character varying(64),
    "FailureCode" character varying(64),
    "FailureMessage" character varying(2000),
    "RequestPayloadHash" character(64) NOT NULL,
    "DurationMs" integer NOT NULL,
    "CorrelationId" character varying(64),
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ShpShipmentCreateAttempts" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ShpShipmentCreateAttempts_AttemptNo" CHECK (("Result" = 4 AND "AttemptNo" = 0) OR ("Result" <> 4 AND "AttemptNo" >= 1)),
    CONSTRAINT "CK_ShpShipmentCreateAttempts_Created_TrackingCode" CHECK ("Result" <> 0 OR "ProviderTrackingCode" IS NOT NULL),
    CONSTRAINT "CK_ShpShipmentCreateAttempts_PayloadHash" CHECK ("RequestPayloadHash" ~ '^[0-9a-f]{64}$'),
    CONSTRAINT "FK_ShpShipmentCreateAttempts_ShpShipments_ShipmentId" FOREIGN KEY ("ShipmentId") REFERENCES "ShpShipments" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ShpShippingRates" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ShippingServiceId" uuid NOT NULL,
    "FromProvinceCode" character varying(32) NOT NULL,
    "ToProvinceCode" character varying(32),
    "WeightFromGrams" integer NOT NULL,
    "WeightToGrams" integer,
    "BaseFee" numeric(18,4) NOT NULL,
    "BaseFeeCurrency" character(3) NOT NULL,
    "ExtraFeePerKg" numeric(18,4),
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "Source" integer NOT NULL,
    "SyncedAtUtc" timestamp with time zone,
    CONSTRAINT "PK_ShpShippingRates" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ShpShippingRates_ShpShippingServices_ShippingServiceId" FOREIGN KEY ("ShippingServiceId") REFERENCES "ShpShippingServices" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "UX_ShpCarriers_TenantId_ProviderCode" ON "ShpCarriers" ("TenantId", "ProviderCode") NULLS NOT DISTINCT;

CREATE INDEX "IX_ShpShipmentCreateAttempts_ShipmentId" ON "ShpShipmentCreateAttempts" ("ShipmentId");

CREATE INDEX "IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode" ON "ShpShipmentCreateAttempts" ("TenantId", "ClientOrderCode");

CREATE UNIQUE INDEX "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo" ON "ShpShipmentCreateAttempts" ("TenantId", "ShipmentId", "AttemptNo") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created" ON "ShpShipmentCreateAttempts" ("TenantId", "ShipmentId", "Result") NULLS NOT DISTINCT WHERE "Result" = 0;

CREATE INDEX "IX_ShpShipments_TenantId_OrderId" ON "ShpShipments" ("TenantId", "OrderId");

CREATE INDEX "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending" ON "ShpShipments" ("TenantId", "ProviderCode", "LastReconciledAtUtc") WHERE "PendingConfirmStatus" IS NOT NULL;

CREATE INDEX "IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc" ON "ShpShipments" ("TenantId", "ProviderCode", "LastReconciledAtUtc");

CREATE INDEX "IX_ShpShipments_TenantId_Status_SlaDueAtUtc" ON "ShpShipments" ("TenantId", "Status", "SlaDueAtUtc");

CREATE INDEX "IX_ShpShipments_TenantId_Status_SubmitAttemptCount" ON "ShpShipments" ("TenantId", "Status", "SubmitAttemptCount");

CREATE UNIQUE INDEX "UX_ShpShipments_TenantId_OrderId_Generation" ON "ShpShipments" ("TenantId", "OrderId", "Generation") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode" ON "ShpShipments" ("TenantId", "ProviderCode", "ClientOrderCode") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode" ON "ShpShipments" ("TenantId", "ProviderCode", "ProviderTrackingCode") NULLS NOT DISTINCT WHERE "ProviderTrackingCode" IS NOT NULL;

CREATE INDEX "IX_ShpShippingRates_ShippingServiceId" ON "ShpShippingRates" ("ShippingServiceId");

CREATE UNIQUE INDEX "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective" ON "ShpShippingRates" ("TenantId", "ShippingServiceId", "FromProvinceCode", "ToProvinceCode", "WeightFromGrams", "EffectiveFrom") NULLS NOT DISTINCT;

CREATE INDEX "IX_ShpShippingServices_CarrierId" ON "ShpShippingServices" ("CarrierId");

CREATE UNIQUE INDEX "UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective" ON "ShpShippingServices" ("TenantId", "CarrierId", "ProviderServiceId", "EffectiveFrom") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261213021124_Added_ShippingHub_CarriersAndShipments', '10.0.11');

COMMIT;

START TRANSACTION;
CREATE TABLE "ShpCarrierStatusMappings" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProviderCode" character varying(32) NOT NULL,
    "ProviderStatusCode" character varying(64) NOT NULL,
    "InternalStatus" integer NOT NULL,
    "IsConfirmedByCarrier" boolean NOT NULL,
    "Note" character varying(512),
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "ApprovedBy" uuid,
    "ApprovedAtUtc" timestamp with time zone,
    CONSTRAINT "PK_ShpCarrierStatusMappings" PRIMARY KEY ("Id")
);

CREATE TABLE "ShpDiscrepancies" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ShipmentId" uuid NOT NULL,
    "RunId" character varying(40) NOT NULL,
    "Kind" integer NOT NULL,
    "ExpectedStatus" integer NOT NULL,
    "ActualStatus" integer,
    "ExpectedAmount" numeric(18,4),
    "ActualAmount" numeric(18,4),
    "Currency" character(3),
    "ActualCurrency" character(3),
    "DetectedAtUtc" timestamp with time zone NOT NULL,
    "LastSeenAtUtc" timestamp with time zone NOT NULL,
    "ResolvedAtUtc" timestamp with time zone,
    "ResolutionNote" character varying(2048),
    CONSTRAINT "PK_ShpDiscrepancies" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ShpDiscrepancies_ShpShipments_ShipmentId" FOREIGN KEY ("ShipmentId") REFERENCES "ShpShipments" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ShpShipmentEvents" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ProviderCode" character varying(32) NOT NULL,
    "ProviderEventId" character varying(128) NOT NULL,
    "ProviderTrackingCode" character varying(64),
    "ProviderStatusCode" character varying(64),
    "MappedStatus" integer,
    "ProviderOccurredAtUtc" timestamp with time zone,
    "ReceivedAtUtc" timestamp with time zone NOT NULL,
    "ProcessedAtUtc" timestamp with time zone,
    "Status" integer NOT NULL,
    "AttemptCount" integer NOT NULL,
    "PayloadHash" character(64) NOT NULL,
    "PayloadHashVersion" integer NOT NULL,
    "RawPayloadMasked" text NOT NULL,
    "SourceIp" character varying(64),
    "FailureCode" character varying(64),
    "CorrelationId" character varying(64),
    CONSTRAINT "PK_ShpShipmentEvents" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ShpShipmentEvents_PayloadHash" CHECK ("PayloadHash" ~ '^[0-9a-f]{64}$')
);

CREATE UNIQUE INDEX "UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom" ON "ShpCarrierStatusMappings" ("TenantId", "ProviderCode", "ProviderStatusCode", "EffectiveFrom") NULLS NOT DISTINCT;

CREATE INDEX "IX_ShpDiscrepancies_ShipmentId" ON "ShpDiscrepancies" ("ShipmentId");

CREATE INDEX "IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc" ON "ShpDiscrepancies" ("TenantId", "ResolvedAtUtc", "DetectedAtUtc");

CREATE UNIQUE INDEX "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open" ON "ShpDiscrepancies" ("TenantId", "ShipmentId", "Kind") NULLS NOT DISTINCT WHERE "ResolvedAtUtc" IS NULL;

CREATE UNIQUE INDEX "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId" ON "ShpDiscrepancies" ("TenantId", "ShipmentId", "Kind", "RunId") NULLS NOT DISTINCT;

CREATE INDEX "IX_ShpShipmentEvents_PayloadHash" ON "ShpShipmentEvents" ("PayloadHash");

CREATE INDEX "IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt" ON "ShpShipmentEvents" ("TenantId", "ProviderTrackingCode", "ProviderOccurredAtUtc");

CREATE INDEX "IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc" ON "ShpShipmentEvents" ("TenantId", "Status", "ReceivedAtUtc");

CREATE UNIQUE INDEX "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId" ON "ShpShipmentEvents" ("TenantId", "ProviderCode", "ProviderEventId") NULLS NOT DISTINCT;

CREATE FUNCTION shp_shipment_events_append_only() RETURNS trigger AS $$
BEGIN
    IF TG_OP IN ('DELETE', 'TRUNCATE') THEN
        RAISE EXCEPTION 'ShpShipmentEvents là append-only (%): không được DELETE/TRUNCATE', TG_OP
            USING ERRCODE = '23001';
    END IF;

    IF OLD."Status" <> 0 THEN
        RAISE EXCEPTION 'ShpShipmentEvents là append-only (UPDATE): dòng đã xử lý (Status <> Received) là bất biến'
            USING ERRCODE = '23001';
    END IF;

    IF (to_jsonb(NEW) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus'])
       IS DISTINCT FROM
       (to_jsonb(OLD) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus']) THEN
        RAISE EXCEPTION 'ShpShipmentEvents là append-only (UPDATE): chỉ được đổi Status/AttemptCount/ProcessedAtUtc/FailureCode/MappedStatus'
            USING ERRCODE = '23001';
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER "TR_ShpShipmentEvents_AppendOnly"
    BEFORE UPDATE OR DELETE ON "ShpShipmentEvents"
    FOR EACH ROW EXECUTE FUNCTION shp_shipment_events_append_only();

CREATE TRIGGER "TR_ShpShipmentEvents_NoTruncate"
    BEFORE TRUNCATE ON "ShpShipmentEvents"
    FOR EACH STATEMENT EXECUTE FUNCTION shp_shipment_events_append_only();

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ShpDiscrepancies" ADD CONSTRAINT "CK_ShpDiscrepancies_ActualAmount_Currency" CHECK ("ActualAmount" IS NULL OR "ActualCurrency" IS NOT NULL);

ALTER TABLE "ShpDiscrepancies" ADD CONSTRAINT "CK_ShpDiscrepancies_ActualCurrency" CHECK ("ActualCurrency" ~ '^[A-Z]{3}$');

ALTER TABLE "ShpDiscrepancies" ADD CONSTRAINT "CK_ShpDiscrepancies_ActualStatus" CHECK ("ActualStatus" IS NOT NULL OR "Kind" NOT IN (0, 2));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261214091433_Added_ShippingHub_DiscrepancyChecks', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "AddrNormalizationLedger" ADD CONSTRAINT "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion" CHECK (("FromProvinceCode" IS NULL AND "FromDistrictCode" IS NULL AND "FromWardCode" IS NULL) OR "FromSchemaVersion" IS NOT NULL);

ALTER TABLE "AddrNormalizationLedger" ADD CONSTRAINT "CK_AddrNormalizationLedger_ToCodeHasSchemaVersion" CHECK (("ToProvinceCode" IS NULL AND "ToWardCode" IS NULL) OR "ToSchemaVersion" IS NOT NULL);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ShpShipments" ADD "CodLastConfirmedAtUtc" timestamp with time zone;

CREATE TABLE "ShpCodAdjustments" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ShipmentId" uuid NOT NULL,
    "AttemptNo" integer NOT NULL,
    "OldCodAmount" numeric(18,4) NOT NULL,
    "NewCodAmount" numeric(18,4) NOT NULL,
    "Currency" character(3) NOT NULL,
    "Reason" character varying(512) NOT NULL,
    "Status" integer NOT NULL,
    "RequiresOtp" boolean NOT NULL,
    "OtpSentAtUtc" timestamp with time zone,
    "OtpExpiresAtUtc" timestamp with time zone,
    "OtpAttemptCount" integer NOT NULL,
    "IdempotencyKey" character varying(160) NOT NULL,
    "PayloadHash" character(64) NOT NULL,
    "ProviderRequestRef" character varying(128),
    "FailureCode" character varying(64),
    "FailureReason" character varying(2048),
    "ConfirmedAtUtc" timestamp with time zone,
    "ApprovedBy" uuid,
    "ApprovedAtUtc" timestamp with time zone,
    "ClosedBy" uuid,
    "ClosedAtUtc" timestamp with time zone,
    "RequestedBy" uuid NOT NULL,
    "RequestedAtUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(64),
    CONSTRAINT "PK_ShpCodAdjustments" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ShpCodAdjustments_ConfirmedAt" CHECK ("Status" <> 5 OR "ConfirmedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ShpCodAdjustments_Currency" CHECK ("Currency" ~ '^[A-Z]{3}$'),
    CONSTRAINT "CK_ShpCodAdjustments_OtpRequiresOtp" CHECK ("Status" NOT IN (2, 3) OR "RequiresOtp"),
    CONSTRAINT "CK_ShpCodAdjustments_OtpSentAt" CHECK ("Status" NOT IN (2, 3) OR "OtpSentAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ShpCodAdjustments_Reason" CHECK (length(btrim("Reason")) >= 10),
    CONSTRAINT "CK_ShpCodAdjustments_TienKhongAm" CHECK ("NewCodAmount" >= 0 AND "OldCodAmount" >= 0)
);

CREATE TABLE "ShpCodRecords" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ShipmentId" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "Amount" numeric(18,4) NOT NULL,
    "Currency" character(3) NOT NULL,
    "Status" integer NOT NULL,
    "CollectedAtUtc" timestamp with time zone,
    "RemittedAtUtc" timestamp with time zone,
    "ReconciledAtUtc" timestamp with time zone,
    "ReconciledByRunId" character varying(32),
    "ReconLineId" uuid,
    "ReconMatchedAtUtc" timestamp with time zone,
    CONSTRAINT "PK_ShpCodRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ShpCodRecords_AmountKhongAm" CHECK ("Amount" >= 0),
    CONSTRAINT "CK_ShpCodRecords_CollectedAt" CHECK ("Status" <> 1 OR "CollectedAtUtc" IS NOT NULL),
    CONSTRAINT "CK_ShpCodRecords_ReconLine" CHECK ("Status" NOT IN (1, 2, 3) OR "ReconLineId" IS NOT NULL),
    CONSTRAINT "CK_ShpCodRecords_ReconPair" CHECK (("ReconLineId" IS NULL) = ("ReconMatchedAtUtc" IS NULL))
);

CREATE INDEX "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered" ON "ShpShipments" ("TenantId", "ProviderCode", "ConfirmedAtUtc", "Id") WHERE "Status" = 7 AND "ConfirmedAtUtc" IS NOT NULL;

CREATE INDEX "IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc" ON "ShpCodAdjustments" ("TenantId", "ShipmentId", "RequestedAtUtc");

CREATE INDEX "IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc" ON "ShpCodAdjustments" ("TenantId", "Status", "RequestedAtUtc");

CREATE UNIQUE INDEX "UX_ShpCodAdjustments_TenantId_IdempotencyKey" ON "ShpCodAdjustments" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo" ON "ShpCodAdjustments" ("TenantId", "ShipmentId", "AttemptNo") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_ShpCodAdjustments_TenantId_ShipmentId_Open" ON "ShpCodAdjustments" ("TenantId", "ShipmentId") NULLS NOT DISTINCT WHERE "Status" IN (0, 1, 2, 3, 6);

CREATE INDEX "IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched" ON "ShpCodRecords" ("TenantId", "ShipmentId") WHERE "Status" = 0 AND "ReconLineId" IS NOT NULL;

CREATE UNIQUE INDEX "UX_ShpCodRecords_TenantId_ShipmentId" ON "ShpCodRecords" ("TenantId", "ShipmentId") NULLS NOT DISTINCT;

INSERT INTO "ShpCodRecords" ("Id", "TenantId", "ShipmentId", "OrderId", "Amount", "Currency", "Status")
SELECT gen_random_uuid(), s."TenantId", s."Id", s."OrderId", s."CodAmount", s."CodCurrency",
       CASE WHEN s."Status" IN (9, 8)
            THEN 4 ELSE 0 END
FROM "ShpShipments" s
WHERE s."ProviderTrackingCode" IS NOT NULL
ON CONFLICT ("TenantId", "ShipmentId") DO NOTHING;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261222161346_Added_ShippingHub_Cod', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "OrdReturns" ADD "LastReceiptRevision" integer;

ALTER TABLE "OrdReturns" ADD "RefundStatus" integer NOT NULL DEFAULT 0;

ALTER TABLE "OrdReturns" ADD "TaxRefundedAmount" numeric(18,4) NOT NULL DEFAULT 0.0;

ALTER TABLE "OrdReturnLines" ADD "OrderDiscountAllocatedSnapshot" numeric(18,4);

ALTER TABLE "OrdReturnLines" ADD "OrderLineQuantitySnapshot" integer NOT NULL DEFAULT 0;

ALTER TABLE "OrdReturnLines" ADD "OrderTaxAllocatedSnapshot" numeric(18,4);

ALTER TABLE "OrdReturnLines" ADD "ReturnedBeforeQuantity" integer NOT NULL DEFAULT 0;

ALTER TABLE "OrdOrders" ADD "CustomerLedgerPostedAtUtc" timestamp with time zone;

UPDATE "OrdReturnLines" AS rl
SET "OrderLineQuantitySnapshot" = COALESCE(
        (SELECT ol."Quantity" FROM "OrdOrderLines" AS ol WHERE ol."Id" = rl."OrderLineId"), rl."Quantity"),
    "ReturnedBeforeQuantity" = 0
WHERE rl."OrderLineQuantitySnapshot" = 0;

UPDATE "OrdReturns"
SET "RefundStatus" = CASE
        WHEN "Status" IN (2, 3) THEN 0
        WHEN "Status" = 5 THEN CASE WHEN "RefundedAmount" > 0 THEN 3 ELSE 0 END
        ELSE 1
    END
WHERE "RefundStatus" = 0;

CREATE TABLE "OrdRefunds" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "ReturnId" uuid NOT NULL,
    "AttemptNo" integer NOT NULL,
    "Amount" numeric(18,4) NOT NULL,
    "Currency" character varying(8) NOT NULL,
    "Status" integer NOT NULL,
    "Method" integer NOT NULL,
    "ProviderCode" character varying(32),
    "MerchantReference" character varying(64) NOT NULL,
    "ProviderRefundId" character varying(128),
    "PaymentTransactionId" uuid,
    "PaymentRefundId" uuid,
    "IdempotencyKey" character varying(256) NOT NULL,
    "EvidenceReference" character varying(128),
    "FailureCode" character varying(64),
    "FailureReason" character varying(2048),
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    "CorrelationId" character varying(64) NOT NULL,
    "CreationTime" timestamp with time zone NOT NULL,
    "CreatorId" uuid,
    CONSTRAINT "PK_OrdRefunds" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_OrdRefunds_Amount_Duong" CHECK ("Amount" > 0),
    CONSTRAINT "CK_OrdRefunds_HoanTay_CoChungTu" CHECK ("Method" <> 1 OR length(btrim(coalesce("EvidenceReference",''))) > 0),
    CONSTRAINT "CK_OrdRefunds_ThanhCong_CoBangChung" CHECK ("Status" <> 1 OR "ProviderRefundId" IS NOT NULL OR "EvidenceReference" IS NOT NULL),
    CONSTRAINT "FK_OrdRefunds_OrdReturns_ReturnId" FOREIGN KEY ("ReturnId") REFERENCES "OrdReturns" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_OrdReturns_TenantId_Status_GoodsStatus_RefundStatus" ON "OrdReturns" ("TenantId", "Status", "GoodsStatus", "RefundStatus");

ALTER TABLE "OrdReturns" ADD CONSTRAINT "CK_OrdReturns_Dong_TienDaXong" CHECK ("Status" <> 5 OR "RefundStatus" IN (0,3));

ALTER TABLE "OrdReturnLines" ADD CONSTRAINT "CK_OrdReturnLines_Snapshot_HopLe" CHECK ("ReturnedBeforeQuantity" >= 0 AND "ReturnedBeforeQuantity" + "Quantity" <= "OrderLineQuantitySnapshot");

CREATE INDEX "IX_OrdRefunds_ReturnId" ON "OrdRefunds" ("ReturnId");

CREATE UNIQUE INDEX "IX_OrdRefunds_TenantId_IdempotencyKey" ON "OrdRefunds" ("TenantId", "IdempotencyKey") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId" ON "OrdRefunds" ("TenantId", "ProviderCode", "ProviderRefundId") NULLS NOT DISTINCT WHERE "ProviderRefundId" IS NOT NULL;

CREATE UNIQUE INDEX "IX_OrdRefunds_TenantId_ReturnId_AttemptNo" ON "OrdRefunds" ("TenantId", "ReturnId", "AttemptNo") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "IX_OrdRefunds_TenantId_ReturnId_Open" ON "OrdRefunds" ("TenantId", "ReturnId") NULLS NOT DISTINCT WHERE "Status" IN (0,3);

CREATE INDEX "IX_OrdRefunds_TenantId_Status_OccurredAtUtc" ON "OrdRefunds" ("TenantId", "Status", "OccurredAtUtc");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261223233950_Added_Sales_ReturnRefunds', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "ShpShipments" ADD "ProviderDeliveredAtUtc" timestamp with time zone;

CREATE INDEX "IX_ShpShipments_TenantId_ConfirmedAt_Delivered" ON "ShpShipments" ("TenantId", "ConfirmedAtUtc", "Id") WHERE "Status" = 7;

CREATE INDEX "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered" ON "ShpShipments" ("TenantId", "ProviderDeliveredAtUtc") WHERE "Status" = 7 AND "ProviderDeliveredAtUtc" IS NOT NULL;

ALTER TABLE "ShpShipments" ADD CONSTRAINT "CK_ShpShipments_ProviderDeliveredAt" CHECK ("ProviderDeliveredAtUtc" IS NULL OR ("Status" = 7 AND "ProviderDeliveredAtUtc" <= "ConfirmedAtUtc"));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261226134601_Added_ShippingHub_ProviderDeliveredAt', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "RptFactSalesLines" ADD "CostMissing" boolean NOT NULL DEFAULT TRUE;

ALTER TABLE "RptFactSalesLines" ADD "CostUnitAmount" numeric(18,4);

ALTER TABLE "RptAggDailySales" ADD "ChannelFeeAmount" numeric(18,2);

ALTER TABLE "RptAggDailySales" ADD "ChannelFeeMissingCount" integer;

ALTER TABLE "RptAggDailySales" ADD "SettlementPendingCount" integer;

ALTER TABLE "RptAggDailySales" ADD "ShippingFeeActualAmount" numeric(18,2);

ALTER TABLE "RptAggDailySales" ADD "ShippingFeeMissingCount" integer;

ALTER TABLE "RptFactSalesLines" ADD CONSTRAINT "CK_RptFactSalesLines_GiaVon_CoCo" CHECK ("CostMissing" = ("CostUnitAmount" IS NULL));

ALTER TABLE "RptFactSalesLines" ADD CONSTRAINT "CK_RptFactSalesLines_GiaVon_KhongAm" CHECK ("CostUnitAmount" IS NULL OR "CostUnitAmount" >= 0);

ALTER TABLE "RptAggDailySales" ADD CONSTRAINT "CK_RptAggDailySales_Phi_CungCo" CHECK (num_nulls("ChannelFeeAmount", "ShippingFeeActualAmount", "SettlementPendingCount", "ShippingFeeMissingCount", "ChannelFeeMissingCount") IN (0, 5));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261227025615_Wp32_BaoCao_LaiGop', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "RepRunLogs" ADD "AttemptNo" integer NOT NULL DEFAULT 0;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261229011604_Wp33_LuotChay_AttemptNo', '10.0.11');

COMMIT;

START TRANSACTION;
ALTER TABLE "RepRunLogs" DROP CONSTRAINT "CK_RepRunLogs_Projection_HopLe";

ALTER TABLE "RepConsistencyChecks" DROP CONSTRAINT "CK_RepConsistencyChecks_MismatchKind_HopLe";

ALTER TABLE "RepConsistencyChecks" DROP CONSTRAINT "CK_RepConsistencyChecks_Projection_HopLe";

CREATE TABLE "RptChannelDailyPerformance" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BusinessDate" date NOT NULL,
    "ChannelCode" character varying(32) NOT NULL,
    "ChannelShopId" uuid,
    "GrossOrders" integer NOT NULL,
    "CancelledOrders" integer NOT NULL,
    "ReturnedOrders" integer NOT NULL,
    "UnitsSold" numeric(18,3) NOT NULL,
    "RevenueOrderCount" integer NOT NULL,
    "GrossRevenueAmount" numeric(18,4) NOT NULL,
    "DiscountAmount" numeric(18,4) NOT NULL,
    "TaxAmount" numeric(18,4) NOT NULL,
    "ShippingCollectedAmount" numeric(18,4) NOT NULL,
    "ChannelFeeEstimatedAmount" numeric(18,4),
    "ChannelFeeActualAmount" numeric(18,4),
    "NetRevenueAmount" numeric(18,4) NOT NULL,
    "RefundAmount" numeric(18,4) NOT NULL,
    "AovAmount" numeric(18,4),
    "GrossMargin1Amount" numeric(18,4),
    "GrossMargin2Amount" numeric(18,4),
    "ShippingFeeMissingCount" integer NOT NULL,
    "ChannelFeeMissingCount" integer NOT NULL,
    "CostMissing" boolean NOT NULL,
    "SettlementPending" boolean NOT NULL,
    "CodUnreconciled" boolean NOT NULL,
    "UnclassifiedTaxSkuCount" integer NOT NULL,
    "Currency" character(3) NOT NULL,
    "RunId" uuid NOT NULL,
    "LastAggregatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_RptChannelDailyPerformance" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptChannelDailyPerformance_LaiGop1_CoCo" CHECK ("CostMissing" = ("GrossMargin1Amount" IS NULL)),
    CONSTRAINT "CK_RptChannelDailyPerformance_LaiGop2_CungTrong" CHECK (("GrossMargin1Amount" IS NULL) = ("GrossMargin2Amount" IS NULL)),
    CONSTRAINT "CK_RptChannelDailyPerformance_PhiSanThucTe_ChoDoiSoat" CHECK ("SettlementPending" OR "ChannelFeeActualAmount" IS NULL)
);

CREATE TABLE "RptInventoryDailySnapshots" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "BusinessDate" date NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "OpeningQty" numeric(18,3) NOT NULL,
    "ReceiptQty" numeric(18,3) NOT NULL,
    "SaleQty" numeric(18,3) NOT NULL,
    "ReturnQty" numeric(18,3) NOT NULL,
    "AdjustmentDelta" numeric(18,3) NOT NULL,
    "TransferInQty" numeric(18,3) NOT NULL,
    "TransferOutQty" numeric(18,3) NOT NULL,
    "ClosingOnHand" numeric(18,3) NOT NULL,
    "ClosingReserved" numeric(18,3) NOT NULL,
    "ClosingAvailable" numeric(18,3) NOT NULL,
    "InventoryValueAmount" numeric(18,4),
    "Currency" character(3) NOT NULL,
    "CostMissing" boolean NOT NULL,
    "LastAggregatedAtUtc" timestamp with time zone NOT NULL,
    "RunId" uuid NOT NULL,
    CONSTRAINT "PK_RptInventoryDailySnapshots" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptInventoryDailySnapshots_GiaTri_CoCo" CHECK ("CostMissing" = ("InventoryValueAmount" IS NULL)),
    CONSTRAINT "CK_RptInventoryDailySnapshots_KhaDung_TrongKhoang" CHECK ("ClosingAvailable" >= 0 AND "ClosingAvailable" <= "ClosingOnHand" - "ClosingReserved"),
    CONSTRAINT "CK_RptInventoryDailySnapshots_TonCuoi_KhongAm" CHECK ("ClosingOnHand" >= 0 AND "ClosingReserved" >= 0)
);

CREATE TABLE "RptInventoryTurnover" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "PeriodStart" date NOT NULL,
    "PeriodEnd" date NOT NULL,
    "WarehouseId" uuid NOT NULL,
    "Sku" character varying(64) NOT NULL,
    "OpeningQty" numeric(18,3) NOT NULL,
    "ClosingQty" numeric(18,3) NOT NULL,
    "AverageQty" numeric(18,3) NOT NULL,
    "CogsAmount" numeric(18,4),
    "OpeningValueAmount" numeric(18,4),
    "ClosingValueAmount" numeric(18,4),
    "TurnoverRatio" numeric(18,6),
    "DaysOfInventory" integer,
    "MovementClass" integer NOT NULL,
    "CoveredDays" integer NOT NULL,
    "CostMissing" boolean NOT NULL,
    "Currency" character(3) NOT NULL,
    "RunId" uuid NOT NULL,
    CONSTRAINT "PK_RptInventoryTurnover" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptInventoryTurnover_GiaVon_CoCo" CHECK ("CostMissing" = ("CogsAmount" IS NULL) AND "CostMissing" = ("OpeningValueAmount" IS NULL) AND "CostMissing" = ("ClosingValueAmount" IS NULL)),
    CONSTRAINT "CK_RptInventoryTurnover_MovementClass_HopLe" CHECK ("MovementClass" BETWEEN 0 AND 4),
    CONSTRAINT "CK_RptInventoryTurnover_ThieuGiaVon_KhongVongQuay" CHECK (NOT "CostMissing" OR ("TurnoverRatio" IS NULL AND "DaysOfInventory" IS NULL))
);

CREATE TABLE "RptLaneMarks" (
    "Id" uuid NOT NULL,
    "TenantId" uuid,
    "Projection" smallint NOT NULL,
    "ReadThroughUtc" timestamp with time zone,
    "LastSuccessAtUtc" timestamp with time zone,
    "CreationTime" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_RptLaneMarks" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_RptLaneMarks_Projection_HopLe" CHECK ("Projection" IN (2, 3, 4))
);

ALTER TABLE "RepRunLogs" ADD CONSTRAINT "CK_RepRunLogs_Projection_HopLe" CHECK ("Projection" IN (0, 1, 2, 3, 4));

ALTER TABLE "RepConsistencyChecks" ADD CONSTRAINT "CK_RepConsistencyChecks_MismatchKind_HopLe" CHECK ("MismatchKind" IN (0, 1, 2, 3, 4, 5, 6));

ALTER TABLE "RepConsistencyChecks" ADD CONSTRAINT "CK_RepConsistencyChecks_Projection_HopLe" CHECK ("Projection" IN (0, 1, 2, 3, 4));

CREATE INDEX "IX_OrdStatusHistory_TenantId_CreationTime" ON "OrdStatusHistory" ("TenantId", "CreationTime");

CREATE INDEX "IX_OrdOrders_TenantId_CreationTime" ON "OrdOrders" ("TenantId", "CreationTime");

CREATE INDEX "IX_InvStockLedger_TenantId_CreationTime" ON "InvStockLedger" ("TenantId", "CreationTime");

CREATE INDEX "IX_InvStockLedger_TenantId_OccurredAt" ON "InvStockLedger" ("TenantId", "OccurredAtUtc");

CREATE INDEX "IX_RptChannelDailyPerformance_TenantId_Kenh_Ngay" ON "RptChannelDailyPerformance" ("TenantId", "ChannelCode", "BusinessDate");

CREATE UNIQUE INDEX "UX_RptChannelDailyPerformance_TenantId_Ngay_Kenh_Shop" ON "RptChannelDailyPerformance" ("TenantId", "BusinessDate", "ChannelCode", "ChannelShopId") NULLS NOT DISTINCT;

CREATE INDEX "IX_RptInventoryDailySnapshots_TenantId_Kho_Sku_Ngay" ON "RptInventoryDailySnapshots" ("TenantId", "WarehouseId", "Sku", "BusinessDate");

CREATE UNIQUE INDEX "UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku" ON "RptInventoryDailySnapshots" ("TenantId", "BusinessDate", "WarehouseId", "Sku") NULLS NOT DISTINCT;

CREATE INDEX "IX_RptInventoryTurnover_TenantId_CuoiKy_PhanLoai" ON "RptInventoryTurnover" ("TenantId", "PeriodEnd", "MovementClass");

CREATE UNIQUE INDEX "UX_RptInventoryTurnover_TenantId_Ky_Kho_Sku" ON "RptInventoryTurnover" ("TenantId", "PeriodStart", "PeriodEnd", "WarehouseId", "Sku") NULLS NOT DISTINCT;

CREATE UNIQUE INDEX "UX_RptLaneMarks_TenantId_Projection" ON "RptLaneMarks" ("TenantId", "Projection") NULLS NOT DISTINCT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261229120019_Wp33_BaoCao_TonKho_Kenh', '10.0.11');

COMMIT;


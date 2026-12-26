namespace eCommerce.ShippingHub;

/// <summary>
/// Hằng của module (<c>SHP-001</c> §5.2, <c>SHP-001-arch</c> §4): tiền tố bảng, độ dài cột, tên index/CHECK <b>đích danh</b>
/// (test bất biến M8 liệt kê từng tên; mọi tên ≤ 63 byte). Cột DB và test dùng chung các hằng này — MỘT nơi gõ chuỗi.
/// </summary>
public static class ShippingHubConsts
{
    /// <summary>Tiền tố bảng <c>Shp*</c> (SRS §5.2).</summary>
    public const string DbTablePrefix = "Shp";

    // ── Độ dài cột (SRS §5.2 / shp-002 §5.2) ──
    public const int ProviderCodeMaxLength = 32;
    public const int DisplayNameMaxLength = 256;
    public const int ConfigKeyMaxLength = 64;
    public const int ProviderServiceIdMaxLength = 64;
    public const int ServiceNameMaxLength = 256;
    public const int ProvinceCodeMaxLength = 32;
    public const int OrderNumberMaxLength = 64;
    public const int ChannelCodeMaxLength = 32;
    public const int ClientOrderCodeMaxLength = 64;
    public const int ProviderTrackingCodeMaxLength = 64;
    public const int ProviderStatusCodeMaxLength = 64;
    public const int FailureCodeMaxLength = 64;
    public const int FailureReasonMaxLength = 2048;
    public const int FailureMessageMaxLength = 2000;
    public const int CorrelationIdMaxLength = 64;
    public const int CurrencyCodeLength = 3;
    /// <summary>SHA-256 hex thường (<c>char(64)</c>).</summary>
    public const int PayloadHashLength = 64;

    // ── SHP-002 (shp-002 §5.2 — ShpShipmentEvents / ShpCarrierStatusMappings / ShpDiscrepancies; lát W21-2a) ──
    /// <summary><c>ShpShipmentEvents.ProviderEventId</c> <c>varchar(128)</c> (id hãng / <c>"h:" + hash</c> / <c>reconcile:…</c> / <c>manual:…</c>).</summary>
    public const int ProviderEventIdMaxLength = 128;
    /// <summary><c>ShpShipmentEvents.SourceIp</c> <c>varchar(64)</c>.</summary>
    public const int SourceIpMaxLength = 64;
    /// <summary><c>ShpDiscrepancies.RunId</c> <c>varchar(40)</c> (job <c>yyyyMMddHHmm</c> · <c>man:yyyyMMddHHmm</c> · <c>evt:{eventId}</c>).</summary>
    public const int RunIdMaxLength = 40;
    /// <summary><c>ShpDiscrepancies.ResolutionNote</c> <c>varchar(2048)</c>.</summary>
    public const int ResolutionNoteMaxLength = 2048;
    /// <summary><c>ShpCarrierStatusMappings.Note</c> <c>varchar(512)</c>.</summary>
    public const int StatusMappingNoteMaxLength = 512;
    /// <summary><c>Reason</c> của sửa tay (<c>OverrideStatusAsync</c>, ≤ 500 — <c>SHP-002-arch</c> §5.5); lưu ở audit ABP, không phải cột.</summary>
    public const int OverrideReasonMaxLength = 500;

    // ── SHP-003 (shp-003 §5.2 — ShpCodAdjustments / ShpCodRecords; lát W28-2a) ──
    /// <summary>Lý do đổi/từ chối/đóng tay COD: tối thiểu <c>10</c> ký tự sau khi cắt khoảng trắng (BR-08, <c>D-607</c>) — dùng chung cho Domain (<c>0312</c>) và CHECK DB.</summary>
    public const int ReasonMinLength = 10;
    /// <summary><c>ShpCodAdjustments.Reason</c> <c>varchar(512)</c>.</summary>
    public const int ReasonMaxLength = 512;
    /// <summary><c>RequestKey</c> do client sinh, <c>1</c>–<c>64</c> ký tự (<c>D-120</c>).</summary>
    public const int RequestKeyMaxLength = 64;
    /// <summary>Trần kỹ thuật của mã OTP nhận vào, không phải độ dài OTP của hãng (chưa xác minh — Q2/Q3). Không có cột DB nào tương ứng (BR-04).</summary>
    public const int OtpMaxLength = 32;
    /// <summary><c>ShpCodAdjustments.IdempotencyKey</c> <c>varchar(160)</c> — <c>CodAdjust:{tenantId}:{shipmentId}:{requestKey}</c> (dài nhất 148).</summary>
    public const int IdempotencyKeyMaxLength = 160;
    /// <summary>
    /// Bản sao chuỗi của mã "cùng khoá chống trùng, khác nội dung" bên module Messaging — dùng khi phát lại NGOÀI guard idempotency (dòng yêu cầu đã có, nội dung khác).
    /// ShippingHub không được tham chiếu lớp hằng của Messaging (<c>D-504</c>, <c>D-515</c> (1)); test khoá hai giá trị bằng nhau. Host đã map <c>409</c> theo giá trị chuỗi.
    /// </summary>
    public const string MaXungDotPayloadMessaging = "eCommerce:Messaging:0001";
    /// <summary><c>ShpCodAdjustments.ProviderRequestRef</c> <c>varchar(128)</c> — KHÔNG chứa OTP.</summary>
    public const int ProviderRequestRefMaxLength = 128;
    /// <summary><c>ShpCodRecords.ReconciledByRunId</c> <c>varchar(32)</c>.</summary>
    public const int ReconciledByRunIdMaxLength = 32;

    // ── Snapshot giao hàng (G1, SRS §5.2) — PII, nợ ẩn danh ADDR-004 ──
    public const int RecipientNameMaxLength = 256;
    public const int RecipientPhoneMaxLength = 32;
    public const int DeliveryCodeMaxLength = 32;
    public const int DeliveryNameMaxLength = 256;
    public const int DeliverySoNhaDuongMaxLength = 512;
    public const int DeliveryDiaChiDayDuMaxLength = 1024;

    /// <summary>Số chữ số thập phân của tiền — <c>numeric(18,4)</c> (<c>XC-001</c>).</summary>
    public const int MoneyPrecision = 18;
    public const int MoneyScale = 4;

    /// <summary>Mã hãng seed mặc định (<c>SHP-001-arch</c> §4: <c>IsEnabled = false</c>, <c>AddressModel = TwoLevel</c>).</summary>
    public const string GhnProviderCode = "ghn";

    /// <summary>Mã hãng GHTK — <c>ProviderCode</c> đã biết thứ hai (định nghĩa Setting <c>WebhookIpAllowlist.ghtk</c>, shp-002 §6.3). Chưa có verifier ⇒ <c>0207</c>.</summary>
    public const string GhtkProviderCode = "ghtk";

    /// <summary>
    /// Mã <b>dành riêng</b> cho tenant <c>null</c> (host) — MỘT chỗ, dùng chung cho tên khoá phân tán (<c>ShippingHubLockKeys</c>) và
    /// <c>{tenantCode}</c> trong URL webhook (<c>IWebhookTenantResolver</c>, <c>D-536</c> AQ3: <c>host</c> ⇒ <c>TenantId = NULL</c>;
    /// có tenant thật tên <c>host</c> ⇒ mơ hồ ⇒ fail-closed).
    /// </summary>
    public const string HostTenantKey = "host";

    /// <summary>
    /// <b>Tên index</b> đích danh (<c>SHP-001-arch</c> §4: 8 unique <c>NULLS NOT DISTINCT</c> + 6 thường; 3 index FK do EF tự sinh theo quy ước —
    /// <see cref="FkIndexNames"/>). Mọi tên ≤ 63 ký tự.
    /// </summary>
    public static class IndexNames
    {
        // ── 8 unique NND ──
        public const string UxShipmentClientOrderCode = "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode";
        public const string UxShipmentOrderGeneration = "UX_ShpShipments_TenantId_OrderId_Generation";
        /// <summary>Partial <c>WHERE "ProviderTrackingCode" IS NOT NULL</c>.</summary>
        public const string UxShipmentTrackingCode = "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode";
        public const string UxAttemptShipmentAttemptNo = "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo";
        /// <summary>Partial <c>WHERE "Result" = 0</c> — chỉ MỘT lần <c>Created</c> cho mỗi vận đơn.</summary>
        public const string UxAttemptShipmentCreated = "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created";
        public const string UxRateWindow = "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective";
        public const string UxCarrierProviderCode = "UX_ShpCarriers_TenantId_ProviderCode";
        public const string UxServiceWindow = "UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective";

        // ── 6 index thường ──
        public const string IxShipmentStatusSubmitAttemptCount = "IX_ShpShipments_TenantId_Status_SubmitAttemptCount";
        public const string IxShipmentOrder = "IX_ShpShipments_TenantId_OrderId";
        public const string IxShipmentStatusSlaDue = "IX_ShpShipments_TenantId_Status_SlaDueAtUtc";
        public const string IxAttemptClientOrderCode = "IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode";
        public const string IxShipmentLastReconciled = "IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc";
        /// <summary>Partial <c>WHERE "PendingConfirmStatus" IS NOT NULL</c>.</summary>
        public const string IxShipmentLastReconciledPending = "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending";

        // ── SHP-002 (SHP-002-arch §4, shp-002 §5.2) — hằng khai ở W21-2a; đã cấu hình EF + đưa vào 3 mảng dưới ở lát W21-2b (cùng migration; 3 mảng là "đúng tập index EF đang sinh" — ShippingHubModelTests M8). ──
        /// <summary>UNIQUE NND <c>(TenantId, ProviderCode, ProviderEventId)</c> — khoá chống trùng tầng transport (D3); B1 bắt <c>23505</c> THEO TÊN này.</summary>
        public const string UxShipmentEventProviderEventId = "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId";
        /// <summary>UNIQUE NND <c>(TenantId, ProviderCode, ProviderStatusCode, EffectiveFrom)</c>.</summary>
        public const string UxCarrierStatusMappingWindow = "UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom";
        /// <summary>UNIQUE NND <c>(TenantId, ShipmentId, Kind, RunId)</c> — chống ghi lệch trùng khi chạy lại cùng kỳ (BR-013).</summary>
        public const string UxDiscrepancyRun = "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId";
        /// <summary>UNIQUE NND partial <c>(TenantId, ShipmentId, Kind) WHERE "ResolvedAtUtc" IS NULL</c> — một lệch mở cho mỗi loại.</summary>
        public const string UxDiscrepancyOpen = "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open";

        public const string IxShipmentEventStatusReceived = "IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc";
        /// <summary><c>(TenantId, ProviderTrackingCode, ProviderOccurredAtUtc)</c> — tra sự kiện của một vận đơn (S13).</summary>
        public const string IxShipmentEventTrackingOccurred = "IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt";
        public const string IxShipmentEventPayloadHash = "IX_ShpShipmentEvents_PayloadHash";
        public const string IxDiscrepancyResolvedDetected = "IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc";
        /// <summary>Index cột FK <c>ShipmentId → ShpShipments</c> (<c>Restrict</c>) do EF tự sinh theo quy ước — vào <see cref="FkIndexNames"/> ở W21-2b.</summary>
        public const string IxDiscrepancyShipmentIdFk = "IX_ShpDiscrepancies_ShipmentId";

        // ── SHP-003 (SHP-003-arch §4, shp-003 §5.2 — W28-2a) ──
        /// <summary>UNIQUE NND <c>(TenantId, ShipmentId, AttemptNo)</c> — số thứ tự server cấp không trùng.</summary>
        public const string UxCodAdjustmentAttemptNo = "UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo";
        /// <summary>UNIQUE NND <c>(TenantId, IdempotencyKey)</c> — cùng <c>RequestKey</c> không sinh hai yêu cầu (BR-12).</summary>
        public const string UxCodAdjustmentIdempotencyKey = "UX_ShpCodAdjustments_TenantId_IdempotencyKey";
        /// <summary>UNIQUE NND partial <c>(TenantId, ShipmentId) WHERE "Status" IN (0,1,2,3,6)</c> — tối đa MỘT yêu cầu chưa hấp thụ mỗi vận đơn (BR-22 ⇒ <c>0313</c>).</summary>
        public const string UxCodAdjustmentOpen = "UX_ShpCodAdjustments_TenantId_ShipmentId_Open";
        /// <summary>UNIQUE NND <c>(TenantId, ShipmentId)</c> — một vận đơn một dòng COD.</summary>
        public const string UxCodRecordShipment = "UX_ShpCodRecords_TenantId_ShipmentId";

        public const string IxCodAdjustmentStatusRequested = "IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc";
        public const string IxCodAdjustmentShipmentRequested = "IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc";
        /// <summary>Partial <c>WHERE "Status" = 0 AND "ReconLineId" IS NOT NULL</c> — job quét bù dòng đã khớp chờ vận đơn xác nhận.</summary>
        public const string IxCodRecordPendingMatched = "IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched";
        /// <summary>Partial <c>WHERE "Status" = 7 AND "ConfirmedAtUtc" IS NOT NULL</c> — đường đọc sổ COD theo kỳ của <c>ICodLedgerReader</c> (<c>D-125</c>).</summary>
        public const string IxShipmentConfirmedDelivered = "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered";

        // ── Mốc giao cho báo cáo (shp-002 §5.2 v0.4.20, D-567 — W32-2) ──
        /// <summary>Partial <c>WHERE "Status" = 7</c>: <c>(TenantId, ConfirmedAtUtc, Id)</c> — <c>IDeliveredShipmentReader</c> theo ngày xác nhận, không lọc hãng.</summary>
        public const string IxShipmentDeliveredByConfirmedAt = "IX_ShpShipments_TenantId_ConfirmedAt_Delivered";
        /// <summary>Partial <c>WHERE "Status" = 7 AND "ProviderDeliveredAtUtc" IS NOT NULL</c>: <c>(TenantId, ProviderDeliveredAtUtc)</c> — <c>IDeliveredShipmentReader</c> theo mốc giao.</summary>
        public const string IxShipmentDeliveredByProviderAt = "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered";

        /// <summary>Danh sách 16 unique NND (8 của SHP-001 + 4 của SHP-002 + 4 của SHP-003, đúng thứ tự trên).</summary>
        public static readonly string[] UniqueNullsNotDistinct =
        {
            UxShipmentClientOrderCode, UxShipmentOrderGeneration, UxShipmentTrackingCode,
            UxAttemptShipmentAttemptNo, UxAttemptShipmentCreated,
            UxRateWindow, UxCarrierProviderCode, UxServiceWindow,
            UxShipmentEventProviderEventId, UxCarrierStatusMappingWindow, UxDiscrepancyRun, UxDiscrepancyOpen,
            UxCodAdjustmentAttemptNo, UxCodAdjustmentIdempotencyKey, UxCodAdjustmentOpen, UxCodRecordShipment,
        };

        /// <summary>Danh sách 16 index thường do ta đặt tên (6 của SHP-001 + 4 của SHP-002 + 4 của SHP-003 + 2 mốc giao của W32-2).</summary>
        public static readonly string[] Plain =
        {
            IxShipmentStatusSubmitAttemptCount, IxShipmentOrder, IxShipmentStatusSlaDue,
            IxAttemptClientOrderCode, IxShipmentLastReconciled, IxShipmentLastReconciledPending,
            IxShipmentEventStatusReceived, IxShipmentEventTrackingOccurred, IxShipmentEventPayloadHash, IxDiscrepancyResolvedDetected,
            IxCodAdjustmentStatusRequested, IxCodAdjustmentShipmentRequested, IxCodRecordPendingMatched, IxShipmentConfirmedDelivered,
            IxShipmentDeliveredByConfirmedAt, IxShipmentDeliveredByProviderAt,
        };

        /// <summary>4 index cột FK do EF tự sinh (quy ước <c>IX_{Bảng}_{Cột}</c>; docreview #13).</summary>
        public static readonly string[] FkIndexNames =
        {
            "IX_ShpShippingServices_CarrierId",
            "IX_ShpShippingRates_ShippingServiceId",
            "IX_ShpShipmentCreateAttempts_ShipmentId",
            IxDiscrepancyShipmentIdFk,
        };
    }

    /// <summary>Tên CHECK constraint đích danh (≤ 63 ký tự).</summary>
    public static class CheckNames
    {
        // ShpShipments
        public const string ShipmentGeneration = "CK_ShpShipments_Generation";
        public const string ShipmentCreatedTrackingCode = "CK_ShpShipments_Created_TrackingCode";
        public const string ShipmentTienKhongAm = "CK_ShpShipments_TienKhongAm";
        public const string ShipmentCodCurrency = "CK_ShpShipments_CodCurrency";
        public const string ShipmentShippingFeeCurrency = "CK_ShpShipments_ShippingFeeCurrency";
        public const string ShipmentPhiKhiCoTrangThaiHang = "CK_ShpShipments_PhiKhiCoTrangThaiHang";
        public const string ShipmentBr004 = "CK_ShpShipments_BR004";
        public const string ShipmentClientOrderCode = "CK_ShpShipments_ClientOrderCode";
        public const string ShipmentProviderDeliveredAt = "CK_ShpShipments_ProviderDeliveredAt";

        // ShpShipmentCreateAttempts
        public const string AttemptCreatedTrackingCode = "CK_ShpShipmentCreateAttempts_Created_TrackingCode";
        public const string AttemptNoByResult = "CK_ShpShipmentCreateAttempts_AttemptNo";
        public const string AttemptPayloadHash = "CK_ShpShipmentCreateAttempts_PayloadHash";

        // ShpShipmentEvents (SHP-002, W21-2b)
        public const string ShipmentEventPayloadHash = "CK_ShpShipmentEvents_PayloadHash";

        // ShpDiscrepancies (SHP-002, W21-2d0, D-544 Q4/Q5 + D-545 Q13)
        public const string DiscrepancyActualStatus = "CK_ShpDiscrepancies_ActualStatus";
        public const string DiscrepancyActualCurrency = "CK_ShpDiscrepancies_ActualCurrency";
        public const string DiscrepancyActualAmountCurrency = "CK_ShpDiscrepancies_ActualAmount_Currency";

        // ShpCodAdjustments (SHP-003, W28-2a)
        public const string CodAdjustmentTienKhongAm = "CK_ShpCodAdjustments_TienKhongAm";
        public const string CodAdjustmentCurrency = "CK_ShpCodAdjustments_Currency";
        public const string CodAdjustmentOtpSentAt = "CK_ShpCodAdjustments_OtpSentAt";
        public const string CodAdjustmentOtpRequiresOtp = "CK_ShpCodAdjustments_OtpRequiresOtp";
        public const string CodAdjustmentReason = "CK_ShpCodAdjustments_Reason";
        public const string CodAdjustmentConfirmedAt = "CK_ShpCodAdjustments_ConfirmedAt";

        // ShpCodRecords (SHP-003, W28-2a)
        public const string CodRecordAmountKhongAm = "CK_ShpCodRecords_AmountKhongAm";
        public const string CodRecordCollectedAt = "CK_ShpCodRecords_CollectedAt";
        public const string CodRecordReconPair = "CK_ShpCodRecords_ReconPair";
        public const string CodRecordReconLine = "CK_ShpCodRecords_ReconLine";
    }

    /// <summary>
    /// Tên trigger append-only của <c>ShpShipmentEvents</c> (BR-005, <c>D-541</c> #10, <c>SHP-002-arch</c> §4) — <b>một</b> hàm
    /// <c>shp_shipment_events_append_only()</c> (<c>ERRCODE '23001'</c>), <b>hai</b> trigger (PostgreSQL không cho <c>TRUNCATE … FOR EACH ROW</c> và không cho hai trigger
    /// cùng tên trên một bảng — <c>42710</c>). Tạo bằng SQL thô trong migration W21-2b (ngoài model EF); test schema liệt kê đích danh cả hai (M8).
    /// </summary>
    public static class TriggerNames
    {
        /// <summary><c>BEFORE UPDATE OR DELETE … FOR EACH ROW</c>.</summary>
        public const string ShipmentEventsAppendOnly = "TR_ShpShipmentEvents_AppendOnly";

        /// <summary><c>BEFORE TRUNCATE … FOR EACH STATEMENT</c>.</summary>
        public const string ShipmentEventsNoTruncate = "TR_ShpShipmentEvents_NoTruncate";
    }
}

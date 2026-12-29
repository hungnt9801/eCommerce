using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Kiểm chứng **schema thật** trên PostgreSQL 17 thật — chính những phép thử đã bắt được lỗi trong đợt
/// chạy thật, nay tự động hoá.
///
/// 🔒 Đây là **lưới an toàn chống tái phát**: mọi sửa đổi migration làm mất `NULLS NOT DISTINCT` hoặc
/// làm hỏng ràng buộc `EXCLUDE` sẽ **làm đỏ CI** thay vì âm thầm quay lại lỗi.
///
/// 📌 Mọi câu lệnh dùng **tham số** (`$1`, `$2`…) — không nối chuỗi, không phải escape.
/// </summary>
[Collection("postgres")]
public class PostgreSqlSchemaTests
{
    private readonly PostgreSqlSchemaFixture _fixture;

    public PostgreSqlSchemaTests(PostgreSqlSchemaFixture fixture)
    {
        _fixture = fixture;
    }

    // ── tiện ích ────────────────────────────────────────────────────────────

    private async Task<long> DemAsync(string sql)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<string?> ChuoiAsync(string sql)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        return await cmd.ExecuteScalarAsync() as string;
    }

    /// <summary>Chèn một mức thuế suất. `ma` + `tenantId` là cặp bị ràng buộc unique.</summary>
    private async Task ChenMucThueAsync(Guid id, Guid? tenantId, string ma, decimal rate, string stamp)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "TaxRateSchedules"
                ("Id","TenantId","Code","Name","Rate","Kind","EffectiveFrom",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, $5, 1, date '2026-01-01', '{}', $6, now(), false)
            """);

        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(ma);
        cmd.Parameters.AddWithValue("Mức thuế " + ma);
        cmd.Parameters.AddWithValue(rate);
        cmd.Parameters.AddWithValue(stamp);

        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Chèn một khung hiệu lực phân loại thuế. Ràng buộc EXCLUDE chống chồng khung.</summary>
    private async Task ChenPhanLoaiAsync(
        Guid id, Guid? tenantId, Guid targetId, DateOnly tu, DateOnly? den, string stamp)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "TaxClassifications"
                ("Id","TenantId","TargetType","TargetId","BaseRateCode","ReductionApplicable",
                 "EffectiveFrom","EffectiveTo","Status","Version",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, 0, $3, 'VAT10', true, $4, $5, 1, 1, '{}', $6, now(), false)
            """);

        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(targetId);
        cmd.Parameters.AddWithValue(tu);
        cmd.Parameters.AddWithValue((object?)den ?? DBNull.Value);
        cmd.Parameters.AddWithValue(stamp);

        await cmd.ExecuteNonQueryAsync();
    }

    // ── 1. Migration áp được trên PostgreSQL thật ───────────────────────────

    [Fact]
    public async Task Migration_ap_dung_duoc_va_co_du_bang()
    {
        var soBang = await DemAsync(
            "select count(*) from information_schema.tables where table_schema = 'public'");

        Assert.True(soBang > 40, $"Chỉ có {soBang} bảng — migration có vẻ KHÔNG chạy hết.");
    }

    [Fact]
    public async Task Extension_btree_gist_ton_tai()
    {
        // Bắt buộc cho ràng buộc EXCLUDE trên cột uuid + daterange.
        Assert.Equal(1L, await DemAsync("select count(*) from pg_extension where extname = 'btree_gist'"));
    }

    // ── 2. 🚨 HỒI QUY C4/F1 — unique index PHẢI chặn trùng khi TenantId NULL ─

    [Fact]
    public async Task F1_chan_trung_khi_TenantId_NULL()
    {
        // Đây ĐÚNG là lỗi đã xảy ra khi chạy thật: PostgreSQL coi NULL là DISTINCT
        // ⇒ 2 dòng cùng Code, cùng TenantId = NULL đều lọt vào DB.
        // Sau khi sửa bằng `NULLS NOT DISTINCT`, dòng thứ hai PHẢI bị chặn.
        await ChenMucThueAsync(Guid.NewGuid(), null, "F1-DUP", 0.08m, "f1-a");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenMucThueAsync(Guid.NewGuid(), null, "F1-DUP", 0.10m, "f1-b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task F1_chan_trung_khi_TenantId_CO_gia_tri()
    {
        // Đối chứng: nhánh này vốn LUÔN đúng — giữ lại để bảo đảm bản sửa không làm hỏng nhánh có tenant.
        var tenant = Guid.NewGuid();

        await ChenMucThueAsync(Guid.NewGuid(), tenant, "F1-TENANT", 0.08m, "f1-c");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenMucThueAsync(Guid.NewGuid(), tenant, "F1-TENANT", 0.10m, "f1-d"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);
    }

    [Fact]
    public async Task F1_cho_phep_CUNG_ma_nhung_KHAC_tenant()
    {
        // Bổ sung: NULLS NOT DISTINCT KHÔNG được biến thành "cấm trùng mã toàn cục".
        var ma = "F1-KHAC-TENANT-" + Guid.NewGuid().ToString("N")[..6];

        await ChenMucThueAsync(Guid.NewGuid(), null, ma, 0.08m, "f1-e");
        await ChenMucThueAsync(Guid.NewGuid(), Guid.NewGuid(), ma, 0.08m, "f1-f");

        var soDong = await DemAsync(
            $"select count(*) from \"TaxRateSchedules\" where \"Code\" = '{ma}'");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task F1_du_73_index_deu_dung_NULLS_NOT_DISTINCT()
    {
        // 🔒 BẤT BIẾN (ghi ở XC-004 Q6): mọi unique index trên entity IMultiTenant PHẢI có
        // `NULLS NOT DISTINCT`. Ai tạo migration mới mà quên ⇒ test này đỏ.
        // 📌 40 → 42 (`Inv003_ChannelLimits_Rec001_ReconRuns`) → 43 (`Cat003_ProductSlug_Unique`)
        //    → **46** (16/10/2026, `Cus001_Customers_CustomerGroups`: 3 unique index — nhóm khách,
        //    một-tài-khoản-một-khách, khoá idempotency).
        //    → **49** (18/10/2026, `Addr004_SoDiaChi_Address`: `IX_AddrAddresses_TenantId_ContentHash`
        //      — khoá tự nhiên "một NỘI DUNG ⇒ một bản ghi").
        //    → **51** (18/10/2026, `Addr004_SoDiaChi_Address_Va_LienKet` — **2** index của
        //      `CusAddressLinks`: bất biến *"một mặc định / (khách, loại)"* + chống liên kết trùng.
        //      📌 Đây là **đích cuối** của `ADDR-004`; `S1` dừng ở 49 vì bảng liên kết **chưa** tồn tại).
        //    → **52** (18/10/2026, `S5_PayRefunds_VaRangBuocHoanTien` — `IX_PayRefunds_TenantId_
        //      PaymentTransactionId_RefundRequestId`: chống ghi trùng **một lần hoàn tiền**. 🔑 Khoá là
        //      **số thứ tự lần hoàn** (`RF001`), không phải `Guid` — xem `PaymentRefund` §"vì sao có
        //      `RefundRequestId`"). 📌 `S5` **không** đổi index nào khác; 2 `CHECK` mới của
        //      `PayTransactions` là **ràng buộc TIỀN**, không phải index.
        //    → **53** (18/10/2026, `Sal005_MarketplaceEventLogs` — `IX_SalMktEventLogs_TenantId_Channel_
        //      Order_Ver_Hash_Outcome`: **một sự kiện ⇒ một dòng nhật ký**. 📌 Đây là câu trả lời cho `XC-003` D2
        //      (*"bỏ lock đi, DB có chặn không?"*) ⇒ **CÓ**. ⚠️ Tên index **57 ký tự** (do EF tự sinh là
        //      **94** ⇒ PostgreSQL **cắt** ở 63 ⇒ test đối chiếu đích danh không tìm thấy).
        //    → **54** (24/10/2026, `Sal003_OrderStateMachine_History` — `IX_OrdStatusHistory_TenantId_OrderId_
        //      Axis_VersionAfter`: **mỗi PHIÊN BẢN của một TRỤC chỉ có đúng MỘT dòng lịch sử**. 📌 Đây là hàng rào
        //      cuối cho bất biến *"không có chuyển trạng thái nào thiếu lịch sử"*; mất `NULLS NOT DISTINCT` ⇒
        //      khi `TenantId = NULL` hai dòng cùng `(OrderId, Axis, VersionAfter)` LỌT ⇒ lịch sử có dòng trùng,
        //      và câu hỏi *"ai đổi trạng thái"* trả lời **hai lần** cho một lần đổi.)
        //    → **58** (28/10/2026, `Gd1S12_CostPrice` — `IX_PrcCostPrices_TenantId_Sku_EffectiveFrom`: **một giá
        //      vốn cho một SKU trong một kỳ** (`PRC-001` §5.2/BR-008). Mất `NULLS NOT DISTINCT` ⇒ khi
        //      `TenantId = NULL` (đang chạy 1 tenant) hai dòng cùng `(Sku, EffectiveFrom)` LỌT ⇒ câu hỏi *"giá
        //      vốn của SKU này ngày X là bao nhiêu"* có **hai đáp án** ⇒ lãi gộp **không tất định**, và
        //      📌 **không có lỗi nào** để lần ra. ✅ Bốn index `NULLS NOT DISTINCT` của module Pricing
        //      (`PrcPriceLists`/`PrcPriceListItems`/`PrcChannelPrices`/`PrcPriceCalculationRecords`) nằm trong
        //      migration `Pricing_PriceList_And_ChannelPrice`/`Prc002_PriceCalculationRecords` — **đã đóng ở WP-16**:
        //      nay có tên **đích danh** trong danh sách dưới đây (nợ cũ của `PRC-001` §15.2/§16).
        //    → **64** (29/10/2026, `Xc002_DlqReplay` — **không** thêm unique index; con số giữ nguyên)
        //    → **72** (02/11/2026, `Wp03_Catalog_NhanhModel` — **+8** index của mô hình hàng hóa Nhanh:
        //    → **73** (02/11/2026, `Wp03_Catalog_Backfill_OrderLineProductId` — **+1**: bảng đối chiếu
        //      `CatVariantMaps (TenantId, VariantId)`; một biến thể chỉ được chuyển MỘT lần ⇒ thiếu NND thì
        //      backfill chạy hai lần tạo hai sản phẩm con cho cùng SKU, im lặng).
        //      ĐVT/barcode/ĐVT gốc/IMEI/lô/combo/gói/nhãn; EF không sinh được `NULLS NOT DISTINCT` kèm bộ lọc
        //      ⇒ đã sửa tay trong chính migration 51).
        //    → **74** (02/11/2026, `Wp04_Inventory_Buckets_Mode` — **+1**: `IX_InvStockDocuments_TenantId_IdempotencyKey`
        //      (chống tạo phiếu kho hai lần khi retry — D-29). Thiếu NND thì với `TenantId = NULL` index **mất
        //      tác dụng** ⇒ hai phiếu cùng `IdempotencyKey` LỌT ⇒ **nhập kho hai lần**, im lặng).
        //    → **79** (04/11/2026, `Wp06_Pos_BanLe` — **+5** index của POS, TẤT CẢ đều viết tay `NULLS NOT DISTINCT`:
        //      `IX_PosRetailBills_TenantId_ClientBillId` (chống hoá đơn trùng khi POS offline gửi lại ⇒ khách bị
        //      tính tiền hai lần), `IX_PosRetailBills_TenantId_Number`, `IX_PosRetailReturns_TenantId_Number`,
        //      `IX_PosCashSessions_TenantId_Number`, và `IX_PosCashSessions_TenantId_WarehouseId_DangMo`
        //      (**kèm bộ lọc `Status = 0`** — một quầy một ca mở; hai ca cùng lúc ⇒ két không tách được).
        //      Thiếu NND thì với `TenantId = NULL` cả năm index **mất tác dụng IM LẶNG**).
        //    → **85** (04/11/2026, `Wp07_KhachHang_NhanVien` — **+6** index của `WP-07`, TẤT CẢ viết tay
        //      `NULLS NOT DISTINCT`: `IX_CusLevels_TenantId_Code` · `IX_SetStores_TenantId_Code` ·
        //      `IX_SetDepartments_TenantId_Code` · `IX_SetStaffs_TenantId_Code` ·
        //      `IX_SetStaffs_TenantId_IdentityUserId` (**kèm bộ lọc `IS NOT NULL`** — một tài khoản một nhân
        //      viên) · `IX_SetRoleDataScopes_TenantId_RoleName` (một vai trò một phạm vi dữ liệu).
        //      Thiếu NND thì với `TenantId = NULL` cả sáu index **mất tác dụng IM LẶNG** ⇒ mã cấu hình trùng
        //      LỌT ⇒ hai "cấp VIP" cùng mã, hai nhân viên cùng tài khoản, hai phạm vi cho một vai trò).
        //    → **93** (04/11/2026, `Wp08_BaoCao_Reporting` — **+8** index của read-model báo cáo, TẤT CẢ viết tay
        //      `NULLS NOT DISTINCT`: `IX_RptFactSalesLines_TenantId_Nguon_DongNguon` (**grain** = một dòng chứng
        //      từ ⇒ một dòng sự kiện), `IX_RptAggDailySales_TenantId_Ngay_Nguon`, `IX_RptFactInventorySnapshots_
        //      TenantId_Ngay_Kho_Sku`, `IX_RptWatermarks_TenantId_Nguon`, và 4 chiều `RptDim*`.
        //      🔑 Thiếu NND thì với `TenantId = NULL` (đang chạy 1 tenant) index MẤT TÁC DỤNG IM LẶNG ⇒ chạy lại
        //      job tổng hợp (hoặc hai lượt chồng nhau) ghi **hai dòng cho một dòng chứng từ** ⇒ **doanh thu nhân
        //      đôi** — đúng ca DoD `WP-08` (*"job chạy lại 2 lần không nhân đôi dữ liệu"*) sinh ra để chặn.
        //    → **94** (26/11/2026, `Wp18_DiaChi` — **+1** index: `UX_AddrCarrierSyncRunUnmappedCodes_Tenant_
        //      SyncRun_Code` của `ADDR-002` (migration `Add_Addr002_CarrierSyncRuns`). Khoá *(tenant, lượt, mã
        //      hãng)* chống ghi trùng **một mã chưa ánh xạ** trong **một lượt** đồng bộ. Thiếu NND thì khi
        //      `TenantId = NULL` (đang chạy 1 tenant) index mất tác dụng ⇒ cùng một mã lạ xuất hiện HAI dòng
        //      ⇒ màn vận hành nhân đôi danh sách "cần người ánh xạ" và đếm `SoCanNguoiAnhXa` lệch. 📌 Hai
        //      index còn lại của 2 bảng lô (`AddrCatalogSyncRuns`/`AddrCarrierSyncRuns`) **không** unique ⇒
        //      **không** làm tăng con số này.
        //    → **101** (26/11/2026, `Wp22_Notification_Template_Queue` — **+7** unique index của `NOT-001`,
        //      TẤT CẢ viết tay `NULLS NOT DISTINCT`: `IX_NotificationTemplates_Tenant_Code_Channel_Locale`,
        //      `IX_NotificationTemplateVersions_Tenant_Template_Version`, `IX_NotificationTemplateVersions_Tenant_Template_Hash`,
        //      `IX_NotificationBatches_Tenant_IdempotencyKey`, `IX_NotificationBatches_Tenant_Code`,
        //      `IX_NotificationQueueItems_Tenant_IdempotencyKey` (hàng rào chống gửi trùng ở DB — mất NND thì
        //      `TenantId = NULL` bị nhân bản IM LẶNG ⇒ gửi hai lần), và
        //      `IX_NotificationQueueItems_Tenant_Recipient_Fingerprint_Bucket` (partial, khử trùng cửa sổ).
        //    → **114** (27/11/2026, `Add_Promotion_Module` — **+9** index `NULLS NOT DISTINCT` của **7** bảng
        //      `Pro*` (`PRO-002`, `W24-4`): `ProPromotions`/`ProVoucherCodes` (mã duy nhất trong tenant),
        //      `ProPromotionConditions` (thứ tự node + **một gốc** theo `PromotionId`), `ProPromotionRedemptions`
        //      (khoá idempotency + **4** index chống trùng theo đơn/khách — `D-151`/`D-157`). 📌 Tất cả viết tay
        //      **SQL thô** trong migration vì EF **không** sinh được `NULLS NOT DISTINCT` kèm bộ lọc).
        //    → **116** (28/11/2026, `W17-2` migration `Added_Pricing_CostEngine` — **+2** index của động cơ
        //      giá vốn, viết tay `NULLS NOT DISTINCT` vì EF không sinh được:
        //      `IX_PrcCostEngineRuns_TenantId_RunKey` (*một lượt chạy cho một `RunKey`* — mất NND thì khi
        //      `TenantId = NULL` hai lượt cùng khoảng chạy CHỒNG ⇒ giá vốn bị tính hai lần, không lỗi nào) và
        //      `IX_PrcCostPrices_TenantId_IdempotencyKey` (partial — *một khoá ghi thủ công ⇒ một dòng*; mất
        //      NND thì retry tạo dòng giá vốn thứ hai ⇒ lãi gộp có hai nguồn cho cùng một kỳ).
        //    → **121** (11/12/2026, `W19-2` migration `Add_Addr003_ChuanHoaDiaChi` — **+5** unique của chuẩn hoá
        //      địa chỉ, viết tay `NULLS NOT DISTINCT`: sổ cái (khoá idempotency), lô ánh xạ (partial `Applied`),
        //      dòng ánh xạ trong lô, dòng ánh xạ hiệu lực (partial `IsActive`), chuỗi tự do theo dòng sổ).
        //    → **126** (12/12/2026, `W31-2a-2` migration `Added_Loyalty_Points` — **+5** unique `NULLS NOT DISTINCT` của
        //      `LOY-001`: `UX_LoyAccounts_TenantId_CustomerId` (một tài khoản/khách), `UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType`
        //      (chống ghi điểm trùng — BR-008 lớp 2), 3 index `LoyRedemptions` (khoá idempotency, một lô tiêu/đơn, một lô tiêu/hoá đơn POS).
        //      Mất NND thì `TenantId = NULL` (host) ⇒ cộng điểm hai lần cho một đơn IM LẶNG. 2 unique còn lại
        //      (`LoyConsumptions`, `LoyCreditLots`) KHÔNG NND — kiểm đích danh ở `PostgreSqlLoyaltySchemaTests`.)
        //    → **127** (12/12/2026, `W31-4` vòng sửa REV, `D-503` Q2, migration `Added_LoyAdjustmentRequests_Ticket_Unique` — **+1** unique `NULLS NOT DISTINCT`
        //      `UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId` (chống trùng ticket điều chỉnh KHÔNG HẠN thời gian; chỉ `TenantId` có thể NULL ⇒ mất NND thì
        //      host điều chỉnh điểm hai lần cho một phiếu IM LẶNG).
        //    → **135** (13/12/2026, `W20-2c` / `SHP-001`, migration `Added_ShippingHub_CarriersAndShipments` — **+8** unique `NULLS NOT DISTINCT`
        //      của 5 bảng `Shp*` (EF sinh được NND bằng annotation `Npgsql:NullsDistinct = false`, kể cả bản partial): `ShpShipments` ×3
        //      (`UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode` — *một mã tham chiếu gửi hãng ⇒ một vận đơn*; `..._OrderId_Generation`;
        //      `..._ProviderCode_ProviderTrackingCode` partial `WHERE ProviderTrackingCode IS NOT NULL`), `ShpShipmentCreateAttempts` ×2
        //      (`..._ShipmentId_AttemptNo`; `..._ShipmentId_Result_Created` partial `WHERE Result = 0` — *chỉ MỘT lần `Created` cho mỗi vận đơn*),
        //      `ShpShippingRates` (khung giá; `ToProvinceCode` NULL = mọi tỉnh), `ShpCarriers`, `ShpShippingServices`.
        //      Mất NND thì `TenantId = NULL` (host/1 tenant) ⇒ hai vận đơn cho một đơn / một mã hãng IM LẶNG ⇒ giao hai lần.
        //      Danh sách đích danh 8 + 6 + 3: `PostgreSqlShippingHubSchemaTests` (+ `ShippingHubIndexMetadataTests` ở project unit).
        //    → **139** (14/12/2026, `W21-2b` / `SHP-002`, migration `Added_ShippingHub_ShipmentEventsAndDiscrepancies` — **+4** unique `NULLS NOT DISTINCT`
        //      của 3 bảng mới (EF sinh bằng annotation): `ShpShipmentEvents` (`UX_..._ProviderCode_ProviderEventId` — *một sự kiện hãng ⇒ một dòng sổ*; mất NND thì
        //      `TenantId = NULL` ⇒ webhook gửi lại ghi dòng thứ hai và áp trạng thái hai lần IM LẶNG), `ShpCarrierStatusMappings` (một mã thô một khung hiệu lực;
        //      `TenantId NULL` = dòng dùng chung của hãng), `ShpDiscrepancies` ×2 (`..._Kind_RunId` — chạy lại cùng kỳ không ghi lệch trùng; `..._Kind_Open` partial
        //      `WHERE ResolvedAtUtc IS NULL` — *một lệch MỞ cho mỗi (vận đơn, loại)*, BR-013: mất NND thì job ghi trùng lệch và phát ETO lặp).
        //      Danh sách đích danh 12 + 10 + 4 + 2 trigger: `PostgreSqlShippingHubSchemaTests`.
        //    → **143** (22/12/2026, `W28-2a` / `SHP-003`, migration `Added_ShippingHub_Cod` — **+4** unique `NULLS NOT DISTINCT` (EF sinh bằng annotation): `ShpCodAdjustments` ×3
        //      (`..._ShipmentId_AttemptNo`; `..._IdempotencyKey`; `..._ShipmentId_Open` partial — *tối đa MỘT yêu cầu đổi COD chưa hấp thụ mỗi vận đơn*, BR-22: mất NND thì
        //      `TenantId = NULL` ⇒ hai yêu cầu cùng số cũ cộng dồn sai phải thu IM LẶNG), `ShpCodRecords` (`..._TenantId_ShipmentId` — một vận đơn một dòng COD).
        //    → **147** (24/12/2026, `W30-2a` / `SAL-006`, migration `Added_Sales_ReturnRefunds` — **+4** unique `NULLS NOT DISTINCT` của `OrdRefunds`:
        //      `..._ReturnId_AttemptNo`, `..._IdempotencyKey`, `..._ProviderCode_ProviderRefundId` (partial), `..._ReturnId_Open` (partial — *tối đa MỘT lần
        //      hoàn đang chạy/chưa rõ mỗi phiếu*: mất NND thì `TenantId = NULL` ⇒ hoàn tiền hai lần IM LẶNG).
        //    → **151** (29/12/2026, `W33-2` lát 2, migration `Wp33_BaoCao_TonKho_Kenh` — **+4** unique `NULLS NOT DISTINCT` (EF sinh bằng
        //      annotation) của `REP-003`: tồn cuối ngày, vòng quay, hiệu suất kênh, mốc làn. `TenantId` trống ở host nên mất NND
        //      thì chạy lại một ô ghi trùng dòng IM LẶNG.
        Assert.Equal(151L, await DemAsync(
            "select count(*) from pg_indexes where schemaname = 'public' and indexdef like '%NULLS NOT DISTINCT%'"));

        // Kiểm tra ĐÍCH DANH để thông báo lỗi có ý nghĩa (tên index dài có thể bị PostgreSQL cắt ⇒ so theo tiền tố).
        string[] phaiCo =
        [
            "IX_TaxRateSchedules_TenantId_Code",
            "IX_TaxClassifications_TenantId_TargetType_TargetId_EffectiveFr",
            "IX_CatProducts_TenantId_Code",
            "IX_CatBrands_TenantId_Code",
            "IX_CatBrands_TenantId_Slug",
            "IX_RecPayLines_TenantId_Run_GiaoDich",
            "IX_CatProductVariants_TenantId_Sku",
            "IX_InvItems_TenantId_WarehouseId_Sku",
            "IX_OrdOrders_TenantId_ChannelCode_ExternalOrderId",
            "IX_OrdOrders_TenantId_Number",
            "IX_PayTransactions_TenantId_ProviderCode_IdempotencyKey",
            "IX_PayTransactions_TenantId_ProviderCode_MerchantReference",
            // 🆕 `S5` — chống ghi trùng MỘT lần hoàn tiền (`PayRefunds`). 📌 Thêm vào danh sách ĐÍCH DANH, không
            // chỉ tăng tổng: nếu ai đó thêm index khác mà làm **mất** `NULLS NOT DISTINCT` của index này thì
            // tổng số **không đổi** ⇒ chỉ có danh sách này bắt được (đúng lý do danh sách tồn tại).
            "IX_PayRefunds_TenantId_PaymentTransactionId_RefundRequestId",
            "IX_ChnChannelShops_TenantId_ChannelCode_ExternalShopId",
            "IX_ChnChannelListings_TenantId_ChannelShopId_ProductVariantId",
            // XC-002 — hàng rào CUỐI chống trùng ở biên vào (13/10/2026).
            "IX_MsgIdempotencyRecords_TenantId_Scope_KeyValue",
            // ADDR-001 — khoá danh mục ĐVHC là (PHIÊN BẢN, CẤP, MÃ), không phải mã trần (13/10/2026).
            "IX_AddrAdministrativeUnits_TenantId_SchemaVersion_Level_Code",
            // ⚠️ BỔ SUNG 14/10/2026 — 4 index sau ĐÃ CÓ trong DB nhưng THIẾU trong danh sách đích danh.
            // 🚨 Vì sao đây là lỗ hổng thật: test khẳng định TỔNG SỐ, nên nếu ai đó THÊM một index mới
            //    và ĐỒNG THỜI làm hỏng một index khác thì tổng số KHÔNG ĐỔI ⇒ test vẫn xanh trong khi
            //    một index đã mất `NULLS NOT DISTINCT`. Danh sách đích danh là thứ duy nhất chặn được ca đó.
            "IX_AddrCarrierMappings_TenantId_CarrierCode_CarrierAddressCode",
            "IX_EInvInvoices_TenantId_KyHieuMauSo_SoHoaDon",
            "IX_SigCertificates_TenantId_SoSerial",
            "IX_SigSigningRequests_TenantId_MaTaiLieu",
            // EINV-003 — một bản thay thế/điều chỉnh chỉ gắn với MỘT hoá đơn gốc (14/10/2026).
            "IX_EInvInvoices_TenantId_HoaDonBiThayTheId",
            "IX_EInvInvoices_TenantId_HoaDonBiDieuChinhId",
            // 🚨 SAL-005 — nhật ký nhận đơn sàn (15/10/2026). Đây là hàng rào chống **tạo 2 đơn cho 1 đơn
            //    thật**; mất `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL` index mất tác dụng IM LẶNG.
            //    ⚠️ Tên đặt TƯỜNG MINH trong DbContext vì tên EF tự sinh dài 67 ký tự > 63 ⇒ bị PostgreSQL CẮT.
            "IX_SalMktIntakes_TenantId_ChannelCode_ExternalOrderId",
            // 🚨 `SAL-005` **D7** (18/10/2026) — **NHẬT KÝ SỰ KIỆN**: *một SỰ KIỆN ⇒ một dòng*.
            //    Mất `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL` (đang chạy 1 tenant) index MẤT TÁC DỤNG
            //    ⇒ cùng một sự kiện ghi được **hai dòng** ⇒ mọi con số vận hành đọc từ bảng này
            //    (*"sàn gửi lại bao nhiêu lần", "có dual-path không", "bao nhiêu xung đột"*) đều **SAI**
            //    — và ⚠️ **không có lỗi nào** để lần ra. 📌 Bảng càng chỉ tăng thì sai số càng lớn dần.
            "IX_SalMktEventLogs_TenantId_Channel_Order_Ver_Hash_Outcome",
            // 🚨 SAL-003 (24/10/2026) — **NHẬT KÝ TRẠNG THÁI ĐƠN HÀNG**: *mỗi phiên bản của một TRỤC
            //    chỉ có ĐÚNG MỘT dòng lịch sử*. Mất `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL` (đang chạy
            //    1 tenant) hàng rào cuối mất tác dụng ⇒ tầng ứng dụng sai (race) sẽ ghi **hai** lịch sử cho
            //    một lần đổi ⇒ câu hỏi *"ai đổi trạng thái, lúc nào"* trả lời **hai lần** — và không có lỗi nào.
            "IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter",
            // 🚨 CAT-002 — mã danh mục duy nhất trong tenant (15/10/2026). EF sinh index này **KHÔNG** kèm
            //    `NULLS NOT DISTINCT` ⇒ đã sửa tay ngay trong migration `Cat002_CategoryTree`.
            //    Mất nó ⇒ khi `TenantId = NULL` (tình trạng hiện nay) hai danh mục cùng `Code` LỌT VÀO DB **im lặng**.
            "IX_CatCategories_TenantId_Code",
            // 🚨 INV-003 — hạn mức phân bổ RIÊNG TỪNG KÊNH (16/10/2026). Đây là ca NẶNG NHẤT của lỗi C4/F1:
            //    `WarehouseId` là cột **NULLABLE** mà `null` mang **NGHĨA** (*"hạn mức CẢ KÊNH"*). Thiếu
            //    `NULLS NOT DISTINCT` ⇒ khai HAI dòng *"hạn mức cả kênh"* cho cùng kênh LỌT ⇒ **hai hạn mức
            //    cho một kênh** và hành vi phụ thuộc thứ tự đọc (không tất định, không lỗi nào nổi lên).
            "IX_InvChannelLimits_TenantId_ChannelCode_WarehouseId",
            // 🚨 REC-001 — chống ghi trùng cặp `(kho, SKU)` trong MỘT lượt đối soát (16/10/2026).
            //    Job retry / hai luồng cùng ghi mà index mất tác dụng ⇒ lịch sử có dòng trùng ⇒ câu hỏi
            //    *"lệch này xuất hiện bao nhiêu lần"* đếm SAI (số liệu để người quyết định).
            "IX_ReconRunMismatches_TenantId_Run_Kho_Sku",
            // 🚨 CAT-003 — **slug là khoá định danh CÔNG KHAI trên URL** (16/10/2026). Mất
            //    `NULLS NOT DISTINCT` ⇒ hai sản phẩm cùng slug (tenant `NULL`) LỌT ⇒ **hai sản phẩm tranh một
            //    URL**: một trong hai **không bao giờ** truy cập được và máy tìm kiếm **đánh chỉ mục sai sản phẩm**
            //    — im lặng hoàn toàn. ⚠️ Index có **bộ lọc** `Slug IS NOT NULL` ⇒ EF **không** sinh được
            //    `NULLS NOT DISTINCT` kèm bộ lọc ⇒ đã sửa tay trong migration `Cat003_ProductSlug_Unique`.
            "IX_CatProducts_TenantId_Slug",
            // 🚨 CUS-001 — **3 bất biến của hồ sơ khách** (16/10/2026):
            //   • `IX_CusGroups_TenantId_Code`: mã nhóm khách là **đầu vào của bảng giá** (`PRC-001` Q5) —
            //     thiếu mệnh đề ⇒ **HAI nhóm `VIP`** ⇒ giá bán **không xác định**, không lỗi nào;
            //   • `IX_CusCustomers_TenantId_IdentityUserId`: 🔑 **một tài khoản ⇒ tối đa MỘT khách** (`ADR-07`) —
            //     thiếu mệnh đề ⇒ *"khách này là ai"* có hai câu trả lời, lịch sử mua/điểm **phân mảnh**;
            //   • `IX_CusCustomers_TenantId_IdempotencyKey`: chống **tạo hai khách cho một lần gọi** khi retry
            //     (`ADR-05`) — thiếu mệnh đề ⇒ webhook gửi lại tạo khách thứ hai.
            "IX_CusGroups_TenantId_Code",
            "IX_CusCustomers_TenantId_IdentityUserId",
            "IX_CusCustomers_TenantId_IdempotencyKey",
            // 🚨 ADDR-004 (18/10/2026) — **KHOÁ TỰ NHIÊN của địa chỉ**: một NỘI DUNG ⇒ một bản ghi.
            //    Đây là bất biến mà **tầng ứng dụng không đủ sức giữ**: hai request đồng thời cùng một
            //    địa chỉ ⇒ cả hai INSERT đều "thấy chưa có" ⇒ hai bản ghi. Mất `NULLS NOT DISTINCT`
            //    thì khi `TenantId = NULL` (tình trạng hiện nay — chạy 1 tenant) index MẤT TÁC DỤNG
            //    hoàn toàn ⇒ trùng địa chỉ **im lặng**, và báo cáo "giao bao nhiêu điểm" đếm SAI.
            "IX_AddrAddresses_TenantId_ContentHash",
            // 🚨 ADDR-004 phần B (18/10/2026) — **SỔ ĐỊA CHỈ CỦA KHÁCH**: hai bất biến mà tầng ứng dụng
            //    không đủ sức giữ khi `TenantId = NULL`.
            //   • `…_AddressType_MacDinh`: **tối đa MỘT mặc định cho mỗi (khách, loại)**. Mất mệnh đề ⇒
            //     hai mặc định cùng loại LỌT ⇒ đơn giao tới địa chỉ nào là **KHÔNG XÁC ĐỊNH**, và không
            //     lỗi nào nổi lên. ⚠️ Đây là **partial unique** (bộ lọc `IsDefault AND NOT IsDeleted`) —
            //     EF không sinh được `NULLS NOT DISTINCT` kèm bộ lọc ⇒ SQL thô trong migration.
            //   • `…_AddressId_AddressType`: chống **liên kết trùng** (hai luồng cùng thêm một địa chỉ).
            //     Mất mệnh đề ⇒ sổ địa chỉ có hai dòng cho cùng một địa chỉ ⇒ UI hiện trùng, `TC-10` hỏng.
            "IX_CusAddressLinks_TenantId_CustomerId_AddressType_MacDinh",
            "IX_CusAddressLinks_TenantId_CustomerId_AddressId_AddressType",
            // 🚨 `S12` (28/10/2026) — **GIÁ VỐN** (`PRC-001` §5.2 · BR-013): *một SKU một giá vốn trong một kỳ*.
            //    Mất `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL` hai dòng cùng `(Sku, EffectiveFrom)` LỌT ⇒
            //    lãi gộp tính bằng con số **không tất định** (thứ tự đọc quyết định kết quả) và **không lỗi nào**.
            //    📌 Thêm vào danh sách ĐÍCH DANH chứ không chỉ tăng tổng: ai đó thêm index khác mà làm hỏng index
            //    này thì **tổng không đổi** ⇒ chỉ danh sách này bắt được.
            "IX_PrcCostPrices_TenantId_Sku_EffectiveFrom",
            // 🆕 `S13` — **ngân sách tồn theo kênh**. Mất `NULLS NOT DISTINCT` ⇒ hai ngân sách cho CÙNG
            // `(kho, SKU, kênh)` lọt ⇒ ATP không tất định; và khoá idempotency của sổ cái mất tác dụng ⇒
            // gọi lại một biên vào **nhân đôi ngân sách**.
            "IX_InvStockAllotments_TenantId_Kho_Sku_Kenh",
            "IX_InvStockAllotmentLedgers_TenantId_IdempotencyKey",
            // 🆕 `S14` — **phiếu trả hàng**: mã phiếu + khoá idempotency + một dòng đơn một lần + một lịch sử/phiên bản.
            // 📌 Thiếu `NULLS NOT DISTINCT` ⇒ `TenantId = NULL` làm cả bốn index vô hiệu ⇒ **trả hàng hai lần**
            // (hoàn tiền/kho gấp đôi) mà không lỗi nào.
            "IX_OrdReturns_TenantId_ReturnNumber",
            "IX_OrdReturns_TenantId_IdempotencyKey",
            "IX_OrdReturnLines_TenantId_ReturnId_OrderLineId",
            "IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter",
            // `W30-2a` — chứng từ hoàn tiền của phiếu trả.
            "IX_OrdRefunds_TenantId_ReturnId_AttemptNo",
            "IX_OrdRefunds_TenantId_IdempotencyKey",
            "IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId",
            "IX_OrdRefunds_TenantId_ReturnId_Open",
            // ✅ ĐÃ ĐÓNG Ở WP-16 (`PRC-002` `-arch` §6.4): BỐN index `NULLS NOT DISTINCT` của module Pricing
            // (`PrcPriceLists`, `PrcPriceListItems`, `PrcChannelPrices`, `PrcPriceCalculationRecords`) trước đây
            // chỉ được đếm qua **TỔNG**; nay có tên **đích danh** ở cuối danh sách ⇒ nếu một cái mất mệnh đề mà
            // một cái khác thêm vào thì tổng không đổi nhưng danh sách đích danh vẫn bắt được (nợ `PRC-001` §16).
            // 🆕 WP-03 (02/11/2026) — **8 index của mô hình hàng hóa Nhanh** (`03 §3.1`, D-07):
            //   • `..._TenantId_Barcode`: barcode duy nhất toàn tenant ⇒ quét mã ở POS không bán **sai món**;
            //   • `..._ProductId_Name`: một ĐVT một dòng giá (không có hai giá cho "thùng");
            //   • `..._MotDonViGoc`: **đúng MỘT ĐVT gốc** (quy đổi tồn kho chỉ một hệ số);
            //   • `..._TenantId_Serial`: IMEI duy nhất ⇒ một máy không bán **hai lần**;
            //   • `..._ProductId_Code`: mã lô duy nhất trong (tenant, sản phẩm) ⇒ trừ tồn đúng lô;
            //   • `..._Combo_Component` / `..._Package_Component`: một thành phần khai một lần ⇒ không xuất tồn gấp đôi;
            //   • `..._ProductId_Name`: nhãn không trùng ⇒ bộ lọc đếm đúng.
            // ⚠️ Thiếu `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL` (đang chạy 1 tenant) TẤT CẢ đều mất tác dụng
            // IM LẶNG — và đây đúng là loại lỗi mà danh sách đích danh này sinh ra để chặn.
            "IX_CatProdUnits_TenantId_Barcode",
            "IX_CatProdUnits_TenantId_ProductId_Name",
            "IX_CatProdUnits_MotDonViGoc",
            "IX_CatProdImeis_TenantId_Serial",
            "IX_CatProdBatches_TenantId_ProductId_Code",
            "IX_CatComboComponents_TenantId_Combo_Component",
            "IX_CatPackageComponents_TenantId_Package_Component",
            "IX_CatProductTags_TenantId_ProductId_Name",
            "IX_CatVariantMaps_TenantId_VariantId",
            // 🚨 WP-04 (02/11/2026) — **CHỐNG TẠO PHIẾU KHO HAI LẦN KHI RETRY** (`IdempotencyKey` do client sinh,
            //    ví dụ `ClientBillId` của POS — D-04/D-29). Mất `NULLS NOT DISTINCT` ⇒ khi `TenantId = NULL`
            //    (đang chạy 1 tenant) index MẤT TÁC DỤNG ⇒ hai phiếu cùng khoá LỌT ⇒ **nhập kho hai lần**
            //    (tồn tăng gấp đôi) mà không có lỗi nào. ⚠️ Index có **bộ lọc** `IdempotencyKey IS NOT NULL`
            //    ⇒ EF không sinh được `NULLS NOT DISTINCT` kèm bộ lọc ⇒ đã viết SQL thô trong migration 53.
            "IX_InvStockDocuments_TenantId_IdempotencyKey",
            // 🆕 `WP-06` (04/11/2026) — **NĂM index của POS**, cả năm đều do migration `Wp06_Pos_BanLe` viết tay:
            //   • `ClientBillId`: POS **offline gửi lại** ⇒ thiếu NND là khách bị tính tiền HAI LẦN;
            //   • `Number` (hoá đơn / phiếu trả / ca): hai chứng từ cùng số ⇒ đối chiếu két sai;
            //   • `..._DangMo` (**có bộ lọc** `Status = 0`): một quầy một ca mở ⇒ hai ca cùng lúc là
            //     `ExpectedCash` của cả hai đều sai và không ai chịu trách nhiệm được.
            "IX_PosRetailBills_TenantId_ClientBillId",
            "IX_PosRetailBills_TenantId_Number",
            "IX_PosRetailReturns_TenantId_Number",
            "IX_PosCashSessions_TenantId_Number",
            "IX_PosCashSessions_TenantId_WarehouseId_DangMo",
            // 🆕 `WP-07` (04/11/2026) — **SÁU index của khách/cấu hình tổ chức**, đều viết tay trong migration
            // `Wp07_KhachHang_NhanVien`:
            //   • `CusLevels.Code` · `SetStores.Code` · `SetDepartments.Code` · `SetStaffs.Code`: mã danh mục
            //     duy nhất ⇒ thiếu NND là hai "cấp VIP" / hai cửa hàng cùng mã LỌT (báo cáo gộp nhầm);
            //   • `SetStaffs.IdentityUserId` (**có bộ lọc** `IS NOT NULL`): một tài khoản một nhân viên ⇒
            //     thiếu là *"đơn của tôi"* có **hai** nghĩa ⇒ phạm vi dữ liệu lọc SAI mà không lỗi nào;
            //   • `SetRoleDataScopes.RoleName`: một vai trò một phạm vi ⇒ hai dòng mâu thuẫn thì phép gộp
            //     phải "đoán" — và người vận hành thấy cấu hình khác với phạm vi đang áp.
            "IX_CusLevels_TenantId_Code",
            "IX_SetStores_TenantId_Code",
            "IX_SetDepartments_TenantId_Code",
            "IX_SetStaffs_TenantId_Code",
            "IX_SetStaffs_TenantId_IdentityUserId",
            "IX_SetRoleDataScopes_TenantId_RoleName",
            // 🆕 `WP-08` (04/11/2026) — **TÁM index của read-model báo cáo**; mất NND ở bất kỳ index nào thì:
            //   • `FactSalesLines (Nguon, DongNguon)`: hai dòng sự kiện cho MỘT dòng chứng từ ⇒ **doanh thu nhân đôi**;
            //   • `AggDailySales (Ngay, Nguon)`: hai dòng tổng hợp cho một ngày ⇒ biểu đồ nhân đôi;
            //   • `FactInventorySnapshots (Ngay, Kho, Sku)`: hai ảnh tồn cho một cặp ⇒ tồn kho báo gấp đôi;
            //   • `Watermarks (Nguon)`: hai mốc ⇒ job chạy lại từ đầu mỗi lượt (hoặc không bao giờ tiến);
            //   • 4 chiều `RptDim*`: dòng chiều trùng ⇒ phép gộp theo SKU/kho/nhân viên đếm sai.
            "IX_RptFactSalesLines_TenantId_Nguon_DongNguon",
            "IX_RptAggDailySales_TenantId_Ngay_Nguon",
            "IX_RptFactInventorySnapshots_TenantId_Ngay_Kho_Sku",
            "IX_RptWatermarks_TenantId_Nguon",
            "IX_RptDimDates_TenantId_Ngay",
            "IX_RptDimProducts_TenantId_Sku",
            "IX_RptDimStores_TenantId_Kho",
            "IX_RptDimStaffs_TenantId_NhanVien",
            // 🆕 WP-16 (`PRC-002` `-arch` §6.4) — **BỐN index `NULLS NOT DISTINCT` của Pricing** nay được kiểm
            // ĐÍCH DANH (trước chỉ đếm tổng). Mất mệnh đề ở đây (khi `TenantId = NULL` — đang chạy 1 tenant) thì:
            //   • `PrcPriceLists (Code, EffectiveFrom)`: hai bảng giá cùng mã cùng ngày hiệu lực LỌT ⇒ chọn giá
            //     không tất định;
            //   • `PrcPriceListItems (PriceListId, Sku)`: một SKU hai dòng giá trong một bảng ⇒ bán sai giá;
            //   • `PrcChannelPrices (Kenh, Shop, Sku, MinQty)`: hai giá kênh/shop/bậc cho một SKU ⇒ giá không xác định;
            //   • `PrcPriceCalculationRecords (IdempotencyKey)`: gọi lại một lần tính giá **ghi hai sổ** ⇒ đối soát lệch.
            "IX_PrcPriceLists_TenantId_Code_EffectiveFrom",
            "IX_PrcPriceListItems_TenantId_PriceListId_Sku",
            "IX_PrcChannelPrices_TenantId_Kenh_Shop_Sku_MinQty",
            "IX_PrcPriceCalculationRecords_TenantId_IdempotencyKey",
            // 🆕 `WP-18` (`ADDR-002`, `D-234`) — **mã chưa ánh xạ** của một lượt đồng bộ: *một mã hãng ⇒ một dòng
            // trong một lượt*. Mất `NULLS NOT DISTINCT` thì khi `TenantId = NULL` (đang chạy 1 tenant) index mất
            // tác dụng ⇒ cùng một mã lạ ghi HAI dòng ⇒ danh sách "cần người ánh xạ" (`MauCanNguoiAnhXa`) và số đếm
            // `SoCanNguoiAnhXa` trong dòng lô SAI. ⚠️ Đây là **unique index** đặt tên tường minh `UX_` (không phải
            // `IX_`) vì viết bằng SQL thô trong migration `Add_Addr002_CarrierSyncRuns` (EF không sinh NND kèm tên).
            "UX_AddrCarrierSyncRunUnmappedCodes_Tenant_SyncRun_Code",
            // 🆕 `WP-22` (`NOT-001`, `W22-2`) — **7 unique index** của module Notification (§5.6 ARCH). Đây là
            // **hàng rào thật** chống gửi trùng (BR-002/BR-013) và khử trùng cửa sổ (ADR-12). Mất
            // `NULLS NOT DISTINCT` thì khi `TenantId = NULL` (đang chạy 1 tenant) index MẤT TÁC DỤNG IM LẶNG
            // ⇒ hai mục cùng khoá idempotency ⇒ khách nhận HAI tin (tốn tiền thật, mất uy tín).
            "IX_NotificationTemplates_Tenant_Code_Channel_Locale",
            "IX_NotificationTemplateVersions_Tenant_Template_Version",
            "IX_NotificationTemplateVersions_Tenant_Template_Hash",
            "IX_NotificationBatches_Tenant_IdempotencyKey",
            "IX_NotificationBatches_Tenant_Code",
            "IX_NotificationQueueItems_Tenant_IdempotencyKey",
            "IX_NotificationQueueItems_Tenant_Recipient_Fingerprint_Bucket",
                    // 🆕 `WP-26` — 4 index NND của vận hành GĐ3.
            "IX_RepRunLogs_TenantId_KhoaIdempotency",
            "UX_RepRunLogs_TenantId_Job_Projection_DangChay",
            "UX_RepConsistencyChecks_DangMo",
            "IX_RepPeriodCloses_TenantId_KhoaIdempotency",
            // 🆕 `PRO-002` (`W24-4`) — **9 index `NULLS NOT DISTINCT` của 7 bảng `Pro*`** (migration
            // `Add_Promotion_Module`, tất cả viết tay SQL thô). Mất NND thì khi `TenantId = NULL` (đang chạy
            // 1 tenant) các hàng rào chống trùng mất tác dụng IM LẶNG:
            //   • `ProPromotions (Code)` / `ProVoucherCodes (Code)`: hai khuyến mãi/mã cùng mã ⇒ chọn nhầm;
            //   • `ProPromotionConditions (SortOrder)` + **một gốc** (`ParentId IS NULL`): duyệt cây không
            //     tất định / hai gốc ⇒ `SaveTreeAsync`/`ApproveAsync` sai;
            //   • `ProPromotionRedemptions`: khoá idempotency + 4 partial (một đơn một voucher, một tự động/đơn,
            //     trần lượt theo khách, chống dùng cùng mã hai lần) ⇒ **cộng dồn `UsedCount` im lặng**
            //     (`TC-33`, `TC-43`).
            "IX_ProPromotions_TenantId_Code",
            "IX_ProVoucherCodes_TenantId_Code",
            "IX_ProPromotionConditions_Tenant_Promotion_Parent_Sort",
            "IX_ProPromotionConditions_MotGoc",
            "IX_ProPromotionRedemptions_TenantId_IdempotencyKey",
            "IX_ProPromRedemptions_Tenant_Prom_Order_Voucher",
            "IX_ProPromRedemptions_Tenant_Prom_Cust_Seq",
            "IX_ProPromotionRedemptions_TenantId_OrderId_Voucher",
            "IX_ProPromotionRedemptions_TenantId_PromotionId_OrderId_TuDong",
            // 🆕 `W17-2` (28/11/2026, migration `Added_Pricing_CostEngine`) — **2 index của động cơ giá vốn**
            // (`PRC-001` §5.6, `D-324` ②), viết tay SQL thô:
            //   • `PrcCostEngineRuns (RunKey)`: *một lượt chạy cho một `(tenant, RunKey)`* — mất NND ⇒ khi
            //     `TenantId = NULL` (đang chạy 1 tenant) hai lượt cùng khoảng/trigger LỌT ⇒ động cơ tính CHỒNG,
            //     `PrcCostPrices` bị ghi đua và run log không còn là hàng rào idempotency (`K06-08`);
            //   • `PrcCostPrices (IdempotencyKey)` (partial `IS NOT NULL`): *một khoá đường ghi thủ công ⇒ một
            //     dòng* — mất NND ⇒ retry tạo HAI dòng giá vốn cho cùng kỳ ⇒ lãi gộp có hai nguồn, không lỗi nào.
            "IX_PrcCostEngineRuns_TenantId_RunKey",
            "IX_PrcCostPrices_TenantId_IdempotencyKey",
            // 🆕 `W19-2` (`ADDR-003`, TC-17) — **5 unique** của chuẩn hoá địa chỉ. Mất `NULLS NOT DISTINCT` ⇒ khi
            // `TenantId = NULL` thì một khoá ghi hai dòng sổ, một file áp hai lô, một đơn vị cũ có hai đích hiệu lực.
            "UX_AddrNormLedger_Tenant_IdempotencyKey",
            "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied",
            "UX_AddrUnitMappings_Tenant_Import_FromTo",
            "UX_AddrUnitMappings_Tenant_FromTo_Active",
            "UX_AddrNormInputTexts_Tenant_Ledger",
            // 🆕 `W20-2c` (`SHP-001`, M8) — **8 unique NND** của `Shp*`. Danh sách đích danh (tổng không đổi nếu một index mất NND
            // trong khi index khác được thêm) — kiểm sâu hơn (partial predicate, 6 index thường, 3 index FK) ở `PostgreSqlShippingHubSchemaTests`.
            "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode",
            "UX_ShpShipments_TenantId_OrderId_Generation",
            "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode",
            "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo",
            "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created",
            "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective",
            "UX_ShpCarriers_TenantId_ProviderCode",
            "UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective",
            // 🆕 `W21-2b` (`SHP-002`) — **4 unique NND** của 3 bảng mới. Đích danh: tổng không đổi nếu một index mất NND trong khi index khác được thêm.
            "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId",
            "UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom",
            "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId",
            "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open",
            // `REP-003` (`W33-2` lát 2) — khoá nghiệp vụ của bốn bảng mới.
            "UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku",
            "UX_RptInventoryTurnover_TenantId_Ky_Kho_Sku",
            "UX_RptChannelDailyPerformance_TenantId_Ngay_Kenh_Shop",
            "UX_RptLaneMarks_TenantId_Projection",
        ];

        foreach (var ten in phaiCo)
        {
            var co = await DemAsync(
                $"select count(*) from pg_indexes where schemaname = 'public' and indexname like '{ten}%' and indexdef like '%NULLS NOT DISTINCT%'");

            Assert.True(co == 1L, $"Index '{ten}' KHÔNG có NULLS NOT DISTINCT ⇒ lỗi C4/F1 đã quay lại.");
        }
    }

    // ── 2b. XC-002 — chống trùng ở BIÊN VÀO (hàng rào cuối) ────────────────

    // ══════════════════════════════════════════════════════════════════════════════════════════
    // ADDR-004 — KHOÁ TỰ NHIÊN của `Address`: một NỘI DUNG ⇒ một bản ghi (`ADR-04`)
    // ══════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Chèn một địa chỉ **THÔ** (`TrangThai = 0`). 📌 Trạng thái này buộc mã ĐVHC `NULL` và
    /// `NormalizedAtUtc` `NULL` — đó chính là điều kiện của `CK_AddrAddresses_ThoKhongCoMa`.
    /// </summary>
    private async Task ChenDiaChiAsync(Guid? tenantId, string contentHash, bool isDeleted, string stamp)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "AddrAddresses"
                ("Id","TenantId","TrangThai","NguonTao","SchemaVersion","TinhCode","HuyenCode","XaCode",
                 "SoNhaDuong","DiaChiDayDu","ContentHash","NormalizedAtUtc",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, 0, 2, 2, null, null, null,
                    '12 Le Loi', $3, $4, null,
                    '{}', $5, now(), $6)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue($"12 Lê Lợi, Phường X, Tỉnh Y [{stamp}]");
        cmd.Parameters.AddWithValue(contentHash);
        cmd.Parameters.AddWithValue(stamp);
        cmd.Parameters.AddWithValue(isDeleted);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task ADDR004_chan_trung_hai_dia_chi_cung_noi_dung_khi_TenantId_NULL()
    {
        // 🚨 ADR-04 — "một NỘI DUNG ⇒ một bản ghi". Đây là bất biến **tầng ứng dụng KHÔNG giữ được**:
        // hai request đồng thời cùng một địa chỉ đều "thấy chưa có" ⇒ hai INSERT. Thiếu
        // `NULLS NOT DISTINCT` thì khi `TenantId = NULL` (đang chạy 1 tenant) index MẤT TÁC DỤNG ⇒
        // trùng lặp IM LẶNG, và báo cáo "giao tới bao nhiêu điểm" đếm SAI.
        var hash = DiaChiHashThu.Bam("12 Le Loi - chan-trung");

        await ChenDiaChiAsync(null, hash, isDeleted: false, "addr-a");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDiaChiAsync(null, hash, isDeleted: false, "addr-b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task ADDR004_cung_noi_dung_nhung_KHAC_tenant_thi_duoc_phep()
    {
        // 🔒 Chiều NGƯỢC LẠI: khử trùng lặp **không** được vượt ranh giới tenant — hai tenant có thể
        // cùng một địa chỉ vật lý, và gộp chúng lại là RÒ RỈ dữ liệu giữa tenant.
        var hash = DiaChiHashThu.Bam("12 Le Loi - khac-tenant");

        await ChenDiaChiAsync(Guid.NewGuid(), hash, isDeleted: false, "addr-c");
        await ChenDiaChiAsync(Guid.NewGuid(), hash, isDeleted: false, "addr-d");

        var soDong = await DemAsync(
            $"select count(*) from \"AddrAddresses\" where \"ContentHash\" = '{hash}'");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task ADDR004_ban_ghi_DA_XOA_MEM_khong_chiem_khoa_tu_nhien()
    {
        // 🔒 Vì index có bộ lọc `WHERE NOT "IsDeleted"`: địa chỉ đã xoá mềm KHÔNG được chiếm khoá —
        // nếu không, "tạo lại cùng nội dung" (ca HỢP LỆ: ADR-11 giữ dòng cũ để không phá vết lịch sử)
        // sẽ bị chặn bởi một dòng mà người dùng không còn nhìn thấy. Đây là ca dễ hỏng IM LẶNG nhất.
        var hash = DiaChiHashThu.Bam("12 Le Loi - xoa-mem");

        await ChenDiaChiAsync(null, hash, isDeleted: true, "addr-e");
        await ChenDiaChiAsync(null, hash, isDeleted: false, "addr-f");

        var soDong = await DemAsync(
            $"select count(*) from \"AddrAddresses\" where \"ContentHash\" = '{hash}'");

        Assert.Equal(2L, soDong);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════
    // ADDR-004 PHẦN B — SỔ ĐỊA CHỈ: bất biến *"tối đa MỘT mặc định / (khách, loại)"* (`ADR-06`)
    // ══════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Chèn một **liên kết sổ địa chỉ**. 📌 `AddressId` là tham chiếu MỀM ⇒ **không** cần dòng `AddrAddresses`
    /// tương ứng (đó chính là điều được kiểm: không có FK thì DB vẫn phải giữ được bất biến của sổ).
    /// </summary>
    private async Task ChenLienKetAsync(
        Guid? tenantId,
        Guid customerId,
        Guid addressId,
        int addressType,
        bool isDefault,
        bool isDeleted,
        string stamp)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "CusAddressLinks"
                ("Id","TenantId","CustomerId","AddressId","AddressType","Label","IsDefault","LastUsedAtUtc",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, $5, $6, $7, null,
                    '{}', $8, now(), $9)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(customerId);
        cmd.Parameters.AddWithValue(addressId);
        cmd.Parameters.AddWithValue(addressType);
        cmd.Parameters.AddWithValue($"Nha [{stamp}]");
        cmd.Parameters.AddWithValue(isDefault);
        cmd.Parameters.AddWithValue(stamp);
        cmd.Parameters.AddWithValue(isDeleted);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task ADDR004B_chan_HAI_mac_dinh_cung_loai_khi_TenantId_NULL()
    {
        // 🚨 BẤT BIẾN 3 của `ADDR-004` (§8.1). Đây là bất biến **tầng ứng dụng KHÔNG giữ được** khi hai luồng
        // cùng đặt mặc định: cả hai đều thấy "chưa có mặc định" ⇒ cả hai UPDATE. Thiếu `NULLS NOT DISTINCT`
        // thì khi `TenantId = NULL` (đang chạy 1 tenant) index MẤT TÁC DỤNG ⇒ **hai mặc định cùng loại**,
        // và đơn hàng giao tới địa chỉ nào là **KHÔNG XÁC ĐỊNH** — không lỗi nào nổi lên.
        var khachId = Guid.NewGuid();

        await ChenLienKetAsync(null, khachId, Guid.NewGuid(), addressType: 0, isDefault: true, isDeleted: false, "md-a");

        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChenLienKetAsync(
            null, khachId, Guid.NewGuid(), addressType: 0, isDefault: true, isDeleted: false, "md-b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task ADDR004B_CHO_PHEP_mot_mac_dinh_cho_MOI_LOAI()
    {
        // 🔒 Chiều NGƯỢC LẠI — bất biến tính **theo từng loại** (`BR-ADDR-004-006`): một khách **được** có
        // đồng thời 1 mặc định giao hàng + 1 mặc định hoá đơn. Nếu index không có `AddressType` trong khoá
        // thì ca HỢP LỆ này sẽ bị chặn — và người dùng nhận lỗi ở một thao tác đúng.
        var khachId = Guid.NewGuid();

        await ChenLienKetAsync(null, khachId, Guid.NewGuid(), addressType: 0, isDefault: true, isDeleted: false, "loai-a");
        await ChenLienKetAsync(null, khachId, Guid.NewGuid(), addressType: 1, isDefault: true, isDeleted: false, "loai-b");

        var soDong = await DemAsync(
            $"select count(*) from \"CusAddressLinks\" where \"CustomerId\" = '{khachId}' and \"IsDefault\"");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task ADDR004B_mac_dinh_DA_XOA_MEM_khong_chieM_cho()
    {
        // 🔒 Index có bộ lọc `WHERE "IsDefault" AND NOT "IsDeleted"`: mục đã gỡ KHÔNG được chiếm chỗ của
        // mặc định mới — nếu không, khách gỡ mặc định rồi đặt mặc định khác sẽ bị chặn bởi **một dòng
        // mà họ không còn nhìn thấy** (lỗi cực khó truy).
        var khachId = Guid.NewGuid();

        await ChenLienKetAsync(null, khachId, Guid.NewGuid(), addressType: 0, isDefault: true, isDeleted: true, "go-a");
        await ChenLienKetAsync(null, khachId, Guid.NewGuid(), addressType: 0, isDefault: true, isDeleted: false, "go-b");

        var soDong = await DemAsync(
            $"select count(*) from \"CusAddressLinks\" where \"CustomerId\" = '{khachId}' and \"IsDefault\" and not \"IsDeleted\"");

        Assert.Equal(1L, soDong);
    }

    [Fact]
    public async Task ADDR004B_chan_LIEN_KET_TRUNG_khi_TenantId_NULL()
    {
        // 🚨 `TC-10` — hai luồng cùng thêm MỘT địa chỉ vào sổ của cùng khách. Thiếu index này thì sổ có hai
        // dòng cho cùng địa chỉ ⇒ UI hiện trùng và `DatMacDinh` trở nên **không tất định**.
        var khachId = Guid.NewGuid();
        var diaChiId = Guid.NewGuid();

        await ChenLienKetAsync(null, khachId, diaChiId, addressType: 0, isDefault: false, isDeleted: false, "trung-a");

        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChenLienKetAsync(
            null, khachId, diaChiId, addressType: 0, isDefault: false, isDeleted: false, "trung-b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task ADDR004B_lien_ket_DA_XOA_MEM_thi_them_LAI_duoc()
    {
        // 🔒 APPEND-ONLY + dùng lại: gỡ một mục rồi **thêm lại cùng địa chỉ** là thao tác HỢP LỆ
        // (`ADDR-004` §12: *"dùng lại ⇒ liên kết mới (được phép)"*). Bộ lọc `NOT "IsDeleted"` là thứ cho phép
        // điều đó; thiếu nó ⇒ đường "gỡ rồi thêm lại" **hỏng vĩnh viễn** và không ai hiểu vì sao.
        var khachId = Guid.NewGuid();
        var diaChiId = Guid.NewGuid();

        await ChenLienKetAsync(null, khachId, diaChiId, addressType: 0, isDefault: false, isDeleted: true, "lai-a");
        await ChenLienKetAsync(null, khachId, diaChiId, addressType: 0, isDefault: false, isDeleted: false, "lai-b");

        var soDong = await DemAsync(
            $"select count(*) from \"CusAddressLinks\" where \"CustomerId\" = '{khachId}' and \"AddressId\" = '{diaChiId}'");

        Assert.Equal(2L, soDong);
    }

    /// <summary>Chèn một bản ghi idempotency. Cặp (TenantId, Scope, KeyValue) là ràng buộc unique.</summary>
    private async Task ChenIdempotencyAsync(Guid? tenantId, string scope, string keyValue, string stamp)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "MsgIdempotencyRecords"
                ("Id","TenantId","Scope","KeyValue","PayloadHash","PayloadHashVersion","State","Attempts",
                 "ExpiresAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, 'hash-abc', 1, 0, 1,
                    now() + interval '7 days', '{}', $5, now(), false)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(scope);
        cmd.Parameters.AddWithValue(keyValue);
        cmd.Parameters.AddWithValue(stamp);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task XC002_chan_trung_hai_ban_ghi_cung_khoa_khi_TenantId_NULL()
    {
        // 🚨 Nếu index thiếu `NULLS NOT DISTINCT` thì dòng thứ hai LỌT ⇒ webhook gửi lại sẽ được
        // xử lý hai lần (trừ kho hai lần). Đây là hàng rào CUỐI khi Redis/khoá phân tán hỏng.
        await ChenIdempotencyAsync(null, "vnpay:ipn", "GD-DUP", "idem-a");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenIdempotencyAsync(null, "vnpay:ipn", "GD-DUP", "idem-b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task XC002_cung_gia_tri_nhung_KHAC_scope_thi_duoc_phep()
    {
        // "12345" của Shopee KHÁC "12345" của VNPay — gộp lại sẽ là lỗi im lặng.
        await ChenIdempotencyAsync(null, "shopee:order", "12345", "idem-c");
        await ChenIdempotencyAsync(null, "vnpay:ipn", "12345", "idem-d");

        var soDong = await DemAsync(
            "select count(*) from \"MsgIdempotencyRecords\" where \"KeyValue\" = '12345'");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task XC002_chan_trung_khi_TenantId_CO_gia_tri()
    {
        var tenant = Guid.NewGuid();

        await ChenIdempotencyAsync(tenant, "ghtk:webhook", "VD-1", "idem-e");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenIdempotencyAsync(tenant, "ghtk:webhook", "VD-1", "idem-f"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);
    }

    [Fact]
    public async Task XC002_CHECK_constraint_Attempts_phai_lon_hon_0()
    {
        // Hàng rào DB cho bất biến "đã nhận thì phải có ít nhất 1 lần thử".
        var ex = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await using var cmd = _fixture.DataSource.CreateCommand("""
                insert into "MsgIdempotencyRecords"
                    ("Id","TenantId","Scope","KeyValue","PayloadHash","PayloadHashVersion","State","Attempts",
                     "ExpiresAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
                values (gen_random_uuid(), null, 'x:y', 'k', 'h', 1, 0, 0,
                        now(), '{}', 's', now(), false)
                """);
            await cmd.ExecuteNonQueryAsync();
        });

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);   // 23514
    }

    // ── 2c. ADDR-001 — danh mục ĐVHC: khoá là (PHIÊN BẢN, CẤP, MÃ) ──────────

    /// <summary>Chèn một đơn vị hành chính. Khoá unique là (TenantId, SchemaVersion, Level, Code).</summary>
    private async Task ChenDonViAsync(Guid? tenantId, int schemaVersion, int level, string code, string name, string? parent = null)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "AddrAdministrativeUnits"
                ("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, $5, $6, $7, true, '{}', 's', now(), false)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(schemaVersion);
        cmd.Parameters.AddWithValue(level);
        cmd.Parameters.AddWithValue(code);
        cmd.Parameters.AddWithValue(name);
        cmd.Parameters.AddWithValue((object?)parent ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task ADDR001_chan_trung_don_vi_cung_phien_ban_cap_ma_khi_TenantId_NULL()
    {
        await ChenDonViAsync(null, 2, 1, "01", "Thành phố Hà Nội");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDonViAsync(null, 2, 1, "01", "Hà Nội (bản trùng)"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task ADDR001_CHO_PHEP_cung_ma_nhung_KHAC_phien_ban_schema()
    {
        // 🚩 ĐÂY LÀ ĐIỂM CỐT LÕI CỦA ADDR-001: mã `00004` là "Phường Ba Đình" ở v2 nhưng
        // "Phường Trúc Bạch" ở v1. Hai bản ghi này **PHẢI cùng tồn tại** — nếu ràng buộc chỉ dựa trên
        // mã trần thì một trong hai bị chặn (hoặc ghi đè) ⇒ **sai đơn vị**.
        await ChenDonViAsync(null, 2, 2, "00004", "Phường Ba Đình", parent: "01");
        await ChenDonViAsync(null, 1, 2, "00004", "Phường Trúc Bạch", parent: "001");

        var soDong = await DemAsync(
            "select count(*) from \"AddrAdministrativeUnits\" where \"Code\" = '00004'");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task ADDR001_CHECK_chan_phien_ban_schema_khong_ho_tro()
    {
        // Hàng rào DB: chỉ có 2 phiên bản schema được hỗ trợ (1 = 3 cấp, 2 = 2 cấp).
        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDonViAsync(null, 3, 1, "01", "Phiên bản lạ"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);   // 23514
    }

    // ── 2d. EINV-001 — SỐ HOÁ ĐƠN không được trùng ──────────────────────────

    private async Task ChenHoaDonAsync(Guid? tenantId, string kyHieu, string so, int status, string? xmlDaKy)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "EInvInvoices"
                ("Id","TenantId","KyHieuMauSo","SoHoaDon","NgayLap","Status","TaxAuthorityStatus","XmlDaKy",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, now(), $5, 0, $6, '{}', 's', now(), false)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(kyHieu);
        cmd.Parameters.AddWithValue(so);
        cmd.Parameters.AddWithValue(status);
        cmd.Parameters.AddWithValue((object?)xmlDaKy ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task EINV001_chan_trung_SO_HOA_DON_trong_cung_ky_hieu_khi_TenantId_NULL()
    {
        // 🚨 Neu index thieu NULLS NOT DISTINCT thi hai hoa don CUNG SO lot vao DB
        // => vi pham quy dinh ve so hoa don (phai duy nhat va tang lien tuc).
        // ⚠️ Ký hiệu SINH RIÊNG cho test này: các test dùng chung một container PostgreSQL nên
        // dữ liệu của test khác có thể đụng vào (đây chính là lỗi đã gặp khi chạy lần đầu).
        var kyHieu = "DUP" + Guid.NewGuid().ToString("N")[..6];

        await ChenHoaDonAsync(null, kyHieu, "00000001", 1, "<xml/>");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenHoaDonAsync(null, kyHieu, "00000001", 1, "<xml/>"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task EINV001_CHO_PHEP_cung_so_nhung_KHAC_ky_hieu_mau_so()
    {
        // So hoa don lien tuc THEO TUNG ky hieu mau so => hai ky hieu khac nhau co the cung so.
        var ma = Guid.NewGuid().ToString("N")[..6];
        var kyHieuA = "KH" + ma + "A";
        var kyHieuB = "KH" + ma + "B";

        await ChenHoaDonAsync(null, kyHieuA, "00000001", 1, "<xml/>");
        await ChenHoaDonAsync(null, kyHieuB, "00000001", 1, "<xml/>");

        var soDong = await DemAsync(
            $"select count(*) from \"EInvInvoices\" where \"SoHoaDon\" = '00000001' and \"KyHieuMauSo\" in ('{kyHieuA}', '{kyHieuB}')");

        Assert.Equal(2L, soDong);
    }

    [Fact]
    public async Task EINV001_CHECK_chan_phat_hanh_hoa_don_CHUA_KY()
    {
        // 🚨 Hang rao DB cho bat bien PHAP LY: khong the phat hanh hoa don chua ky.
        // Status 2 = DaPhatHanh nhung XmlDaKy = null => CHECK phai chan.
        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenHoaDonAsync(null, "1C26TAA", "00000099", 2, null));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);   // 23514
    }

    [Fact]
    public async Task EINV001_CHECK_cho_phep_trang_thai_NHAP_khong_co_XML()
    {
        // Doi chung: Nhap (0) thi KHONG can XML da ky.
        await ChenHoaDonAsync(null, "1C26TAA", "00000098", 0, null);

        var soDong = await DemAsync("select count(*) from \"EInvInvoices\" where \"SoHoaDon\" = '00000098'");

        Assert.Equal(1L, soDong);
    }
    // ── 3. Ràng buộc EXCLUDE — chống chồng khung hiệu lực ──────────────────

    [Fact]
    public async Task Rang_buoc_EXCLUDE_ton_tai_voi_daterange_va_toan_tu_chong_nhau()
    {
        var dinhNghia = await ChuoiAsync(
            "select pg_get_constraintdef(oid) from pg_constraint where conname = 'EX_TaxClassifications_ChongChongKhung'");

        Assert.NotNull(dinhNghia);
        Assert.Contains("EXCLUDE USING gist", dinhNghia);
        Assert.Contains("daterange", dinhNghia);
        Assert.Contains("&&", dinhNghia);          // toán tử CHỒNG NHAU
        Assert.Contains("COALESCE", dinhNghia);    // TenantId NULL vẫn phải chống chồng
    }

    [Fact]
    public async Task EXCLUDE_chan_khung_thoi_gian_chong_nhau()
    {
        var targetId = Guid.NewGuid();

        await ChenPhanLoaiAsync(Guid.NewGuid(), null, targetId,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), "ex-a");

        // Khung CHỒNG NHAU ⇒ phải bị chặn (23P01 exclusion_violation)
        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenPhanLoaiAsync(Guid.NewGuid(), null, targetId,
                new DateOnly(2026, 6, 1), new DateOnly(2026, 12, 31), "ex-b"));

        Assert.Equal(PostgresErrorCodes.ExclusionViolation, ex.SqlState);   // 23P01
    }

    [Fact]
    public async Task EXCLUDE_cho_phep_khung_thoi_gian_KHONG_chong_nhau()
    {
        var targetId = Guid.NewGuid();

        await ChenPhanLoaiAsync(Guid.NewGuid(), null, targetId,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), "ex-c");

        // Khung LIỀN KỀ, không chồng ⇒ phải ĐƯỢC NHẬN
        await ChenPhanLoaiAsync(Guid.NewGuid(), null, targetId,
            new DateOnly(2026, 7, 1), new DateOnly(2026, 12, 31), "ex-d");

        var soDong = await DemAsync(
            $"select count(*) from \"TaxClassifications\" where \"TargetId\" = '{targetId}'");

        Assert.Equal(2L, soDong);
    }

    // ── 2c. 🚨 CAT-001 F7 — xoá cứng `Product` KHÔNG được Cascade xoá biến thể ─────────────

    private async Task ChenSanPhamAsync(Guid id, string code)
    {
        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"CatProducts\" " +
            "(\"Id\",\"TenantId\",\"Code\",\"Name\",\"Status\",\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @code, 'SP test', 0, '{}', 'stamp', now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("code", code);
        await command.ExecuteNonQueryAsync();
    }

    private async Task ChenBienTheAsync(Guid id, Guid productId, string sku)
    {
        // ⚠️ Cột lấy từ **DB THẬT** (`information_schema.columns`), không đoán: `CatProductVariants` là
        // `FullAuditedEntity<Guid>` ⇒ **KHÔNG** có `ExtraProperties` và **KHÔNG** có `ConcurrencyStamp`
        // (khác `CatProducts` là aggregate root). Đã gặp lỗi 42703 khi viết test này vì đoán sai.
        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"CatProductVariants\" " +
            "(\"Id\",\"TenantId\",\"ProductId\",\"Sku\",\"Price\",\"IsActive\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @productId, @sku, 100000.0000, true, now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("productId", productId);
        command.Parameters.AddWithValue("sku", sku);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CAT001_F7_xoa_cung_san_pham_bi_CHAN_khi_con_bien_the()
    {
        // 🚨 VÌ SAO TEST NÀY: trước đây FK là `ON DELETE CASCADE` ⇒ xoá cứng một `Product` **XOÁ MỌI
        // BIẾN THỂ** của nó. Biến thể là thứ được **lịch sử bán** (`OrdOrderLines.ProductVariantId`) và
        // **listing sàn** (`ChannelListings.ProductVariantId`) tham chiếu ⇒ xoá cascade **phá lịch sử**
        // và để lại **tham chiếu treo**, KHÔNG có lỗi nào. Nay DB phải **CHẶN** (RESTRICT).
        var productId = Guid.NewGuid();
        var ma = "CAT001-F7-" + Guid.NewGuid().ToString("N")[..6];

        await ChenSanPhamAsync(productId, ma);
        await ChenBienTheAsync(Guid.NewGuid(), productId, "SKU-F7-" + Guid.NewGuid().ToString("N")[..6]);

        var ex = await Assert.ThrowsAsync<PostgresException>(() => XoaCungSanPhamAsync(productId));

        // 23503 = foreign_key_violation
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);

        // Và biến thể PHẢI còn nguyên (không bị xoá theo).
        var conLai = await DemAsync(
            $"select count(*) from \"CatProductVariants\" where \"ProductId\" = '{productId}'");
        Assert.Equal(1L, conLai);
    }

    [Fact]
    public async Task CAT001_F7_rang_buoc_FK_phai_la_RESTRICT_chu_khong_CASCADE()
    {
        // 🚨 Khẳng định **CẤU HÌNH** chứ không chỉ hành vi: nếu ai đó đổi lại thành `Cascade` mà dữ liệu
        // test chưa có biến thể, test hành vi ở trên vẫn có thể xanh ⇒ đây là **hàng rào bổ sung**.
        // `pg_constraint.confdeltype`: 'r' = RESTRICT · 'c' = CASCADE · 'a' = NO ACTION.
        // ⚠️ Ép `::text` là BẮT BUỘC: cột này có kiểu `"char"` của PostgreSQL và Npgsql trả về `char`
        // ⇒ `ExecuteScalarAsync() as string` cho ra **null** (đã gặp thật khi viết test này).
        var kieu = await ChuoiAsync(
            "select confdeltype::text from pg_constraint where conname = 'FK_CatProductVariants_CatProducts_ProductId'");

        Assert.Equal("r", kieu);
    }

    private async Task XoaCungSanPhamAsync(Guid id)
    {
        await using var command = _fixture.DataSource.CreateCommand(
            "delete from \"CatProducts\" where \"Id\" = @id");
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CAT001_xoa_MEM_san_pham_van_DUOC_va_giu_bien_the()
    {
        // Đối chứng: đường HỢP LỆ là xoá MỀM (`IsDeleted = true`) — biến thể vẫn còn ⇒ lịch sử tra được.
        var productId = Guid.NewGuid();

        await ChenSanPhamAsync(productId, "CAT001-MEM-" + Guid.NewGuid().ToString("N")[..6]);
        await ChenBienTheAsync(Guid.NewGuid(), productId, "SKU-MEM-" + Guid.NewGuid().ToString("N")[..6]);

        await using (var command = _fixture.DataSource.CreateCommand(
            "update \"CatProducts\" set \"IsDeleted\" = true, \"DeletionTime\" = now() where \"Id\" = @id"))
        {
            command.Parameters.AddWithValue("id", productId);
            await command.ExecuteNonQueryAsync();
        }

        var bienTheConLai = await DemAsync(
            $"select count(*) from \"CatProductVariants\" where \"ProductId\" = '{productId}'");

        Assert.Equal(1L, bienTheConLai);
    }

    // ── 2d. 🚨 CAT-002 — hàng rào DB của CÂY DANH MỤC ────────────────────────────────────────

    private async Task ChenDanhMucAsync(Guid id, Guid? parentId, string code, string? path = null, int level = 0)
    {
        // Cột lấy từ DB THẬT (`information_schema.columns`) + migration `Cat002_CategoryTree`.
        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"CatCategories\" " +
            "(\"Id\",\"TenantId\",\"ParentId\",\"Code\",\"Name\",\"Path\",\"Level\",\"SortOrder\",\"IsActive\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @parentId, @code, 'Danh muc test', @path, @level, 0, true, '{}', 'stamp', now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("parentId", (object?)parentId ?? DBNull.Value);
        command.Parameters.AddWithValue("code", code);
        command.Parameters.AddWithValue("path", path ?? $"/{id}/");
        command.Parameters.AddWithValue("level", level);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CAT002_chan_trung_Code_khi_TenantId_NULL()
    {
        // 🚨 EF sinh `CREATE UNIQUE INDEX` **KHÔNG** kèm `NULLS NOT DISTINCT`; migration đã sửa TAY.
        // Nếu bước sửa tay bị mất thì test này ĐỎ — vì `TenantId = NULL` là ca THẬT (hệ thống 1 tenant).
        var ma = "CAT002-DUP-" + Guid.NewGuid().ToString("N")[..6];

        await ChenDanhMucAsync(Guid.NewGuid(), null, ma);

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDanhMucAsync(Guid.NewGuid(), null, ma));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task CAT002_CHECK_chan_Path_sai_dinh_dang()
    {
        // `CHECK ("Path" LIKE '/%/')` — §8.1 #2 phần ĐỊNH DẠNG (phần ngữ nghĩa phải do test domain lo).
        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDanhMucAsync(Guid.NewGuid(), null, "CAT002-PATH-" + Guid.NewGuid().ToString("N")[..6], "khong-co-gach"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);    // 23514
    }

    [Fact]
    public async Task CAT002_CHECK_chan_Level_vuot_do_sau()
    {
        // `CHECK ("Level" >= 0 AND "Level" <= 5)` — §8.1 #3.
        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenDanhMucAsync(Guid.NewGuid(), null, "CAT002-SAU-" + Guid.NewGuid().ToString("N")[..6], null, 6));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);    // 23514
    }

    [Fact]
    public async Task CAT002_FK_RESTRICT_chan_xoa_cung_nut_cha_con_con()
    {
        // 🚨 `CAT-002` D9: `Cascade` sẽ **xoá mất cả cây con** khi xoá một nút; `Restrict` buộc đi đường
        // **xoá mềm** + guard. Nếu ai đổi lại thành `Cascade` ⇒ test này ĐỎ.
        var cha = Guid.NewGuid();
        var con = Guid.NewGuid();

        await ChenDanhMucAsync(cha, null, "CAT002-CHA-" + Guid.NewGuid().ToString("N")[..6]);
        await ChenDanhMucAsync(con, cha, "CAT002-CON-" + Guid.NewGuid().ToString("N")[..6], $"/{cha}/{con}/", 1);

        await using (var command = _fixture.DataSource.CreateCommand(
            "delete from \"CatCategories\" where \"Id\" = @id"))
        {
            command.Parameters.AddWithValue("id", cha);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);   // 23503
        }

        // Và nút con PHẢI còn nguyên (không bị xoá theo).
        var conCon = await DemAsync($"select count(*) from \"CatCategories\" where \"Id\" = '{con}'");
        Assert.Equal(1L, conCon);
    }

    [Fact]
    public async Task CAT002_FK_phai_la_RESTRICT_chu_khong_CASCADE()
    {
        // Khẳng định CẤU HÌNH (không chỉ hành vi) — `pg_constraint.confdeltype`: 'r' = RESTRICT.
        // ⚠️ Ép `::text`: cột kiểu `"char"` ⇒ Npgsql trả `char`, `as string` cho ra null (đã gặp thật).
        var kieu = await ChuoiAsync(
            "select confdeltype::text from pg_constraint where conname = 'FK_CatCategories_CatCategories_ParentId'");

        Assert.Equal("r", kieu);
    }

    // ── 2e. 🚨 CAT-002 (lát cắt 3) — LIÊN KẾT SẢN PHẨM ↔ DANH MỤC ──────────────────────────────

    private async Task ChenLienKetAsync(Guid id, Guid productId, Guid categoryId, bool laChinh, string ma)
    {
        // Cột lấy từ DB THẬT + migration `Cat002b_ProductCategory`. FK là `Restrict` ⇒ sản phẩm + danh mục
        // phải tồn tại trước.
        // ⚠️ CHỈ chèn khi CHƯA có: test "nhiều danh mục KHÔNG chính" gọi helper này 3 lần với **cùng**
        // `productId` ⇒ chèn lại sẽ đụng `PK_CatProducts` (23505) và làm test đỏ vì **lý do SAI**.
        // (Không thêm `ON CONFLICT` vào `ChenSanPhamAsync`/`ChenDanhMucAsync` vì test
        //  `CAT002_chan_trung_Code_khi_TenantId_NULL` đang **mong đợi** lỗi trùng phát ra TỪ helper đó.)
        if (await DemAsync($"select count(*) from \"CatProducts\" where \"Id\" = '{productId}'") == 0)
        {
            await ChenSanPhamAsync(productId, $"LK-SP-{ma}");
        }

        if (await DemAsync($"select count(*) from \"CatCategories\" where \"Id\" = '{categoryId}'") == 0)
        {
            await ChenDanhMucAsync(categoryId, null, $"LK-DM-{ma}");
        }

        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"CatProductCategories\" " +
            "(\"Id\",\"TenantId\",\"ProductId\",\"CategoryId\",\"IsPrimary\",\"SortOrder\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @productId, @categoryId, @laChinh, 0, '{}', 'stamp', now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("productId", productId);
        command.Parameters.AddWithValue("categoryId", categoryId);
        command.Parameters.AddWithValue("laChinh", laChinh);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CAT002b_chan_GAN_TRUNG_cung_cap_sanpham_danhmuc_khi_TenantId_NULL()
    {
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sanPham = Guid.NewGuid();
        var danhMuc = Guid.NewGuid();

        await ChenLienKetAsync(Guid.NewGuid(), sanPham, danhMuc, false, duoi);

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenLienKetAsync(Guid.NewGuid(), sanPham, danhMuc, false, duoi));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task CAT002b_chan_HAI_danh_muc_CHINH_cho_cung_san_pham__BR006()
    {
        // 🚨 Đây là bất biến mà CHỈ unique index CÓ FILTER mới diễn đạt được (BR-006).
        // Mất `NULLS NOT DISTINCT` ⇒ hai dòng "chính" cùng `TenantId = NULL` đều LỌT ⇒ hai breadcrumb/URL SEO.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sanPham = Guid.NewGuid();

        await ChenLienKetAsync(Guid.NewGuid(), sanPham, Guid.NewGuid(), true, duoi + "a");

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenLienKetAsync(Guid.NewGuid(), sanPham, Guid.NewGuid(), true, duoi + "b"));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task CAT002b_DOI_CHUNG_nhieu_danh_muc_KHONG_chinh_thi_DUOC_PHEP()
    {
        // 🚨 ĐỐI CHỨNG BẮT BUỘC: nếu index có filter bị viết SAI (bỏ `WHERE "IsPrimary"`) thì nó chặn luôn
        // việc một sản phẩm nằm trong NHIỀU danh mục — điều **hoàn toàn hợp lệ** và rất cần cho storefront.
        // Không có test này thì lỗi đó sẽ chỉ lộ ra khi khách không tìm thấy sản phẩm trong danh mục thứ hai.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sanPham = Guid.NewGuid();

        await ChenLienKetAsync(Guid.NewGuid(), sanPham, Guid.NewGuid(), false, duoi + "a");
        await ChenLienKetAsync(Guid.NewGuid(), sanPham, Guid.NewGuid(), false, duoi + "b");
        await ChenLienKetAsync(Guid.NewGuid(), sanPham, Guid.NewGuid(), false, duoi + "c");

        var soLienKet = await DemAsync(
            $"select count(*) from \"CatProductCategories\" where \"ProductId\" = '{sanPham}'");

        Assert.Equal(3L, soLienKet);
    }

    [Fact]
    public async Task CAT002b_FK_RESTRICT_chan_xoa_cung_danh_muc_con_san_pham()
    {
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sanPham = Guid.NewGuid();
        var danhMuc = Guid.NewGuid();

        await ChenLienKetAsync(Guid.NewGuid(), sanPham, danhMuc, false, duoi);

        await using var command = _fixture.DataSource.CreateCommand(
            "delete from \"CatCategories\" where \"Id\" = @id");
        command.Parameters.AddWithValue("id", danhMuc);

        var ex = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);   // 23503
    }

    // ── 2f. 🚨 PRC-002 — HÀNG RÀO DB CHO ADR-02 ("hai bậc cùng MinQuantity ⇒ NÉM") ─────────────

    private async Task ChenBoBacAsync(Guid id, string code)
    {
        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"PrcTierPriceSets\" " +
            "(\"Id\",\"TenantId\",\"Code\",\"Name\",\"Scope\",\"Currency\",\"EffectiveFrom\",\"Priority\",\"Status\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @code, 'Bo bac test', 0, 'VND', now(), 0, 0, '{}', 'stamp', now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("code", code);
        await command.ExecuteNonQueryAsync();
    }

    private async Task ChenBacAsync(Guid id, Guid setId, string sku, int minQty)
    {
        await using var command = _fixture.DataSource.CreateCommand(
            "insert into \"PrcTierPrices\" " +
            "(\"Id\",\"TenantId\",\"TierPriceSetId\",\"Sku\",\"MinQuantity\",\"AmountValue\",\"CurrencyCode\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            "values (@id, null, @setId, @sku, @minQty, 90000, 'VND', '{}', 'stamp', now(), false)");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("setId", setId);
        command.Parameters.AddWithValue("sku", sku);
        command.Parameters.AddWithValue("minQty", minQty);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task PRC002_chan_HAI_bac_CUNG_MinQuantity_khi_TenantId_NULL()
    {
        // 🚨 Hàng rào DB cho ADR-02. Mất `NULLS NOT DISTINCT` ⇒ hai bậc trùng LỌT ⇒ `ChonBacThang` NÉM `0008`
        // ⇒ **checkout chết** cho SKU đó (không phải bán sai giá, nhưng vẫn hỏng đường bán).
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var setId = Guid.NewGuid();
        var sku = $"PRC002-SKU-{duoi}";

        await ChenBoBacAsync(setId, $"PRC002-BT-{duoi}");
        await ChenBacAsync(Guid.NewGuid(), setId, sku, 10);

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenBacAsync(Guid.NewGuid(), setId, sku, 10));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task PRC002_DOI_CHUNG_cung_MinQuantity_nhung_KHAC_Sku_thi_DUOC_PHEP()
    {
        // Đối chứng: index phải là `(set, SKU, MinQuantity)` — nếu ai đó bỏ `Sku` khỏi index thì
        // **một bộ bậc chỉ chứa được MỘT SKU** ⇒ mọi SKU khác mất bậc thang mà không có lỗi nào.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var setId = Guid.NewGuid();

        await ChenBoBacAsync(setId, $"PRC002-BT2-{duoi}");
        await ChenBacAsync(Guid.NewGuid(), setId, $"PRC002-A-{duoi}", 10);
        await ChenBacAsync(Guid.NewGuid(), setId, $"PRC002-B-{duoi}", 10);

        var soBac = await DemAsync($"select count(*) from \"PrcTierPrices\" where \"TierPriceSetId\" = '{setId}'");

        Assert.Equal(2L, soBac);
    }

    // ── 2g. 🚨 INV-001 — RÀNG BUỘC DB CHO TỒN KHO (ADR-03) + CHỐNG GHI TRÙNG SỔ CÁI (ADR-05) ──────

    private async Task ChayAsync(string sql)
    {
        await using var command = _fixture.DataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task INV001_CHECK_chan_OnHand_AM__hang_rao_cuoi_cho_ban_thua_hang()
    {
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var id = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(
            "insert into \"InvItems\" (\"Id\",\"TenantId\",\"WarehouseId\",\"Sku\",\"OnHand\",\"Reserved\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            $"values ('{id}', null, '{Guid.NewGuid()}', 'INV-CHK-{duoi}', -1, 0, '{{}}', 'x', now(), false)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);   // 23514
    }

    [Fact]
    public async Task INV001_CHECK_chan_Reserved_VUOT_OnHand__Available_AM()
    {
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var id = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(
            "insert into \"InvItems\" (\"Id\",\"TenantId\",\"WarehouseId\",\"Sku\",\"OnHand\",\"Reserved\"," +
            "\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\") " +
            $"values ('{id}', null, '{Guid.NewGuid()}', 'INV-CHK2-{duoi}', 1, 2, '{{}}', 'x', now(), false)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);
    }

    [Fact]
    public async Task INV001_unique_chan_GHI_TRUNG_so_cai_theo_ReferenceLineId()
    {
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var lineId = Guid.NewGuid();
        var kho = Guid.NewGuid();

        string Lenh(Guid id) =>
            "insert into \"InvStockLedger\" (\"Id\",\"TenantId\",\"WarehouseId\",\"Sku\",\"MovementType\"," +
            "\"QuantityDelta\",\"BalanceAfter\",\"ReferenceLineId\",\"OccurredAtUtc\"," +
            $"\"CreationTime\",\"IsDeleted\") values ('{id}', null, '{kho}', 'INV-LED-{duoi}', " +
            $"0, 5, 5, '{lineId}', now(), now(), false)";

        await ChayAsync(Lenh(Guid.NewGuid()));

        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(Lenh(Guid.NewGuid())));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task INV001_nhieu_but_toan_KHONG_tham_chieu_van_DUOC__nho_bo_loc_IS_NOT_NULL()
    {
        // 🚨 ĐỐI CHỨNG BẮT BUỘC: bút toán điều chỉnh tay KHÔNG có dòng chứng từ (ReferenceLineId = NULL).
        // Nếu unique index KHÔNG có bộ lọc `IS NOT NULL` thì toàn hệ thống chỉ được phép có **MỘT** bút toán
        // không tham chiếu ⇒ **khoá cứng nghiệp vụ điều chỉnh** mà triệu chứng là lỗi unique rất khó hiểu.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var kho = Guid.NewGuid();

        string Lenh(Guid id, int delta) =>
            "insert into \"InvStockLedger\" (\"Id\",\"TenantId\",\"WarehouseId\",\"Sku\",\"MovementType\"," +
            "\"QuantityDelta\",\"BalanceAfter\",\"ReferenceLineId\",\"OccurredAtUtc\"," +
            $"\"CreationTime\",\"IsDeleted\") values ('{id}', null, '{kho}', 'INV-NUL-{duoi}', " +
            $"0, {delta}, 5, null, now(), now(), false)";

        await ChayAsync(Lenh(Guid.NewGuid(), 1));
        await ChayAsync(Lenh(Guid.NewGuid(), 2));

        var so = await DemAsync($"select count(*) from \"InvStockLedger\" where \"Sku\" = 'INV-NUL-{duoi}'");

        Assert.Equal(2L, so);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════
    // 2h. 🆕 `S12` — HÀNG RÀO DB CHO **GIÁ VỐN** (`PRC-001` §5.2 · `PrcCostPrices`)
    // ══════════════════════════════════════════════════════════════════════════════════════════
    // 📌 Đo **HAI CHIỀU** ở mọi bất biến (đúng kỷ luật dự án): (a) giá trị SAI phải bị DB chặn;
    // (b) giá trị **HỢP LỆ** (kỳ khác, tenant khác, `EffectiveTo = NULL`, tiền tệ khác) phải **LỌT** —
    // nếu không, "chặn được" chỉ là dấu hiệu của một index quá chặt làm hỏng nghiệp vụ.

    /// <summary>Chèn một dòng **giá vốn** thô (đi qua đúng các cột thật của `PrcCostPrices`).</summary>
    private async Task ChenGiaVonAsync(
        Guid? tenantId,
        string sku,
        decimal amount,
        DateOnly tu,
        DateOnly? den,
        string currency = "VND")
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            insert into "PrcCostPrices"
                ("Id","TenantId","Sku","AmountValue","CurrencyCode","EffectiveFrom","EffectiveTo",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, $2, $3, $4, $5, $6, $7, '{}', 'stamp-gia-von', now(), false)
            """);

        cmd.Parameters.AddWithValue(Guid.NewGuid());
        cmd.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(sku);
        cmd.Parameters.AddWithValue(amount);
        cmd.Parameters.AddWithValue(currency);
        cmd.Parameters.AddWithValue(tu);
        cmd.Parameters.AddWithValue((object?)den ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task S12_chan_HAI_gia_von_CUNG_Sku_CUNG_ngay_khi_TenantId_NULL()
    {
        // 🚨 Bất biến *"một giá vốn cho một SKU trong một kỳ"* (`PRC-001` BR-008). Thiếu `NULLS NOT DISTINCT` thì
        // khi `TenantId = NULL` hai dòng này **đều lọt** ⇒ câu hỏi *"giá vốn SKU này ngày 20/10"* có **hai đáp
        // án** ⇒ lãi gộp **không tất định** (thứ tự đọc của DB quyết định). 📌 Không có lỗi nào để lần ra.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sku = $"S12-CP-{duoi}";
        var ngay = new DateOnly(2026, 1, 1);

        await ChenGiaVonAsync(null, sku, 90_000m, ngay, null);

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenGiaVonAsync(null, sku, 95_000m, ngay, null));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, ex.SqlState);   // 23505
    }

    [Fact]
    public async Task S12_DOI_CHUNG_cung_Sku_nhung_KHAC_ky_thi_DUOC_PHEP()
    {
        // Đối chứng: index phải là `(TenantId, Sku, EffectiveFrom)` — nếu ai đó bỏ `EffectiveFrom` khỏi index
        // thì **mỗi SKU chỉ giữ được MỘT dòng giá vốn vĩnh viễn** ⇒ không thể đổi giá vốn theo kỳ, và
        // mọi dòng sau bị chặn bằng lỗi unique rất khó hiểu.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sku = $"S12-CP2-{duoi}";

        await ChenGiaVonAsync(null, sku, 90_000m, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));
        await ChenGiaVonAsync(null, sku, 95_000m, new DateOnly(2026, 2, 1), null);

        var so = await DemAsync($"select count(*) from \"PrcCostPrices\" where \"Sku\" = '{sku}'");

        Assert.Equal(2L, so);
    }

    [Fact]
    public async Task S12_cho_phep_CUNG_Sku_CUNG_ngay_nhung_KHAC_tenant()
    {
        // 🔒 Đối chứng quan trọng: `NULLS NOT DISTINCT` **không** được biến thành "cấm trùng toàn cục".
        // Hai tenant được khai **cùng** giá vốn cho cùng SKU/ngày — gộp chúng là **rò rỉ dữ liệu giữa tenant**.
        var duoi = Guid.NewGuid().ToString("N")[..6];
        var sku = $"S12-CP3-{duoi}";
        var ngay = new DateOnly(2026, 1, 1);

        await ChenGiaVonAsync(Guid.NewGuid(), sku, 90_000m, ngay, null);
        await ChenGiaVonAsync(Guid.NewGuid(), sku, 91_000m, ngay, null);

        var so = await DemAsync($"select count(*) from \"PrcCostPrices\" where \"Sku\" = '{sku}'");

        Assert.Equal(2L, so);
    }

    [Fact]
    public async Task S12_CHECK_chan_gia_von_AM__va_cho_phep_gia_von_0()
    {
        // 🚨 `CK_PrcCostPrices_Amount_KhongAm`: giá vốn âm làm **lãi gộp cao hơn sự thật** ⇒ báo cáo đẹp,
        // quyết định sai. 📌 Đo CẢ HAI CHIỀU: `0` **hợp lệ** (hàng tặng/hàng mẫu) — `CHECK (> 0)` sẽ chặn một
        // ca nghiệp vụ có thật.
        var duoi = Guid.NewGuid().ToString("N")[..6];

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenGiaVonAsync(null, $"S12-CP-AM-{duoi}", -1m, new DateOnly(2026, 1, 1), null));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);   // 23514

        await ChenGiaVonAsync(null, $"S12-CP-0-{duoi}", 0m, new DateOnly(2026, 1, 1), null);

        var so = await DemAsync($"select count(*) from \"PrcCostPrices\" where \"Sku\" = 'S12-CP-0-{duoi}'");

        Assert.Equal(1L, so);
    }

    [Fact]
    public async Task S12_CHECK_chan_tien_te_KHONG_dung_ISO__va_cho_phep_USD()
    {
        // 🚨 `CK_PrcCostPrices_Currency_HopLe`: mã tiền tệ sai (chữ thường/2 ký tự) sẽ làm mọi phép so sánh
        // tiền **vô nghĩa** mà không lỗi nào. 📌 Chiều ngược: `USD` **phải** lọt (đa tiền tệ chưa bật nhưng
        // cấu trúc phải giữ được — `PRC-001` D2/BR-001).
        var duoi = Guid.NewGuid().ToString("N")[..6];

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            (await Assert.ThrowsAsync<PostgresException>(
                () => ChenGiaVonAsync(null, $"S12-CP-TT1-{duoi}", 1m, new DateOnly(2026, 1, 1), null, "vnd"))).SqlState);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            (await Assert.ThrowsAsync<PostgresException>(
                () => ChenGiaVonAsync(null, $"S12-CP-TT2-{duoi}", 1m, new DateOnly(2026, 1, 1), null, "VN"))).SqlState);

        await ChenGiaVonAsync(null, $"S12-CP-TT3-{duoi}", 1m, new DateOnly(2026, 1, 1), null, "USD");

        var so = await DemAsync($"select count(*) from \"PrcCostPrices\" where \"Sku\" = 'S12-CP-TT3-{duoi}'");

        Assert.Equal(1L, so);
    }

    [Fact]
    public async Task S12_CHECK_chan_ky_hieu_luc_NGUOC__va_cho_phep_EffectiveTo_NULL()
    {
        // 🚨 `CK_PrcCostPrices_EffectiveRange`: kỳ ngược nghĩa là dòng giá vốn **không bao giờ** hiệu lực ⇒
        // SKU đó **không có giá vốn** (báo cáo thiếu dòng, không phải báo lỗi). 📌 Chiều ngược: `EffectiveTo`
        // `NULL` = vô thời hạn, **phải** lọt — nếu CHECK viết `"EffectiveTo" >= "EffectiveFrom"` mà không có
        // nhánh `IS NULL` thì mọi dòng vô thời hạn bị chặn.
        var duoi = Guid.NewGuid().ToString("N")[..6];

        var ex = await Assert.ThrowsAsync<PostgresException>(
            () => ChenGiaVonAsync(
                null, $"S12-CP-KY-{duoi}", 1m, new DateOnly(2026, 5, 1), new DateOnly(2026, 4, 30)));

        Assert.Equal(PostgresErrorCodes.CheckViolation, ex.SqlState);

        await ChenGiaVonAsync(null, $"S12-CP-VO-{duoi}", 1m, new DateOnly(2026, 5, 1), null);

        var so = await DemAsync($"select count(*) from \"PrcCostPrices\" where \"Sku\" = 'S12-CP-VO-{duoi}'");

        Assert.Equal(1L, so);
    }
}



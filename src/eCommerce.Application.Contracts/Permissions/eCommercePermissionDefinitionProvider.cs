using Volo.Abp.Authorization.Permissions;

namespace eCommerce.Permissions;

/// <summary>
/// Định nghĩa permission của ứng dụng.
///
/// 🚨 VÌ SAO BẮT BUỘC PHẢI CÓ FILE NÀY:
/// Các app service đã dùng <c>[Authorize("eCommerce.Channels.Manage")]</c>… Nếu permission
/// KHÔNG được định nghĩa thì ABP luôn coi là bị từ chối ⇒ API trả 403 dù user có role admin.
/// Đây là lỗi rất dễ mắc khi thêm auth vào một solution đã có sẵn [Authorize].
///
/// ABP tự phát hiện class kế thừa <see cref="PermissionDefinitionProvider"/> nên không cần
/// đăng ký thủ công.
///
/// 📌 Ghi chú: tham số displayName là <c>ILocalizableString?</c> nên đang để <c>null</c>
/// ⇒ UI sẽ hiển thị tên permission dạng thô. Khi làm UI admin (P1), tạo một localization
/// resource (ví dụ <c>eCommerceResource</c> + file en/vi.json) rồi truyền
/// <c>LocalizableString.Create&lt;eCommerceResource&gt;("Permission:Products")</c> vào đây.
/// </summary>
public class eCommercePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(eCommerceConsts.Permissions.GroupName, null);

        // ---- Sản phẩm / danh mục ----
        var products = group.AddPermission(eCommerceConsts.Permissions.Products.Default);
        // 🚨 `View` và `Publish` **BẮT BUỘC phải có mặt ở ĐÂY** (`CAT-001` D10 / F9):
        // hằng số khai trong `eCommerceConsts` mà **không** định nghĩa ở provider ⇒ ABP coi là
        // **luôn bị từ chối** ⇒ `403` cho MỌI người, **kể cả admin** — đúng lỗi Phase 0 (`XC-004` D2/E3).
        // 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02b` khoá bất biến "hằng số ↔ định nghĩa khớp 2 CHIỀU".
        products.AddChild(eCommerceConsts.Permissions.Products.View);
        products.AddChild(eCommerceConsts.Permissions.Products.Create);
        products.AddChild(eCommerceConsts.Permissions.Products.Edit);
        products.AddChild(eCommerceConsts.Permissions.Products.Delete);
        products.AddChild(eCommerceConsts.Permissions.Products.Publish);

        // 🚨 `CAT-003` — quyền **TẢI TỆP LÊN**, tách khỏi `Edit` (xem chú thích ở `eCommerceConsts`):
        // tải tệp là **ĐƯỜNG VÀO TỪ INTERNET** (phải kiểm **nội dung nhị phân** theo `ADR-13`, và là
        // bề mặt tấn công: XSS lưu trữ / DoS dung lượng) — **khác hẳn** sửa mô tả sản phẩm.
        // 🔒 BẮT BUỘC khai ở **CẢ HAI NƠI** (hằng số + provider): thiếu một nơi ⇒ `403` cho MỌI người kể cả admin.
        products.AddChild(eCommerceConsts.Permissions.Products.ManageMedia);

        // ---- Cây danh mục + thuộc tính (`CAT-002` §9.2) ----
        // 🚨 BẮT BUỘC thêm ở **CẢ HAI NƠI** (hằng số + provider) — thiếu một nơi ⇒ 403 cho MỌI người kể cả admin.
        var categories = group.AddPermission(eCommerceConsts.Permissions.Categories.Default);
        categories.AddChild(eCommerceConsts.Permissions.Categories.Create);
        categories.AddChild(eCommerceConsts.Permissions.Categories.Edit);
        categories.AddChild(eCommerceConsts.Permissions.Categories.Delete);

        var catalogAttributes = group.AddPermission(eCommerceConsts.Permissions.CatalogAttributes.Default);
        catalogAttributes.AddChild(eCommerceConsts.Permissions.CatalogAttributes.Manage);

        // ---- Pricing (`PRC-001` §9) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số + provider) — thiếu một nơi ⇒ 403 cho MỌI người kể cả admin.
        // 📌 Hằng số do **MODULE** Pricing sở hữu (`PricingPermissions`) — `app → module` ĐƯỢC PHÉP.
        var pricing = group.AddPermission(eCommerce.Pricing.PricingPermissions.Default);
        pricing.AddChild(eCommerce.Pricing.PricingPermissions.Manage);

        // 🆕 `S12` (`PRC-001` §6.1 · BR-013) — **XEM GIÁ VỐN**, tách khỏi `Pricing.Default`.
        // 🚨 BẮT BUỘC ở **CẢ HAI NƠI** (hằng số `PricingPermissions` + ở đây): thiếu một nơi ⇒ `403` cho
        // MỌI người kể cả `admin`. 📌 Và thiếu **dòng này** thì màn hình `/GiaVon` **không mở được** — nhưng
        // triệu chứng là `403` trần, không trỏ tới chỗ sai (`XC-004` D2/E3).
        pricing.AddChild(eCommerce.Pricing.PricingPermissions.CostPriceView);

        // 🆕 `W17-2` (`PRC-001-arch` §3.2) — **ĐƯỜNG GHI + DUYỆT GIÁ VỐN**. Chỉ khai khi có method dùng
        // (`§20.3 #4`); `Manage` = tạo/sửa + chạy động cơ, `Approve` = duyệt (giữ 2 bước — Q4 còn `Open`).
        pricing.AddChild(eCommerce.Pricing.PricingPermissions.CostPriceManage);
        pricing.AddChild(eCommerce.Pricing.PricingPermissions.CostPriceApprove);

        // ---- Kho ----
        var inventory = group.AddPermission(eCommerceConsts.Permissions.Inventory.Default);
        inventory.AddChild(eCommerceConsts.Permissions.Inventory.Adjust);

        // 🆕 `S13` (`INV-003`) — **ngân sách tồn theo kênh**. 🚨 BẮT BUỘC ở **CẢ HAI NƠI** (hằng số + ở đây):
        // thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`. 🔒 Tách `Release` khỏi `Manage`: nhả ngân sách làm
        // kênh **hết hàng ngay** — đó là quyền của người vận hành, không phải của người cấu hình.
        inventory.AddChild(eCommerceConsts.Permissions.Inventory.AllotmentManage);
        inventory.AddChild(eCommerceConsts.Permissions.Inventory.AllotmentRelease);

        // ---- Kênh bán (ChannelHub) ----
        var channels = group.AddPermission(eCommerceConsts.Permissions.Channels.Default);
        channels.AddChild(eCommerceConsts.Permissions.Channels.Manage);
        channels.AddChild(eCommerceConsts.Permissions.Channels.Sync);

        // ---- Đơn hàng ----
        var orders = group.AddPermission(eCommerceConsts.Permissions.Orders.Default);
        orders.AddChild(eCommerceConsts.Permissions.Orders.Manage);
        // 🆕 `SAL-003` §9 (24/10/2026) — 6 quyền của **state machine**. 🚨 Thiếu một dòng ⇒ `403` cho MỌI
        // người kể cả `admin` (`XC-004` D2/E3); `BatBienPhanQuyenTests` khoá **hai chiều** hằng số ↔ định nghĩa.
        orders.AddChild(eCommerceConsts.Permissions.Orders.StatusChange);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReconcileManage);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReturnRequest);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReturnApprove);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReturnReceive);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReturnView);
        orders.AddChild(eCommerceConsts.Permissions.Orders.ReturnRefundManual);
        orders.AddChild(eCommerceConsts.Permissions.Orders.Cancel);
        orders.AddChild(eCommerceConsts.Permissions.Orders.HistoryView);

        // ---- Thanh toán ----
        var payments = group.AddPermission(eCommerceConsts.Permissions.Payments.Default);
        payments.AddChild(eCommerceConsts.Permissions.Payments.Refund);

        // ---- Đơn sàn: cổng vận hành (`SAL-005`, `S6`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số + ở đây): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`.
        // 🔒 Tách `View` khỏi `Reprocess`: **hạ cờ `GapSuspected`** là **KHẲNG ĐỊNH** *"đã kiểm và dữ liệu khớp"*
        // ⇒ nó **xoá một cảnh báo** (khả năng mất dữ liệu) ⇒ **không** gán cho vai trò chỉ-xem.
        // 📌 Nếu job `D12` phát hiện cờ mà **không ai** hạ được bằng đường chính thức thì cờ **tồn đọng**
        // — đúng vế còn thiếu của `S6` (xem `sal-005` §21).
        var marketplaceIntake = group.AddPermission(eCommerceConsts.Permissions.MarketplaceIntake.Default);
        marketplaceIntake.AddChild(eCommerceConsts.Permissions.MarketplaceIntake.View);
        marketplaceIntake.AddChild(eCommerceConsts.Permissions.MarketplaceIntake.Reprocess);

        // ---- Thuế (XC-006) ----
        var tax = group.AddPermission(eCommerceConsts.Permissions.TaxClassification.Default);
        tax.AddChild(eCommerceConsts.Permissions.TaxClassification.View);
        tax.AddChild(eCommerceConsts.Permissions.TaxClassification.Manage);
        tax.AddChild(eCommerceConsts.Permissions.TaxClassification.Approve);
        tax.AddChild(eCommerceConsts.Permissions.TaxClassification.Import);
        tax.AddChild(eCommerceConsts.Permissions.TaxClassification.ExportMau01);

        var rateSchedule = group.AddPermission(eCommerceConsts.Permissions.TaxRateSchedule.Default);
        rateSchedule.AddChild(eCommerceConsts.Permissions.TaxRateSchedule.Manage);

        // ---- Hạn mức theo kênh + chính sách "cho phép chọn" (`INV-003` / `REC-001`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.ChannelLimits` + ở đây):
        // thiếu một nơi ⇒ ABP coi là **luôn bị từ chối** ⇒ `403` cho MỌI người kể cả `admin` (lỗi `F-403`).
        // 🛡️ Lưới an toàn: `BatBienPhanQuyenTests` khoá bất biến "hằng số ↔ định nghĩa khớp 2 CHIỀU".
        var channelLimits = group.AddPermission(eCommerceConsts.Permissions.ChannelLimits.Default);
        channelLimits.AddChild(eCommerceConsts.Permissions.ChannelLimits.Manage);

        // ---- Xác nhận lệch đối soát (`REC-001` · `Q5` = A · `S7`) ----
        // 🚨 BẮT BUỘC khai ở **CẢ HAI NƠI** (hằng số + ở đây): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`.
        // 🔒 Quyền này **đóng cảnh báo** (làm nó biến mất khỏi danh sách cần xem) ⇒ tách khỏi `Inventory.Default`
        // (quyền xem/đánh dấu từng dòng). 📌 `S6` đã trả giá đúng hình mẫu này: thêm permission vào provider
        // mà **không** chạy `DbMigrator` ⇒ role `admin` **không** được cấp ⇒ `403` dù mã đúng.
        // 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02b` khoá bất biến "hằng số ↔ định nghĩa khớp 2 CHIỀU".
        group.AddPermission(eCommerceConsts.Permissions.Reconciliation.Confirm);

        // ---- Hồ sơ khách hàng (`CUS-001`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số + ở đây): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`.
        // 🔒 Tách `View` (`Customers.Default`) khỏi `Manage`: hồ sơ khách là **dữ liệu cá nhân** (Luật 91/2025/QH15)
        // ⇒ người **đọc** để chăm sóc khách **không** đương nhiên được **chặn/gỡ chặn/nâng cấp**.
        // 🔐 `XC-002` — vận hành hàng đợi thư chết. 📌 Tách khỏi `Inventory` để giữ **đặc quyền tối thiểu**
        // (DLQ chứa payload sự kiện ⇒ đọc nó là một quyền **riêng**).
        var operations = group.AddPermission(eCommerceConsts.Permissions.Operations.Default);
        var deadLetters = operations.AddChild(eCommerceConsts.Permissions.Operations.DeadLetters);
        // 🆕 `S16b` — **PHÁT LẠI** DLQ là hành động **nguy hiểm** (gửi lại sự kiện vào hệ thống) ⇒ quyền RIÊNG,
        // tách khỏi quyền đọc. 🔒 Thiếu dòng này ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2) — và
        // 📌 triệu chứng đó **không trỏ tới chỗ sai**; 🛡️ lưới an toàn `BatBienPhanQuyenTests.TC02b`.
        deadLetters.AddChild(eCommerceConsts.Permissions.Operations.DeadLettersReplay);
        var customers = group.AddPermission(eCommerceConsts.Permissions.Customers.Default);
        customers.AddChild(eCommerceConsts.Permissions.Customers.Manage);
        // 🚨 `S3` (`CUS-001` ADR-09): nhóm khách là ĐẦU VÀO CỦA BẢNG GIÁ (`PRC-001` Q5) ⇒ đổi nhóm là đổi
        // giá bán cho cả một tập khách ⇒ **quyền riêng**, không gộp vào `Manage` (đặc quyền tối thiểu).
        // 🔒 Thiếu dòng này ⇒ `403` cho MỌI người kể cả `admin` (lỗi im lặng, `XC-004` D2).
        customers.AddChild(eCommerceConsts.Permissions.Customers.ManageGroups);

        // ---- Quầy bán lẻ (`WP-06`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Pos` + ở đây): thiếu một nơi
        // ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b` khoá hai chiều.
        // 🔒 Bốn quyền **không thay thế nhau**: bán ≠ huỷ (đảo doanh thu) ≠ kết ca (biên bản tiền) ≠ trả hàng.
        var pos = group.AddPermission(eCommerceConsts.Permissions.Pos.Default);
        pos.AddChild(eCommerceConsts.Permissions.Pos.Sell);
        pos.AddChild(eCommerceConsts.Permissions.Pos.Void);
        pos.AddChild(eCommerceConsts.Permissions.Pos.SessionManage);
        pos.AddChild(eCommerceConsts.Permissions.Pos.Return);

        // ---- Sổ địa chỉ (`ADDR-004` phần B) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số + ở đây): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`.
        // 🔑 BA mức: `Manage` (sửa `Address` DÙNG CHUNG — ảnh hưởng khách khác) · `ManageBook` (chỉ sổ của
        //    MỘT khách) · `Verify` (xác minh, cần căn cứ — người xác minh ≠ người nhập).
        // 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02b` khoá bất biến "hằng số ↔ định nghĩa khớp 2 CHIỀU".
        var addresses = group.AddPermission(eCommerceConsts.Permissions.Addresses.Default);
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.Manage);
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.ManageBook);
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.Verify);
        // 🆕 `WP-18` (`D-238`): nạp danh mục ĐVHC — side **Host** (chỉ host admin sửa dữ liệu hệ thống,
        // `XC-004` Q7). `AddChild(string)` trả `PermissionDefinition`; đặt side qua thuộc tính.
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.CatalogImport).MultiTenancySide =
            Volo.Abp.MultiTenancy.MultiTenancySides.Host;

        // 🆕 `WP-18` (`ADDR-002`, `D-85`) — xác minh ánh xạ mã địa chỉ hãng (`XacMinhAsync`), side **Host**
        // (`D-92` ④): ánh xạ là dữ liệu dùng chung ở host (`TenantId = NULL`). 🔒 Tách khỏi `Addresses.Verify`
        // (xác minh địa chỉ của khách) — xác minh ánh xạ **mở khoá vận đơn cho cả hệ thống**.
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.CarrierMappingVerify).MultiTenancySide =
            Volo.Abp.MultiTenancy.MultiTenancySides.Host;

        // 🆕 `WP-19` (`ADDR-003`) — bảng ánh xạ ĐVHC cũ → mới là dữ liệu host (`D-92`) ⇒ cả hai side **Host**.
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.UnitMappingImport).MultiTenancySide =
            Volo.Abp.MultiTenancy.MultiTenancySides.Host;
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.MappingView).MultiTenancySide =
            Volo.Abp.MultiTenancy.MultiTenancySides.Host;
        // Chuẩn hoá địa chỉ: dữ liệu tenant, giữ side mặc định (`Both`) — hệ đang chạy với `TenantId = NULL`,
        // side `Tenant` sẽ làm mọi người dùng hiện có nhận `403`.
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.NormalizationExecute);
        addresses.AddChild(eCommerceConsts.Permissions.Addresses.NormalizationReview);

        // ---- Cấu hình tổ chức (`WP-07`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Settings` + ở đây): thiếu một
        // nơi ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`.
        // 🔒 Tách `Manage` khỏi `Customers.Manage`: đổi **phạm vi dữ liệu** = đổi *ai thấy dữ liệu của ai*
        // ⇒ quyền **phân quyền**, không phải quyền sửa hồ sơ khách.
        var settings = group.AddPermission(eCommerceConsts.Permissions.Settings.Default);
        settings.AddChild(eCommerceConsts.Permissions.Settings.Manage);

        // ---- Báo cáo (`WP-08`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Reports` + ở đây): thiếu một nơi
        // ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`.
        // 🔒 `Aggregate` (backfill read-model) tách khỏi `Default` (xem): chạy `DELETE`+`INSERT` theo ngày nên
        // một khoảng sai có thể **xoá** số liệu của kỳ khác — thao tác ghi phải có quyền riêng.
        var reports = group.AddPermission(eCommerceConsts.Permissions.Reports.Default);
        reports.AddChild(eCommerceConsts.Permissions.Reports.Aggregate);

        // 🆕 `WP-26` (`D-270`) — 4 quyền hẹp là CON của `Reports.Default`; thiếu một định nghĩa ⇒ `403` cho
        // MỌI người kể cả `admin` (`XC-004` D2, `BatBienPhanQuyenTests.TC02b` khoá hai chiều).
        reports.AddChild(eCommerceConsts.Permissions.Reports.Rebuild);
        reports.AddChild(eCommerceConsts.Permissions.Reports.PeriodClose);
        reports.AddChild(eCommerceConsts.Permissions.Reports.PeriodReopen);
        reports.AddChild(eCommerceConsts.Permissions.Reports.Reconcile);
        reports.AddChild(eCommerceConsts.Permissions.Reports.GrossMargin);
        reports.AddChild(eCommerceConsts.Permissions.Reports.InventoryTurnover);
        reports.AddChild(eCommerceConsts.Permissions.Reports.ChannelPerformance);
        reports.AddChild(eCommerceConsts.Permissions.Reports.DriftInspect);
        reports.AddChild(eCommerceConsts.Permissions.Reports.Export);

        // 🆕 `WP-24` (`PRO-002`) — KHUYẾN MÃI. 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số + ở đây): thiếu một nơi
        // ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`.
        // 🔒 `Approve` tách khỏi `Manage`; `Import` tách riêng (import bảng chi phí rule).
        var promotions = group.AddPermission(eCommerceConsts.Permissions.Promotions.Default);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.View);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.Manage);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.Approve);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.Import);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.VoucherGenerate);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.VoucherPublish);
        promotions.AddChild(eCommerceConsts.Permissions.Promotions.VoucherOverrideLimit);

        // ---- Điểm thưởng (`WP-31` / `LOY-001`, `W31-2c`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Loyalty` + ở đây): thiếu một nơi ⇒ `403` cho
        // MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`. Side mặc định `Both`.
        // 🔒 `Adjust.Approve` là con của `Adjust` (tách người tạo ≠ người duyệt); `Expire` chỉ cho `client_credentials` của job.
        var loyalty = group.AddPermission(eCommerceConsts.Permissions.Loyalty.Default);
        loyalty.AddChild(eCommerceConsts.Permissions.Loyalty.View);
        loyalty.AddChild(eCommerceConsts.Permissions.Loyalty.Redeem);
        var loyaltyAdjust = loyalty.AddChild(eCommerceConsts.Permissions.Loyalty.Adjust);
        loyaltyAdjust.AddChild(eCommerceConsts.Permissions.Loyalty.AdjustApprove);
        loyalty.AddChild(eCommerceConsts.Permissions.Loyalty.Expire);

        // ---- Thông báo (`WP-22` / `NOT-001`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Notifications` + ở đây):
        // thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`.
        // 📌 9 quyền LÁ, thêm TRỰC TIẾP vào group (tên có dấu chấm là quy ước, không cần node cha).
        // 🔒 `Reports.View` **KHÔNG** có: endpoint `reports/summary` đã hoãn (`D-255`).
        group.AddPermission(eCommerceConsts.Permissions.Notifications.TemplatesView);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.TemplatesManage);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.TemplatesPublish);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.QueueCreate);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.QueueView);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.QueueCancel);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.QueueRetry);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.BatchesCreate);
        group.AddPermission(eCommerceConsts.Permissions.Notifications.BatchesApprove);

        // ---- Vận chuyển (`WP-20` / `SHP-001`, lát `W20-2f-1`) ----
        // 🚨 BẮT BUỘC khai ở CẢ HAI NƠI (hằng số `eCommerceConsts.Permissions.Shipping` + ở đây): thiếu một nơi ⇒ `403` cho
        // MỌI người kể cả `admin` (`XC-004` D2/E3). 🛡️ `BatBienPhanQuyenTests.TC02b`. 8 quyền LÁ (SRS §9), thêm TRỰC TIẾP vào group.
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsCreate);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsCancel);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CarriersView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CarriersManage);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.RatesView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.RatesManage);

        // SHP-002 (WP-21, lát `W21-2e`, SRS §9): 7 quyền LÁ mới (hai nơi — hằng số + ở đây; thiếu một nơi ⇒ `403` cho mọi người).
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsReconcile);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.ShipmentsOverride);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.DiscrepanciesView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.StatusMappingsView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.StatusMappingsManage);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.StatusMappingsApprove);

        // SHP-003 (WP-28, lát `W28-2b1`, SRS §9): 5 quyền LÁ COD (hai nơi như trên).
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CodView);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CodAdjust);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CodApprove);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CodReconcile);
        group.AddPermission(eCommerceConsts.Permissions.Shipping.CodCloseUnknown);
    }
}

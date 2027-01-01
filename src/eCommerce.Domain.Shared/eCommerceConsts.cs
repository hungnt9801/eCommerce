namespace eCommerce;

/// <summary>
/// Tên permission, tên policy và mã lỗi dùng chung.
/// Permission của ABP cần khai báo tập trung để UI/role đọc được.
/// </summary>
public static class eCommerceConsts
{
    public const string DbTablePrefix = "App";
    public const string? DbSchema = null;

    /// <summary>Tên connection string mặc định (xem appsettings.json).</summary>
    public const string DefaultConnectionStringName = "Default";

    public static class Permissions
    {
        public const string GroupName = "eCommerce";

        public static class Products
        {
            public const string Default = GroupName + ".Products";
            /// <summary>Xem danh mục sản phẩm (`CAT-001` D10 — F9: trước đây **thiếu**, dẫn tới không phân biệt được người chỉ-đọc).</summary>
            public const string View = Default + ".View";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
            /// <summary>
            /// Bật/tắt hiển thị sản phẩm (`CAT-001` D10 — F9).
            /// 🚨 Tách khỏi `Edit` **có chủ ý**: publish là hành động **ra ngoài thị trường** (khách nhìn thấy),
            /// khác sửa mô tả nội bộ ⇒ quyền phải tách để giao cho vai trò khác nhau.
            /// </summary>
            public const string Publish = Default + ".Publish";

            /// <summary>
            /// 🚨 **Tải lên / sửa / xoá ảnh sản phẩm** (`CAT-003` — `Products.ManageMedia` theo §6 Hợp đồng API).
            /// 📌 **VÌ SAO TÁCH KHỎI `Edit`:** tải tệp lên là **đường vào từ Internet** — cần kiểm **nội dung nhị
            /// phân** (`ADR-13`), và là bề mặt tấn công (`XSS` lưu trữ, `DoS` dung lượng). Người *"sửa mô tả sản phẩm"*
            /// **không** đương nhiên được **đẩy tệp lên máy chủ**: hai việc có **rủi ro hoàn toàn khác nhau**.
            /// 🔒 Gộp quyền ⇒ mọi nhân viên sửa sản phẩm đều tải được tệp lên.
            /// ⚠️ Không khai ở `eCommercePermissionDefinitionProvider` ⇒ `403` cho **mọi** người (kể cả admin).
            /// </summary>
            public const string ManageMedia = Default + ".ManageMedia";
        }

        /// <summary>
        /// Quyền của **cây danh mục** (`CAT-002` §9.2). 🚨 `Move`/`Deactivate` là hành động **đổi cấu trúc
        /// hiển thị ra ngoài** (menu storefront) nên gộp vào `Edit` **có chủ ý**, tách khỏi `Create`/`Delete`.
        /// </summary>
        public static class Categories
        {
            public const string Default = GroupName + ".Categories";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
        }

        /// <summary>
        /// <summary>Quyền của **định nghĩa thuộc tính** (`CAT-002` §9.2) — gồm cả sinh tổ hợp biến thể.</summary>
        public static class CatalogAttributes
        {
            public const string Default = GroupName + ".CatalogAttributes";
            public const string Manage = Default + ".Manage";
        }

        public static class Inventory
        {
            public const string Default = GroupName + ".Inventory";
            public const string Adjust = Default + ".Adjust";

            /// <summary>🆕 `S13` — **cấp/sửa ngân sách tồn theo kênh** (`INV-003`). Quyền riêng vì nó
            /// quyết định **kênh được bán bao nhiêu**; tách khỏi `Adjust` (điều chỉnh tồn kho thật).</summary>
            public const string AllotmentManage = Default + ".Allotment.Manage";

            /// <summary>🆕 `S13` — **đóng băng / mở / nhả** ngân sách. 🔒 Nhả làm kênh **hết hàng ngay**
            /// ⇒ không gộp vào `AllotmentManage` (đặc quyền tối thiểu).</summary>
            public const string AllotmentRelease = Default + ".Allotment.Release";
        }

        public static class Channels
        {
            public const string Default = GroupName + ".Channels";
            /// <summary>Kết nối / ngắt kết nối một shop trên sàn (OAuth).</summary>
            public const string Manage = Default + ".Manage";
            /// <summary>Kích hoạt đồng bộ thủ công.</summary>
            public const string Sync = Default + ".Sync";
        }

        public static class Orders
        {
            public const string Default = GroupName + ".Orders";
            public const string Manage = Default + ".Manage";

            // 🆕 `SAL-003` §9 (24/10/2026) — 6 quyền của **state machine đơn hàng**.
            // 🚨 BẮT BUỘC khai ở **CẢ HAI NƠI** (hằng số + `eCommercePermissionDefinitionProvider`):
            // thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin` (lỗi Phase 0, `XC-004` D2/E3).
            // 📌 Tách theo **trục + hành động**: đổi trạng thái thực hiện ≠ đối soát ≠ duyệt trả ≠ huỷ.
            public const string StatusChange = Default + ".StatusChange";
            public const string ReconcileManage = Default + ".Reconciliation.Manage";
            public const string ReturnRequest = Default + ".Return.Request";
            public const string ReturnApprove = Default + ".Return.Approve";
            // `SAL-006` §9 — tách nhận hàng, xem phiếu và hoàn tay.
            public const string ReturnReceive = Default + ".Return.Receive";
            public const string ReturnView = Default + ".Return.View";
            public const string ReturnRefundManual = Default + ".Return.RefundManual";
            public const string Cancel = Default + ".Cancel";
            public const string HistoryView = Default + ".History.View";
        }

        public static class Payments
        {
            public const string Default = GroupName + ".Payments";
            public const string Refund = Default + ".Refund";
        }

        /// <summary>
        /// 🆕 `S6` — **cổng vận hành của đơn sàn** (`SAL-005` §9): đọc watermark và **hạ cờ `GapSuspected`**.
        ///
        /// 📌 **HAI QUYỀN TÁCH BIỆT CÓ CHỦ Ý:**
        /// <list type="bullet">
        ///   <item><see cref="View"/> — chỉ **đọc** trạng thái (nhân viên vận hành);</item>
        ///   <item><see cref="Reprocess"/> — **hạ cờ**, tức **khẳng định** *"đã kiểm và dữ liệu khớp"*
        ///     ⇒ ảnh hưởng **tính đúng** của danh sách cảnh báo ⇒ 🔒 **không** gán cho vai trò chỉ-xem
        ///     (`SAL-005` §9: *"thao tác này đóng cờ đối soát ⇒ ảnh hưởng tính đúng của báo cáo"*).</item>
        /// </list>
        ///
        /// 🚨 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số ở đây + `eCommercePermissionDefinitionProvider`):
        /// thiếu ở provider ⇒ ABP coi là **luôn bị từ chối** ⇒ **`403` cho MỌI người, kể cả admin**
        /// (`XC-004` D2/E3 — lỗi Phase 0). 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02/TC02b` (hai chiều).
        ///
        /// ⚠️ **Vì sao `Sales` chứ không `Orders`:** đây là **cổng NHẬN đơn sàn** (watermark/đối soát), không
        /// phải nghiệp vụ đơn nội bộ của `SAL-003`. 📌 `SAL-005` §6.2 đã cảnh báo rủi ro **hai tiền tố**
        /// (`eCommerce:Sales:*` vs `eCommerce:Order:*`) — ở **tầng permission** thì tách là **đúng**, vì hai
        /// quyền này bảo vệ **hai việc khác nhau**; còn ở **tầng mã lỗi** thì vẫn giữ một tiền tố `Marketplace`.
        /// </summary>
        public static class MarketplaceIntake
        {
            public const string Default = GroupName + ".Sales.MarketplaceIntake";
            public const string View = Default + ".View";
            public const string Reprocess = Default + ".Reprocess";
        }

        /// <summary>
        /// Quyền của module <b>Tax</b> (XC-006). Ba việc tách biệt có chủ ý:
        /// kế toán nhập liệu — kế toán trưởng duyệt — kế toán trưởng xuất Mẫu 01.
        /// </summary>
        public static class TaxClassification
        {
            public const string Default = GroupName + ".Tax.Classification";
            public const string View = Default + ".View";
            public const string Manage = Default + ".Manage";
            public const string Approve = Default + ".Approve";
            public const string Import = Default + ".Import";
            public const string ExportMau01 = Default + ".ExportMau01";
        }

        /// <summary>Đổi khung hiệu lực mức thuế suất — theo Q6 đã chốt, thuộc KẾ TOÁN TRƯỞNG, có duyệt + audit.</summary>
        public static class TaxRateSchedule
        {
            public const string Default = GroupName + ".Tax.RateSchedule";
            public const string Manage = Default + ".Manage";
        }

        /// <summary>
        /// 🚨 **`INV-003` / `REC-001` — CHÍNH SÁCH "CHO PHÉP CHỌN" + HẠN MỨC RIÊNG TỪNG KÊNH.**
        ///
        /// 📌 **VÌ SAO CẦN PERMISSION RIÊNG (không mượn `Inventory.Adjust`):** hạn mức phân bổ **không phải**
        /// nghiệp vụ kho (`Adjust` = sửa tồn) và **không phải** cấu hình hạ tầng (nhóm `SettingManagement`).
        /// Đây là **quyết định kinh doanh** (*"kênh nào được bán bao nhiêu"*) ⇒ người được cấp quyền sửa tồn
        /// **không đương nhiên** được đổi trần bán của kênh (bài học `0040`/`0042`: mã/quyền đúng kỹ thuật
        /// nhưng **sai nghiệp vụ** ⇒ người nhận **chỉ dẫn sai**).
        ///
        /// ⚠️ **THIẾU ĐỊNH NGHĨA ⇒ `403` CHO MỌI NGƯỜI** (kể cả `admin`) — đúng lỗi `F-403`/`XC-004` D2.
        /// Vì vậy hằng số ở đây **phải** được khai trong `eCommercePermissionDefinitionProvider`.
        /// </summary>
        public static class ChannelLimits
        {
            /// <summary>Xem hạn mức theo kênh + chính sách đang áp.</summary>
            public const string Default = GroupName + ".ChannelLimits";

            /// <summary>Thêm/sửa/xoá hạn mức theo kênh và đổi chính sách (`Inv.ChannelLimit.*`, `Recon.*`).</summary>
            public const string Manage = Default + ".Manage";
        }

        /// <summary>
        /// 🆕 `S7` — **XÁC NHẬN LỆCH ĐỐI SOÁT TỒN KHO** (`REC-001` · quyết định chủ dự án `Q5` = **A**, 17/10/2026).
        ///
        /// 🔒 **VÌ SAO PHẢI LÀ QUYỀN RIÊNG (không mượn `Inventory.Default` hay `.Manage`):** *xác nhận lệch*
        /// = **đóng một cảnh báo về chênh lệch tài sản** và ghi tên người chịu trách nhiệm. 📌 Người trực kho
        /// **phát hiện** lệch (`Inventory.Default`, đủ để xem + đánh dấu từng dòng) **không đương nhiên** được
        /// **đóng cảnh báo của cả lượt** — việc đó làm cảnh báo **biến mất** khỏi danh sách cần xem, tức là
        /// **xoá tín hiệu** mà cả feature sinh ra để tạo. Cùng nguyên tắc đặc quyền tối thiểu với
        /// `MarketplaceIntake.Reprocess` (`S6`) và `Customers.ManageGroups` (`S3`).
        ///
        /// 🚨 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này **và** `eCommercePermissionDefinitionProvider`):
        /// thiếu ở provider ⇒ ABP coi là **luôn bị từ chối** ⇒ `403` cho **MỌI người, kể cả admin**
        /// (`XC-004` D2/E3). 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02`/`TC02b` (**hai chiều**).
        /// ⚠️ Và: thêm permission vào provider **KHÔNG** tự cấp cho role `admin` — phải chạy `DbMigrator`
        /// (bài học đo được ở `S6`: `AbpPermissionGrants` **58 → 61**), nếu không thì `403` **dù mã đúng**.
        /// </summary>
        public static class Reconciliation
        {
            /// <summary>Xác nhận một lượt đang chờ xác nhận (`VuotCanXacNhan`) ⇒ đóng cảnh báo + audit.</summary>
            public const string Confirm = GroupName + ".Reconciliation.Confirm";
        }

        /// <summary>
        /// 🚨 **`CUS-001` — HỒ SƠ KHÁCH HÀNG.**
        ///
        /// 📌 **VÌ SAO TÁCH `View` VÀ `Manage` (không gộp một quyền):** hồ sơ khách là **dữ liệu CÁ NHÂN**
        /// (Luật BV dữ liệu cá nhân **91/2025/QH15**). Người **đọc** để chăm sóc khách (**CSKH**) **không**
        /// đương nhiên được **chặn/gỡ chặn/nâng cấp** hồ sơ (đổi quyền mua hàng + đổi chủ sở hữu) —
        /// hai việc có **mức rủi ro khác hẳn nhau**.
        /// 🔒 `Manage` còn là quyền **bắt buộc** cho `Chan`/`MoChan` (`ADR-04`: cần lý do + người chịu trách nhiệm).
        /// ⚠️ **THIẾU ĐỊNH NGHĨA ⇒ `403` CHO MỌI NGƯỜI** (kể cả `admin`) — đúng lỗi `F-403`/`XC-004` D2.
        /// </summary>
        /// <summary>
        /// 🔐 **QUYỀN VẬN HÀNH** (`XC-002`) — đọc và xử lý **hàng đợi thư chết**.
        /// 📌 **VÌ SAO TÁCH KHỎI `Inventory`:** người trực vận hành sự kiện hỏng **không nhất thiết** có quyền
        /// sửa tồn kho. 🔒 Nếu gộp, ta buộc phải **cấp quyền sửa kho** cho người chỉ cần **đọc DLQ** — mà DLQ
        /// chứa **payload sự kiện** (dữ liệu đơn hàng, mã shop) ⇒ đó là **mở rộng quyền không cần thiết**
        /// (nguyên tắc **đặc quyền tối thiểu**).
        /// </summary>
        public static class Operations
        {
            public const string Default = GroupName + ".Operations";

            /// <summary>Đọc + đánh dấu đã xử lý một dòng DLQ. 📌 Tách riêng khỏi `Default` khi nào có nhu cầu
            /// *"chỉ xem, không sửa"* — hiện **chưa** cần, nên **không** thêm (tránh quyền **chết**).</summary>
            public const string DeadLetters = Default + ".DeadLetters";

            /// <summary>
            /// 🚨 **PHÁT LẠI MỘT DÒNG DLQ LÊN BUS** (`S16b`) — tên đầy đủ `eCommerce.Operations.DeadLetters.Replay`.
            ///
            /// 🔑 **VÌ SAO PHẢI TÁCH KHỎI QUYỀN ĐỌC `DeadLetters`:** đọc DLQ là **xem bằng chứng**; phát lại là
            /// **gửi lại một sự kiện vào hệ thống** — nó có thể **ghi dữ liệu** (tạo/đổi đơn, sổ cái, tiền) và
            /// có thể **hỏng lại** rồi sinh DLQ mới. 📌 Gộp hai việc vào một quyền nghĩa là **ai xem được DLQ
            /// cũng gửi lại được** — đúng kiểu mở quyền không cần thiết mà `XC-004` cấm.
            ///
            /// 🔒 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này **và** `eCommercePermissionDefinitionProvider`):
            /// thiếu một nơi ⇒ permission **luôn bị từ chối** ⇒ `403` cho **mọi người** kể cả `admin`
            /// (`XC-004` **D2**; 🛡️ lưới an toàn `BatBienPhanQuyenTests.TC02b`).
            /// ➕ Phải có trong danh sách `quyenPhaiCon` của `tools/kiem-db.ps1` và **chạy `DbMigrator`** để
            /// seed grant cho role `admin`.
            /// </summary>
            public const string DeadLettersReplay = DeadLetters + ".Replay";
        }

        public static class Customers
        {
            /// <summary>Xem hồ sơ khách (đã có kiểm PII khi log — `ADR-11`).</summary>
            public const string Default = GroupName + ".Customers";

            /// <summary>Tạo/nâng cấp/chặn/gỡ chặn hồ sơ khách.</summary>
            public const string Manage = Default + ".Manage";

            /// <summary>
            /// 🚨 **QUẢN TRỊ NHÓM KHÁCH** (`CUS-001` `ADR-09` — `S3`).
            ///
            /// 🔑 **VÌ SAO TÁCH RIÊNG KHỎI `Manage` (không phải "thêm cho đủ"):** nhóm khách là **ĐẦU VÀO CỦA
            /// BẢNG GIÁ** (`PRC-001` Q5) ⇒ sửa nhóm là sửa **giá bán cho cả một tập khách**, không phải sửa
            /// *"thông tin liên hệ của một người"*. 📌 Người trực CSKH cần `Manage` (chặn khách chây nợ) **không**
            /// đương nhiên được đổi thứ **ảnh hưởng doanh thu**. Đây là **đặc quyền tối thiểu**, cùng lý do
            /// `Addresses.Manage` tách khỏi `Addresses.ManageBook`.
            ///
            /// 🔒 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này **và** `eCommercePermissionDefinitionProvider`):
            /// thiếu một nơi ⇒ permission **luôn bị từ chối** ⇒ `403` cho **mọi người** kể cả `admin`
            /// (`XC-004` **D2**; 🛡️ lưới an toàn `BatBienPhanQuyenTests.TC02b`).
            /// </summary>
            public const string ManageGroups = Default + ".ManageGroups";
        }

        /// <summary>
        /// 🆕 **`WP-07` — CẤU HÌNH TỔ CHỨC** (cửa hàng · phòng ban · nhân viên · **phạm vi dữ liệu**).
        ///
        /// 🔒 **VÌ SAO TÁCH KHỎI `Customers.Manage` (không phải "thêm cho đủ"):** đổi **phạm vi dữ liệu**
        /// là đổi *ai thấy dữ liệu của ai* — một thay đổi **phân quyền**, không phải sửa hồ sơ khách. 📌 Nếu
        /// gộp vào `Customers.Manage` thì người trực CSKH (cần chặn khách chây nợ) **cũng** nới được phạm vi
        /// dữ liệu của chính mình ⇒ **leo thang quyền im lặng** (cùng lý do `Orders.Cancel` tách khỏi
        /// `Orders.StatusChange`, D-40).
        ///
        /// 🚨 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này **và** `eCommercePermissionDefinitionProvider`):
        /// thiếu một nơi ⇒ permission **luôn bị từ chối** ⇒ `403` cho **mọi người** kể cả `admin`
        /// (`XC-004` D2/E3; 🛡️ lưới an toàn `BatBienPhanQuyenTests.TC02b`).
        /// 📌 Và thêm permission **KHÔNG** tự cấp cho role `admin` — phải chạy `DbMigrator`.
        /// </summary>
        public static class Settings
        {
            /// <summary>Xem cấu hình tổ chức (cửa hàng/phòng ban/nhân viên/phạm vi dữ liệu).</summary>
            public const string Default = GroupName + ".Settings";

            /// <summary>Tạo/sửa cấu hình tổ chức **và đổi phạm vi dữ liệu** — quyền **riêng**.</summary>
            public const string Manage = Default + ".Manage";
        }

        /// <summary>
        /// 🆕 **`WP-06` — QUYỀN CỦA QUẦY BÁN LẺ (POS)**.
        ///
        /// 📌 **VÌ SAO TÁCH 4 QUYỀN, KHÔNG GỘP MỘT:**
        /// <list type="bullet">
        ///   <item><see cref="Sell"/> — bán (tạo hoá đơn, đẩy tồn kho + ghi tiền);</item>
        ///   <item><see cref="Void"/> — **huỷ** hoá đơn: đảo tồn **và** đảo tiền ⇒ ảnh hưởng **doanh thu đã ghi**
        ///     ⇒ không gán cho mọi thu ngân (đặc quyền tối thiểu, cùng lý do `Orders.Cancel` tách khỏi
        ///     `Orders.StatusChange`);</item>
        ///   <item><see cref="SessionManage"/> — **mở/kết ca**: chốt số tiền mặt **bàn giao thực tế** và
        ///     **chênh lệch** — đây là **biên bản tiền**, không phải thao tác bán;</item>
        ///   <item><see cref="Return"/> — **trả hàng**: nhập lại kho + đảo công nợ/điểm.</item>
        /// </list>
        /// 🚨 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này + `eCommercePermissionDefinitionProvider`):
        /// thiếu một nơi ⇒ ABP coi là **luôn bị từ chối** ⇒ **`403` cho MỌI người kể cả `admin`**
        /// (`XC-004` D2/E3). 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02/TC02b` (hai chiều).
        /// 📌 Và: thêm permission **KHÔNG** tự cấp cho role `admin` — phải chạy `DbMigrator`.
        /// </summary>
        public static class Pos
        {
            /// <summary>Xem DS hoá đơn / chi tiết hoá đơn / ca (quyền **đọc**).</summary>
            public const string Default = GroupName + ".Pos";

            /// <summary>Tạo hoá đơn bán lẻ (bán tại quầy).</summary>
            public const string Sell = Default + ".Sell";

            /// <summary>Huỷ hoá đơn (đảo tồn + đảo tiền/điểm) — quyền **riêng**.</summary>
            public const string Void = Default + ".Void";

            /// <summary>Mở ca / kết ca (biên bản tiền mặt + chênh lệch).</summary>
            public const string SessionManage = Default + ".Session.Manage";

            /// <summary>Tạo phiếu trả hàng từ hoá đơn bán lẻ.</summary>
            public const string Return = Default + ".Return";
        }

        /// <summary>
        /// 🆕 **`WP-08` — QUYỀN CỦA BÁO CÁO**.
        ///
        /// 📌 **VÌ SAO TÁCH 2 QUYỀN, KHÔNG GỘP MỘT:** <see cref="Default"/> là **đọc** số liệu (mọi nhân viên
        /// văn phòng cần); <see cref="Aggregate"/> là **ghi read-model** — chạy lại một khoảng sẽ **xoá và ghi
        /// lại** số liệu của kỳ đó (nếu chọn sai khoảng thì báo cáo của kỳ khác **đổi số**). Gộp lại nghĩa là
        /// người chỉ cần xem báo cáo lại có quyền **viết lại** số liệu, và không ai truy được ai đã làm.
        ///
        /// 🚨 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này + `eCommercePermissionDefinitionProvider`): thiếu một
        /// nơi ⇒ ABP coi là **luôn bị từ chối** ⇒ **`403` cho MỌI người kể cả `admin`** (`XC-004` D2/E3).
        /// 🛡️ Lưới an toàn: `BatBienPhanQuyenTests.TC02/TC02b`.
        /// 📌 Thêm permission **KHÔNG** tự cấp cho role `admin` — phải chạy `DbMigrator`.
        /// </summary>
        public static class Reports
        {
            /// <summary>Xem Dashboard + các báo cáo (quyền **đọc**).</summary>
            public const string Default = GroupName + ".Reports";

            /// <summary>Chạy tổng hợp / backfill read-model (quyền **ghi**, tách riêng).</summary>
            public const string Aggregate = Default + ".Aggregate";

            // 🆕 `WP-26` (`D-270`) — 4 quyền hẹp dưới `Reports.Default`, chỉ cấp role `admin` cấp tenant.
            // 🔒 Mỗi quyền ứng với một thao tác ảnh hưởng số liệu **đã chốt** — không gộp vào `Default`.

            /// <summary>Rebuild / chạy tiếp một lượt tổng hợp (ghi read-model theo khoảng).</summary>
            public const string Rebuild = Default + ".Rebuild";

            /// <summary>Chốt kỳ kế toán (khoá số liệu đã phát hành).</summary>
            public const string PeriodClose = Default + ".PeriodClose";

            /// <summary>Mở lại kỳ đã chốt (mở đường ghi lại khoảng đã chốt — cần lý do ≥ 20 ký tự).</summary>
            public const string PeriodReopen = Default + ".PeriodReopen";

            /// <summary>Chạy đối chiếu nguồn ↔ read-model (lộ lệch, KHÔNG sửa số).</summary>
            public const string Reconcile = Default + ".Reconcile";

            /// <summary>Xem lãi gộp (`D-568`). Tách riêng vì số này để lộ giá vốn.</summary>
            public const string GrossMargin = Default + ".GrossMargin";

            /// <summary>Xem tồn kho luân chuyển (`REP-003`, `D-575` (2)): số lượng, vòng quay, ngày tồn; không có giá vốn.</summary>
            public const string InventoryTurnover = Default + ".InventoryTurnover";

            /// <summary>Xem hiệu suất kênh (`REP-003`, `D-575` (2)); không có lãi gộp.</summary>
            public const string ChannelPerformance = Default + ".ChannelPerformance";

            /// <summary>So read-model với nguồn, chỉ đọc (`D-184`, `D-575` (2)). Không kèm quyền rebuild hay đối chiếu.</summary>
            public const string DriftInspect = Default + ".DriftInspect";

            /// <summary>Xuất tệp báo cáo ở máy chủ (`REP-003`); cột giá vốn, lãi gộp còn đòi `GrossMargin`.</summary>
            public const string Export = Default + ".Export";
        }

        /// <summary>
        /// 🆕 **KHUYẾN MÃI** (`PRO-002` §7 / `D-270` mẫu quyền hẹp) — khai **CẢ HAI NƠI** (hằng số này +
        /// `eCommercePermissionDefinitionProvider`): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`.
        /// 🛡️ Lưới an toàn: `BatBienPhanQuyenTests`.
        /// 🔒 `Approve` tách khỏi `Manage` (`D-150`): người dựng cây **không** tự duyệt (`SetStatusAsync → Approved`
        /// ⇒ `0006`). `Import` tách riêng vì import bảng chi phí rule.
        /// </summary>
        public static class Promotions
        {
            /// <summary>Quyền gốc (nhóm) của module khuyến mãi.</summary>
            public const string Default = GroupName + ".Promotions";

            /// <summary>Xem + đánh giá + kiểm mã + đọc sổ lượt (không side effect).</summary>
            public const string View = Default + ".View";

            /// <summary>Tạo · lưu cây · đổi trạng thái thủ công (KHÔNG được tự duyệt).</summary>
            public const string Manage = Default + ".Manage";

            /// <summary>Duyệt cây (`Draft → Approved`) — tách người dựng ≠ người duyệt.</summary>
            public const string Approve = Default + ".Approve";

            /// <summary>Import bảng chi phí rule (`Import:{tenantId}:{sha256}`).</summary>
            public const string Import = Default + ".Import";

            // ── 3 quyền hẹp của `PRO-001` (`W25-2`, `D-299`) — rủi ro tiền, tách khỏi `.Manage` (`CR-10`). ──

            /// <summary>Sinh lô mã (`GenerateAsync`).</summary>
            public const string VoucherGenerate = Default + ".Voucher.Generate";

            /// <summary>Phát hành/thu hồi mã (`IssueAsync`/`RevokeAsync`).</summary>
            public const string VoucherPublish = Default + ".Voucher.Publish";

            /// <summary>Ngoại lệ duy nhất `BR-18`: đổi `MaxUsage` (`OverrideLimitAsync`).</summary>
            public const string VoucherOverrideLimit = Default + ".Voucher.OverrideLimit";
        }

        /// <summary>
        /// 🆕 **ĐIỂM THƯỞNG** (`LOY-001` §9, `LOY-001-arch` §3.5, `W31-2c`) — khai **CẢ HAI NƠI** (hằng số này +
        /// `eCommercePermissionDefinitionProvider`): thiếu một nơi ⇒ `403` cho MỌI người kể cả `admin`
        /// (`XC-004` D2/E3; 🛡️ `BatBienPhanQuyenTests.TC02b`). Side mặc định `Both`.
        /// 🔒 Điều chỉnh điểm = thay đổi giá trị tài sản ⇒ `Adjust` hẹp nhất, `Adjust.Approve` tách người tạo ≠ người duyệt (`D-114` P1).
        /// </summary>
        public static class Loyalty
        {
            /// <summary>Quyền gốc (nhóm) của module điểm thưởng.</summary>
            public const string Default = GroupName + ".Loyalty";

            /// <summary>Xem số dư · lịch sử · `preview` · đối soát (không side effect).</summary>
            public const string View = Default + ".View";

            /// <summary>`redeem`/`void` — chỉ hệ thống (Sales, `client_credentials` scope hẹp); **không** gán cho khách.</summary>
            public const string Redeem = Default + ".Redeem";

            /// <summary>Tạo yêu cầu điều chỉnh điểm + xem danh sách yêu cầu (`GET adjustments`, `D-493`).</summary>
            public const string Adjust = Default + ".Adjust";

            /// <summary>Duyệt / từ chối yêu cầu điều chỉnh (`Loyalty:AdjustApprovalRequireDifferentUser` ⇒ người duyệt ≠ người tạo).</summary>
            public const string AdjustApprove = Adjust + ".Approve";

            /// <summary>Job hết hạn (`client_credentials` của job) — **cấm** gán cho người.</summary>
            public const string Expire = Default + ".Expire";
        }

        /// <summary>
        /// 🚨 **SỔ ĐỊA CHỈ** (`ADDR-004` phần B — `S2`, 18/10/2026).
        ///
        /// 🔒 **BẮT BUỘC khai ở CẢ HAI NƠI** (hằng số này **và** `eCommercePermissionDefinitionProvider`):
        /// thiếu một nơi ⇒ ABP coi permission là **luôn bị từ chối** ⇒ `403` cho **MỌI người** kể cả `admin`
        /// (`XC-004` **D2**; 🛡️ lưới an toàn `BatBienPhanQuyenTests.TC02b`) — đây là lỗi **im lặng** vì
        /// build, migration và unit test khác đều **xanh**.
        ///
        /// 🔑 **BA mức đặc quyền, không phải một** — vì ba thao tác ảnh hưởng **phạm vi khác nhau**:
        ///   • `Manage` — sửa **`Address` dùng chung trong tenant** ⇒ ảnh hưởng **khách KHÁC** (mức cao nhất);
        ///   • `ManageBook` — chỉ sửa **sổ của MỘT khách** ⇒ mức thấp hơn hẳn;
        ///   • `Verify` — **xác minh** địa chỉ (cần căn cứ): *người xác minh ≠ người nhập* (cùng nguyên tắc
        ///     `CarrierMappingStatus.DaXacMinh`).
        /// </summary>
        public static class Addresses
        {
            /// <summary>Xem địa chỉ + sổ địa chỉ (theo khuôn `Customers.Default`).</summary>
            public const string Default = GroupName + ".Addresses";

            /// <summary>Tạo/chuẩn hoá/xác minh **`Address` dùng chung** — 🔑 ảnh hưởng khách khác.</summary>
            public const string Manage = Default + ".Manage";

            /// <summary>Thêm/đặt mặc định/gỡ địa chỉ **trong sổ của một khách**.</summary>
            public const string ManageBook = Default + ".ManageBook";

            /// <summary>Xác minh địa chỉ (bắt buộc căn cứ) — tách khỏi `Manage`.</summary>
            public const string Verify = Default + ".Verify";

            /// <summary>
            /// 🆕 `WP-18` (`D-238`) — **NẠP DANH MỤC ĐVHC** (`ImportDatasetAsync`). Side **`Host`**.
            /// 🔒 Không dùng lại `Manage` của `ADDR-004` (nghĩa là "sửa `Address` dùng chung"): người được
            /// sửa địa chỉ dùng chung **không** đương nhiên được thay danh mục địa lý toàn hệ thống.
            /// 📌 Khai **cả hai nơi** (hằng số + `eCommercePermissionDefinitionProvider`).
            /// </summary>
            public const string CatalogImport = Default + ".Catalog.Import";

            /// <summary>
            /// 🆕 `WP-18` (`ADDR-002`, `D-85`) — **XÁC MINH ánh xạ mã địa chỉ hãng** (`XacMinhAsync`).
            /// Side **`Host`** (`D-92` ④): ánh xạ là dữ liệu **dùng chung ở host** (`TenantId = NULL`);
            /// xác minh một ánh xạ **mở khoá vận đơn cho cả hệ thống** ⇒ không giao cho người dùng tenant.
            /// 🔒 Không tái dùng `Addresses.Verify` (xác minh **địa chỉ của khách** ≠ xác minh ánh xạ mã hãng).
            /// 📌 Khai **cả hai nơi** (hằng số + `eCommercePermissionDefinitionProvider`) — thiếu một nơi
            /// ⇒ `403` cho **mọi** người kể cả `admin` (`XC-004` D2).
            /// </summary>
            public const string CarrierMappingVerify = Default + ".CarrierMapping.Verify";

            /// <summary>
            /// 🆕 `WP-19` (`ADDR-003`) — **nạp file ánh xạ ĐVHC cũ → mới** (`ImportUnitMappingsAsync`). Side
            /// **`Host`**: ánh xạ là dữ liệu dùng chung ở host (`D-92`), đổi nó kéo theo soát lại địa chỉ mọi tenant.
            /// </summary>
            public const string UnitMappingImport = Default + ".UnitMapping.Import";

            /// <summary>
            /// 🆕 `WP-19` (`ADDR-003`, `D-461`) — **xem** dòng ánh xạ và các lô đã nạp (chỉ đọc). Side **`Host`**.
            /// </summary>
            public const string MappingView = Default + ".Mapping.View";

            /// <summary>🆕 `WP-19` (`ADDR-003`) — **chuẩn hoá một địa chỉ** (`NormalizeAsync`, dữ liệu tenant).</summary>
            public const string NormalizationExecute = Default + ".Normalization.Execute";

            /// <summary>🆕 `WP-19` (`ADDR-003`) — **hàng đợi xác nhận**: xem, xác nhận, từ chối ca mơ hồ (CSKH, `D-99`).</summary>
            public const string NormalizationReview = Default + ".Normalization.Review";
        }

        /// <summary>
        /// 🆕 `WP-22` (`NOT-001`) — quyền của miền **thông báo**. Tiền tố tên `eCommerce.Notification.*`
        /// (`D-197` ⑥). 🔒 `Reports.View` **KHÔNG** khai: endpoint `reports/summary` đã **hoãn** (`D-255`) —
        /// quyền không có endpoint là hợp đồng chết. **9** quyền dùng thật, khai **một chỗ** ở đây và
        /// định nghĩa ở `eCommercePermissionDefinitionProvider` (thiếu một nơi ⇒ `403` cho mọi người).
        /// </summary>
        public static class Notifications
        {
            public const string TemplatesView = GroupName + ".Notification.Templates.View";
            public const string TemplatesManage = GroupName + ".Notification.Templates.Manage";
            public const string TemplatesPublish = GroupName + ".Notification.Templates.Publish";
            public const string QueueCreate = GroupName + ".Notification.Queue.Create";
            public const string QueueView = GroupName + ".Notification.Queue.View";
            public const string QueueCancel = GroupName + ".Notification.Queue.Cancel";
            public const string QueueRetry = GroupName + ".Notification.Queue.Retry";
            public const string BatchesCreate = GroupName + ".Notification.Batches.Create";
            public const string BatchesApprove = GroupName + ".Notification.Batches.Approve";
        }

        /// <summary>
        /// 🆕 `WP-20` (`SHP-001` §9, `SHP-001-arch` §3.7, lát `W20-2f-1`) — quyền của miền **vận chuyển** `eCommerce.Shipping.*`.
        /// 🚨 BẮT BUỘC khai ở **CẢ HAI NƠI** (hằng số này + `eCommercePermissionDefinitionProvider`): thiếu một nơi ⇒ `403` cho MỌI người
        /// kể cả `admin` (`XC-004` D2/E3; 🛡️ `BatBienPhanQuyenTests.TC02b`). 8 quyền LÁ (khuôn `Notifications`), mỗi quyền một method của
        /// `IShipmentAppService` (SRS §9). `Estimate`/`Carriers.*`/`Rates.*` dùng ở lát `W20-2g` — khai sẵn ở đây để SRS §9 có đủ 8 hằng.
        /// </summary>
        public static class Shipping
        {
            /// <summary>Xem vận đơn + nhật ký gọi hãng (`GetAsync`/`GetListAsync`/`GetCreateAttemptsAsync`; dùng chung `SHP-002`).</summary>
            public const string ShipmentsView = GroupName + ".Shipping.Shipments.View";

            /// <summary>Ước tính phí (đơn/giỏ) — không side effect, có quota hãng.</summary>
            public const string ShipmentsEstimate = GroupName + ".Shipping.Shipments.Estimate";

            /// <summary>⭐ Tạo vận đơn — có hệ quả tài chính (phí thật) + gọi hãng ⇒ audit.</summary>
            public const string ShipmentsCreate = GroupName + ".Shipping.Shipments.Create";

            /// <summary>Huỷ vận đơn trước khi hãng lấy hàng — bắt buộc `reason` + audit.</summary>
            public const string ShipmentsCancel = GroupName + ".Shipping.Shipments.Cancel";

            public const string CarriersView = GroupName + ".Shipping.Carriers.View";
            public const string CarriersManage = GroupName + ".Shipping.Carriers.Manage";
            public const string RatesView = GroupName + ".Shipping.Rates.View";
            public const string RatesManage = GroupName + ".Shipping.Rates.Manage";

            // ── SHP-002 (WP-21, lát `W21-2e`, SRS §9) — 7 quyền LÁ mới; `Shipments.View` dùng chung cho `GetEventsAsync`. ──

            /// <summary>Đối soát NGAY một vận đơn (`TriggerReconcileAsync`) — gọi API hãng ⇒ có quota.</summary>
            public const string ShipmentsReconcile = GroupName + ".Shipping.Shipments.Reconcile";

            /// <summary>Sửa tay trạng thái KHÔNG ảnh hưởng tiền (`OverrideStatusAsync`) — bắt buộc `Reason` + audit.</summary>
            public const string ShipmentsOverride = GroupName + ".Shipping.Shipments.Override";

            public const string DiscrepanciesView = GroupName + ".Shipping.Discrepancies.View";
            public const string DiscrepanciesResolve = GroupName + ".Shipping.Discrepancies.Resolve";
            public const string StatusMappingsView = GroupName + ".Shipping.StatusMappings.View";
            public const string StatusMappingsManage = GroupName + ".Shipping.StatusMappings.Manage";

            /// <summary>⭐ Duyệt bật "xác nhận cuối" của ánh xạ (ảnh hưởng tiền — BR-004) + audit.</summary>
            public const string StatusMappingsApprove = GroupName + ".Shipping.StatusMappings.Approve";

            // ── SHP-003 (WP-28, lát `W28-2b1`, SRS §9) — 5 quyền LÁ về tiền thu hộ (COD). ──

            /// <summary>Xem COD hiện hành và các yêu cầu đổi COD.</summary>
            public const string CodView = GroupName + ".Shipping.Cod.View";

            /// <summary>⭐ Yêu cầu đổi COD và nhập OTP — sửa tiền ⇒ bắt buộc `Reason` + audit.</summary>
            public const string CodAdjust = GroupName + ".Shipping.Cod.Adjust";

            /// <summary>⭐ Duyệt/từ chối yêu cầu đổi COD (vượt ngưỡng, Setting trống, hoặc về `0`) + audit.</summary>
            public const string CodApprove = GroupName + ".Shipping.Cod.Approve";

            /// <summary>Đối soát COD NGAY một vận đơn — gọi API hãng ⇒ có quota.</summary>
            public const string CodReconcile = GroupName + ".Shipping.Cod.Reconcile";

            /// <summary>⭐ Kế toán đóng tay yêu cầu `Unknown` (`D-562`) — quyền riêng, `Discrepancies.Resolve` KHÔNG mở được.</summary>
            public const string CodCloseUnknown = GroupName + ".Shipping.Cod.CloseUnknown";
        }
    }

    /// <summary>
    /// Giới hạn độ dài của miền **Catalog** — đặt ở `Domain.Shared` để **entity VÀ DTO dùng CHUNG một nguồn**
    /// (`CAT-001` D11). ⚠️ Tầng `Application.Contracts` **không** được tham chiếu `Domain` (layering) ⇒
    /// nếu để hằng số trong entity thì DTO buộc phải **chép lại số** ⇒ hai nguồn sự thật, lệch lúc nào không biết.
    /// </summary>
    public static class CatalogLimits
    {
        /// <summary>Độ dài tối đa của mã sản phẩm (`Code`) — khớp `HasMaxLength(64)` ở DbContext.</summary>
        public const int MaToiDa = 64;

        /// <summary>Độ dài tối đa của SKU — khớp `HasMaxLength(64)` ở DbContext.</summary>
        public const int SkuToiDa = 64;

        // ── WP-03 (02/11/2026) — ĐƠN VỊ TÍNH / BARCODE (`03 §3.1`) ────────────────────────────────
        // 📌 Đặt ở `Domain.Shared` (không phải trong entity) vì **DTO ở `Application.Contracts` cũng cần** —
        // tầng đó **không** được tham chiếu `Domain` (layering). Bài học `CAT-003` §20.3 đã trả giá 2 lần.

        /// <summary>Độ dài tối đa của tên ĐVT — khớp `HasMaxLength(64)` ở DbContext (`ProductUnit.Name`).</summary>
        public const int DonViTinhTenToiDa = 64;

        /// <summary>Độ dài tối đa của barcode — khớp `HasMaxLength(64)` ở DbContext (`ProductUnit.Barcode`).</summary>
        public const int BarcodeToiDa = 64;

        // ── ẢNH SẢN PHẨM (`CAT-003`) ──────────────────────────────────────────────────────────────
        // 📌 Đặt Ở ĐÂY (không ở entity `ProductMedia`) vì **`Application.Contracts` KHÔNG được tham chiếu
        // `Domain`** ⇒ DTO không đọc được hằng số trong entity. ⚠️ Đã **vấp thật** khi viết
        // `ProductMediaDtos.cs`: `using eCommerce.Catalog;` rồi dùng `ProductMedia.DoDaiAltToiDa`
        // ⇒ **4 lỗi `CS0103`** — kiến trúc đã chặn đúng, và thông báo lỗi chỉ thẳng ra chỗ sai.

        /// <summary>Độ dài tối đa của `Alt` — khớp `HasMaxLength(512)` ở DbContext (`ProductMedia`).</summary>
        public const int AltAnhToiDa = 512;

        /// <summary>Độ dài tối đa của khoá lưu trữ — khớp `HasMaxLength(512)` ở DbContext (`ProductMedia`).</summary>
        public const int KhoaLuuTruToiDa = 512;

        /// <summary>
        /// 🚨 **TRẦN DUNG LƯỢNG MỘT TỆP ẢNH = 10 MB** (`NFR-CAT-003-003`).
        ///
        /// 📌 **VÌ SAO PHẢI KIỂM TRƯỚC KHI ĐỌC HẾT TỆP (không phải "kiểm sau cho tiện"):** người dùng có thể
        /// gửi tệp **vài GB**. Đọc hết vào bộ nhớ để rồi phát hiện vượt trần là **tự làm mất dịch vụ**
        /// (đúng họ lỗi `DoS`; `CAT-003` §E6 ghi rõ: *"không đọc hết luồng; chặn theo `Content-Length` trước"*).
        /// 🔒 Vì vậy ở đường HTTP **phải** kiểm `Content-Length` + `IFormFile.Length` **TRƯỚC**, rồi mới đọc.
        ///
        /// 📌 Vì sao **10 MB**: ảnh máy ảnh/điện thoại hiện nay thường **3–8 MB**; trần 1 MB sẽ chặn **ảnh gốc
        /// hợp lệ** (buộc nhân viên tự nén — việc họ **không** làm, và ta nhận được ảnh nén kém), còn trần
        /// 100 MB cho một request **chiếm** băng thông + RAM gấp **10 lần** mà **không** có ích lợi nào.
        /// </summary>
        public const long AnhToiDaByte = 10L * 1024 * 1024;

        /// <summary>
        /// 🚨 **TRẦN SỐ ẢNH MỖI SẢN PHẨM = 50** (`NFR-CAT-003-004`) — vượt ⇒ mã `0204` **và `0` dòng ghi**.
        ///
        /// 📌 **VÌ SAO PHẢI CÓ TRẦN (không phải "cứ cho thêm"):** mỗi ảnh là **dung lượng lưu trữ trả tiền**
        /// + **băng thông** mỗi lần khách xem. Không trần thì một script lỗi (hoặc bấm nhầm nhiều lần) đẩy
        /// **hàng nghìn** ảnh vào một sản phẩm — hoá đơn tăng, và **không có gì chặn**.
        /// 🔒 Kiểm **TRƯỚC khi ghi tệp** ⇒ vượt trần thì **không** để lại **tệp mồ côi** (tệp có thật trong kho
        /// nhưng **không** dòng DB nào trỏ tới ⇒ **không ai biết để dọn**).
        /// </summary>
        public const int SoAnhToiDaMoiSanPham = 50;

        // ── HIỂN THỊ THEO KÊNH (`CAT-003` `ADR-08`) ───────────────────────────────────────────────
        // 📌 Đặt Ở ĐÂY (không ở entity `ProductChannelVisibility`) vì **`Application.Contracts` KHÔNG được
        // tham chiếu `Domain`** ⇒ DTO không đọc được hằng số trong entity. ⚠️ Cùng lỗi đã vấp ở `CAT-003` §20.3
        // (`ProductMediaDtos.cs` ⇒ **`CS0246`**) — và **vấp LẦN HAI** ngay lượt này, nên ghi lại để lần sau
        // **nghĩ tới `CatalogLimits` TRƯỚC** khi viết DTO.

        /// <summary>Độ dài tối đa của mã kênh — khớp `Channel.Code` / `InvChannelLimits.ChannelCode` /
        /// `ProductChannelVisibility.ChannelCode` (`HasMaxLength(32)`).</summary>
        public const int MaKenhHienThiToiDa = 32;

        /// <summary>Độ dài tối đa của lý do ẩn — khớp `ProductChannelVisibility.LyDo` (`HasMaxLength(1024)`).</summary>
        public const int LyDoAnToiDa = 1024;
    }

    /// <summary>
    /// Giới hạn độ dài của miền **Kho / kênh** (`INV-003`) — đặt ở `Domain.Shared` để **entity VÀ DTO dùng CHUNG
    /// một nguồn**. ⚠️ Lý do y hệt `CatalogLimits`: tầng `Application.Contracts` **không** được tham chiếu `Domain`
    /// ⇒ để hằng số trong entity thì DTO buộc phải **chép lại số** ⇒ hai nguồn sự thật, lệch lúc nào không biết
    /// (build đã **bắt được thật**: `CS0103: The name 'InvChannelLimit' does not exist`).
    /// </summary>
    /// <summary>
    /// 🔒 **HẰNG SỐ ĐỘ DÀI CHO VẬN HÀNH** (`XC-002` DLQ) — ⚠️ **CỐ Ý Ở `Domain.Shared`, KHÔNG ở
    /// `Application.Contracts`**: DTO ở Contracts **KHÔNG** đọc được hằng số của entity
    /// (`Application.Contracts` không tham chiếu `Domain`) ⇒ 🔑 đặt ở đây để **một** nguồn sự thật dùng cho
    /// **cả** ràng buộc DB (`HasMaxLength`) **và** validation của DTO.
    /// 📌 Đây là **lần thứ ba** bài học này xuất hiện (`ProductMediaDtos` §20.3, `HienThiKenhDtos` §24.4)
    /// ⇒ nên nó nằm ở đây **trước khi** ai đó vấp lại.
    /// </summary>
    public static class OperationsLimits
    {
        /// <summary>Độ dài tối đa lý do xử lý một dòng DLQ — khớp `DeadLetterMessage.DoDaiLyDoToiDa`.
        /// 🔒 Lý do là **bằng chứng** (audit), nên phải đủ chỗ để nói **rõ** — không phải một từ.</summary>
        public const int LyDoXuLyDlqToiDa = 2000;

        /// <summary>Trần số dòng một trang khi đọc DLQ. 📌 Cùng con số với `TranDongMotTrang` của
        /// `DoiSoatAppService` — **một** con số cho *"một trang"* trong toàn dự án thì dễ nhớ hơn.</summary>
        public const int TranDongDlqMotTrang = 200;
    }
    public static class InventoryLimits
    {
        /// <summary>Độ dài tối đa của mã kênh — khớp `HasMaxLength(32)` của `InvChannelLimits.ChannelCode`
        /// **và** `Order.ChannelCode` / `StockLedgerEntry.ChannelCode`.</summary>
        public const int MaKenhToiDa = 32;
    }

    /// <summary>Mã lỗi nghiệp vụ (dùng với BusinessException).</summary>
    public static class ErrorCodes
    {
        /// <summary>
        /// 🚨 **ĐÃ GỘP VỀ MỘT NGUỒN DUY NHẤT (15/10/2026, `INV-001`)** — trước đây mã này khai **ở đây**
        /// trong khi miền kho cần **cả dải** `eCommerce:Inventory:*` ⇒ dễ sinh **hai nguồn sự thật**
        /// (đúng họ lỗi `XC-003` **F2**). Nay bản chuẩn là <see cref="InventoryErrorCodes.KhongDuTon"/>;
        /// tên cũ **giữ lại làm bí danh** để không phá mã đang dùng.
        /// </summary>
        public const string InsufficientStock = eCommerce.Inventory.InventoryErrorCodes.KhongDuTon;
        // 🚨 F2 của XC-003 — ĐÃ XOÁ 3 mã lỗi miền KÊNH khỏi đây (13/10/2026):
        // chúng trùng khái niệm với ChannelHubErrorCodes nhưng KHÁC định dạng
        // ("eCommerce:Channel:*" vs "ChannelHub:*") ⇒ hai nguồn sự thật cho cùng một mã lỗi.
        // Theo quy ước "module sở hữu hằng số của mình", mã lỗi miền kênh nay CHỈ nằm ở
        // ChannelHubConsts.cs, đã chuẩn hoá về dạng "eCommerce:Channel:*".
        public const string PaymentSignatureInvalid = "eCommerce:Payment:0001";

        /// <summary>
        /// 🚨 **WATERMARK CỦA ĐƠN SÀN KHÔNG TIẾN** (`SAL-005` **BR-SAL-005-008** / nhánh `E4`).
        ///
        /// **NGHĨA CHÍNH XÁC:** một luồng khác **đã** áp một bản **mới hơn** (hoặc bằng) cho **cùng** đơn sàn
        /// ⇒ luồng này **THUA** và **phải không ghi gì thêm**.
        ///
        /// 🔑 **VÌ SAO MÃ RIÊNG (không mượn mã nào khác):** đây **không** phải lỗi hệ thống, **không** phải
        /// lỗi dữ liệu vào, và **không** đáng để người trực bị đánh thức — nó là **kết quả ĐÚNG của một cuộc
        /// đua** giữa hai đường vào (webhook + pull, `D2`). Nhưng nó **tuyệt đối không được nuốt**: coi là
        /// *"thành công"* thì luồng thua **vẫn ghi tiếp** ⇒ hai luồng cùng ghi ⇒ trạng thái cuối **phụ thuộc
        /// thứ tự đến** — đúng thứ `D6` cấm.
        /// 📌 Đây là cùng khuôn với `INV-003` **`0043`** (thiếu mã kênh): mã **hẹp** cho một ca **hẹp**,
        /// để `WithData` nói được **ai thắng** (`phienBanHienTai` vs `phienBanMoi`).
        /// </summary>
        public const string SalesWatermarkKhongTien = "eCommerce:Sales:0003";

        /// <summary>
        /// 🆕 **`S14`** — **phiếu trả hàng không hợp lệ / sai guard** (`SAL-006`). 📌 Bản chuẩn ở **tầng app**
        /// (`eCommerce.Kernel` cần đọc được mã này để ánh xạ ràng buộc DB — Kernel **không** tham chiếu module
        /// `Sales`); module dùng **bí danh** `SalesErrorCodes.PhieuTraKhongHopLe` trỏ về đây (một nguồn sự thật).
        /// </summary>
        public const string PhieuTraKhongHopLe = "eCommerce:Sales:0010";

        /// <summary>🆕 **`S14`** — **trả vượt số đã mua** của một dòng đơn (`SAL-006` ADR-11).</summary>
        public const string TraVuotSoDaMua = "eCommerce:Sales:0011";

        // ── `SAL-006` §6.2 — trả hàng/hoàn tiền (`eCommerce:Return:*`). Các nhãn `0001`/`0003`/`0004`/`0006`/
        // `0011`/`0014` của SRS đi qua `Sales:0010`/`0011` (`D-140`) nên không có hằng riêng.
        public const string TraHangXungDotPhienBan = "eCommerce:Return:0002";
        public const string TraHangNgoaiCuaSo = "eCommerce:Return:0005";
        public const string TraHangVuotSoHoan = "eCommerce:Return:0007";
        public const string HoanTienKhongCoGiaoDich = "eCommerce:Return:0008";
        public const string HoanTienKhongRoKetQua = "eCommerce:Return:0009";
        public const string HoanTienHetLanThu = "eCommerce:Return:0010";
        public const string TienHoanChuaNgaNgu = "eCommerce:Return:0012";
        public const string HoanTayThieuChungTu = "eCommerce:Return:0013";
        public const string HoanQuaCongDangTat = "eCommerce:Return:0015";
        public const string HoanTienCongTuChoi = "eCommerce:Return:0016";

        // 📌 CÁC MÃ HOÀN TIỀN (`0002`/`0003`/`0004`) **CỐ Ý KHÔNG Ở ĐÂY** — chúng nằm ở
        // `modules/PaymentHub/eCommerce.PaymentHub.Domain/Payments/PaymentErrorCodes.cs`.
        // VÌ SAO: `PaymentHub.Domain` **KHÔNG** tham chiếu `eCommerce.Domain.Shared` (module tự chứa — quy ước #2
        // "module sở hữu hằng số của mình"), mà entity `PaymentTransaction` **cần** ném các mã đó.
        // ⇒ Để bản chuẩn trong module; nếu để thêm ở đây nữa là **HAI nguồn sự thật** cho cùng một mã
        // (đúng họ lỗi `XC-003` F2 mà dự án đã trả giá).

        /// <summary>
        /// 🚨 **MÃ LỖI DÙNG CHUNG CHO KHOÁ PHÂN TÁN** — **KHÔNG** thuộc dải của module nào.
        ///
        /// Vì sao **không** nằm trong dải `eCommerce:Catalog:*`: không giành được khoá là **cơ chế hạ tầng**,
        /// không phải lỗi nghiệp vụ của Catalog. `XC-003` **D10** quy định **một mã chung** cho mọi module
        /// (kèm HTTP `409` và thông điệp chuẩn).
        ///
        /// 🚨 **BÀI HỌC THẬT (15/10/2026):** lúc đầu tôi tự chế `eCommerce:Catalog:0011` cho ca này
        /// ⇒ **vi phạm** `XC-003` D10 và tạo **hai nguồn sự thật** cho cùng một nguyên nhân: Catalog ném
        /// `Catalog:0011` còn mọi module khác ném `Lock:0001`. Đã sửa: dùng **mã chung** dưới đây.
        /// </summary>
        public const string KhongGianhDuocKhoa = "eCommerce:Lock:0001";

        /// <summary>
        /// 🚨 **Giá trị setting KHÔNG hợp lệ** (đường GHI cấu hình — `INV-003`/`REC-001`).
        ///
        /// 📌 **VÌ SAO CẦN (và vì sao khác hẳn đường ĐỌC):** hàm đọc chính sách (`ChinhSach.Doc*`) **KHÔNG ném**
        /// khi gặp giá trị lạ — nó trả **mặc định an toàn** + cờ `hopLe = false` để chỗ gọi **ghi cảnh báo**.
        /// Thiết kế đó là **cố ý** cho đường giữ chỗ (một giá trị gõ sai **không** được làm chết việc bán hàng).
        /// 🔒 Nhưng ở **đường GHI của admin** thì ngược lại: chấp nhận giá trị lạ nghĩa là lưu vào DB một cấu hình
        /// **sẽ bị bỏ qua lúc chạy** ⇒ người vận hành **tin** đã đổi mà thực tế không —— đúng loại "tắt im lặng".
        /// ⇒ Ở đường ghi: **NÉM**, kèm **danh sách giá trị hợp lệ** để người dùng sửa được ngay.
        /// </summary>
        public const string GiaTriSettingKhongHopLe = "eCommerce:Settings:0001";

        /// <summary>
        /// <summary>
        /// 🚨 **SỔ ĐĂNG KÝ MÃ LỖI MIỀN CATALOG — NGUỒN SỰ THẬT DUY NHẤT.**
        ///
        /// ⚠️ **ĐỌC TRƯỚC KHI THÊM MÃ MỚI:** hai tài liệu `CAT-001` (§6.3) và `CAT-002` (§12) từng gán
        /// **CÙNG dải số** `eCommerce:Catalog:0001…0009` cho **NGHĨA KHÁC NHAU** — đo được 15/10/2026:
        ///
        /// | Mã | `CAT-001` §6.3 | `CAT-002` §12 |
        /// |---|---|---|
        /// | `0001` | Code sản phẩm trùng | **chu trình cây danh mục** |
        /// | `0002` | SKU trùng | **xoá danh mục còn con** |
        /// | `0003` | Publish thiếu biến thể | **vượt trần tổ hợp** |
        ///
        /// ⇒ Cứ thế triển khai thì **cùng một mã mang hai nghĩa** tuỳ tài liệu được đọc — đúng họ lỗi
        /// *"hai nguồn sự thật"* mà `XC-003` F2/F5 đã gặp. **ĐÃ CHỐT:** lấy `CAT-001` §6.3 làm chuẩn cho
        /// dải thấp (đã triển khai + kiểm chứng thật), `CAT-002` **đánh số lại** sang dải **`0020+`**.
        ///
        /// 📌 Ở `src/` (không phải module) vì entity Catalog hiện vẫn nằm ở `src/` — `CAT-001` **D1**:
        /// tách thành `modules/Catalog` khi `CAT-002`/`CAT-003` thêm entity, lúc đó dời cả khối này.
        ///
        /// 🛡️ Bất biến được khoá bằng test `CatalogErrorCodeRegistryTests` (bắt trùng giá trị + sai vị trí).
        /// </summary>
        public static class Catalog
        {
            // ── Dải 0001–0009: `CAT-001` §6.3 (đã triển khai + kiểm chứng) ──

            /// <summary>`Code` sản phẩm đã tồn tại trong tenant (`CAT-001` §6.3).</summary>
            public const string MaSanPhamDaTonTai = "eCommerce:Catalog:0001";

            /// <summary>SKU đã tồn tại trong tenant (kể cả khi va vào unique index — `CAT-001` D3/F6).</summary>
            public const string SkuDaTonTai = "eCommerce:Catalog:0002";

            /// <summary>Publish khi sản phẩm **không có biến thể đang hoạt động** (`CAT-001` D9).</summary>
            public const string KhongCoBienTheHoatDong = "eCommerce:Catalog:0003";

            /// <summary>Chuyển trạng thái không hợp lệ (state machine phải NÉM, không im lặng — `CAT-001` D5).</summary>
            public const string ChuyenTrangThaiKhongHopLe = "eCommerce:Catalog:0004";

            /// <summary>Đổi `SKU` đã phát sinh giao dịch (`CAT-001` **D2**/BR-003).</summary>
            public const string DaPhatSinhGiaoDich = "eCommerce:Catalog:0005";

            /// <summary>Xoá sản phẩm còn được tham chiếu — chỉ cho **xoá mềm** (`CAT-001` D4/F7).</summary>
            public const string SanPhamConThamChieu = "eCommerce:Catalog:0006";

            /// <summary>`Price`/`CompareAtPrice` âm (`CAT-001` BR-011).</summary>
            public const string GiaKhongHopLe = "eCommerce:Catalog:0007";

            /// <summary>`SKU` không hợp lệ sau chuẩn hoá (rỗng/ký tự lạ/quá dài — `CAT-001` BR-002).</summary>
            public const string SkuKhongHopLe = "eCommerce:Catalog:0008";

            /// <summary>Vượt trần tổ hợp biến thể (`CAT-001` BR-007 / `CAT-002` D6) — **dành cho `CAT-002`**.</summary>
            public const string VuotTranToHopBienThe = "eCommerce:Catalog:0009";

            // ── Dải 0010+: BỔ SUNG ngoài §6.3 (ghi rõ để không ai tưởng là có trong tài liệu gốc) ──

            /// <summary>Không tìm thấy sản phẩm. ⚠️ **BỔ SUNG** — `CAT-001` §6.3 **không** có mã này.</summary>
            public const string KhongTimThaySanPham = "eCommerce:Catalog:0010";

            /// <summary>Thiếu thông tin bắt buộc (ví dụ tên sản phẩm rỗng). ⚠️ **BỔ SUNG**.</summary>
            public const string ThieuThongTinBatBuoc = "eCommerce:Catalog:0011";

            /// <summary>`Code` sản phẩm không hợp lệ (rỗng/quá dài). ⚠️ **BỔ SUNG** — KHÁC mã của SKU (0008).</summary>
            public const string MaSanPhamKhongHopLe = "eCommerce:Catalog:0012";

            // ── Dải 0020+: `CAT-002` (đánh số LẠI — §12 của tài liệu đó đã được cập nhật) ──

            /// <summary>Di chuyển danh mục vào **cây con của chính nó** ⇒ tạo chu trình (`CAT-002` D8/§12).</summary>
            public const string ChuTrinhDanhMuc = "eCommerce:Catalog:0020";

            /// <summary>Xoá/gán danh mục còn **con** hoặc còn **sản phẩm**, hoặc danh mục đã ngừng dùng (`CAT-002` D9).</summary>
            public const string DanhMucConRangBuoc = "eCommerce:Catalog:0021";

            /// <summary>Va chạm tổ hợp thuộc tính khi đã kiểm tra (race) (`CAT-002` D7).</summary>
            public const string TrungToHopThuocTinh = "eCommerce:Catalog:0022";

            /// <summary>Thuộc tính `Variant` đang được biến thể dùng ⇒ chỉ cho `IsActive = false` (`CAT-002` §12).</summary>
            public const string ThuocTinhDangDuocDung = "eCommerce:Catalog:0023";

            /// <summary>Vượt độ sâu tối đa của cây danh mục (`CAT-002` §8.1 #3).</summary>
            public const string VuotDoSauDanhMuc = "eCommerce:Catalog:0024";

            /// <summary>
            /// `Code` **danh mục** không hợp lệ (rỗng/quá dài).
            /// ⚠️ **KHÁC** `0012` (`MaSanPhamKhongHopLe` — mã của **sản phẩm**): dùng lẫn mã của hai loại thực thể
            /// thì client/đối soát không biết lỗi nằm ở **sản phẩm** hay ở **danh mục**.
            /// </summary>
            public const string MaDanhMucKhongHopLe = "eCommerce:Catalog:0025";

            // ── Dải 0030+: THƯƠNG HIỆU (Brand, 27/10/2026 — chốt CAT-002 Q3) ──────────────
            /// <summary>`Code` thương hiệu đã tồn tại trong tenant (unique index `IX_CatBrands_TenantId_Code`).</summary>
            public const string ThuongHieuDaTonTai = "eCommerce:Catalog:0030";

            /// <summary>`Slug` thương hiệu đã tồn tại trong tenant (unique index `IX_CatBrands_TenantId_Slug`).</summary>
            public const string SlugThuongHieuDaTonTai = "eCommerce:Catalog:0031";

            /// <summary>Dữ liệu thương hiệu không hợp lệ (slug/mô tả/logo quá dài).</summary>
            public const string ThuongHieuKhongHopLe = "eCommerce:Catalog:0032";

            // ── Dải 0040+: WP-03 (02/11/2026) — MÔ HÌNH HÀNG HÓA THEO NHANH (`03 §3.1`, D-07) ──
            // 📌 Dải RIÊNG (không dùng lại 0001–0012/0020–0025/0030–0032/0201–0212) vì mỗi mã là **hợp đồng
            // với client**: trùng số cho nghĩa khác là đúng lỗi mà `CatalogErrorCodeRegistryTests` chặn.

            /// <summary>
            /// Tên/ĐVT không hợp lệ: rỗng, quá dài, trùng tên trong cùng sản phẩm, hoặc
            /// `ConversionFactor <= 0` (WP-03). 🔒 Cũng là mã ánh xạ cho CHECK `CK_CatProdUnits_ConversionFactor_Duong`.
            /// </summary>
            public const string DonViTinhKhongHopLe = "eCommerce:Catalog:0040";

            /// <summary>
            /// Barcode đã được **sản phẩm/ĐVT khác** dùng trong tenant (WP-03). 🔒 Khoá đối chiếu khi quét mã:
            /// trùng barcode ⇒ quét ra **hai món** và thu ngân bán sai món — không lỗi, không log.
            /// </summary>
            public const string BarcodeDaTonTai = "eCommerce:Catalog:0041";

            /// <summary>Sản phẩm đã có ĐVT gốc ⇒ thêm gốc thứ hai bị từ chối (WP-03, bất biến "đúng một gốc").</summary>
            public const string NhieuHonMotDonViGoc = "eCommerce:Catalog:0042";

            /// <summary>Sản phẩm được gán làm cha của **chính nó** (WP-03). Chu trình nhiều mức do app service chặn.</summary>
            public const string SanPhamChaTrungChinhNo = "eCommerce:Catalog:0043";

            /// <summary>Số lượng thành phần combo/gói `<= 0` (WP-03). 🔒 Cũng ánh xạ cho 2 CHECK `...Quantity_Duong`.</summary>
            public const string SoLuongKhongHopLe = "eCommerce:Catalog:0044";

            /// <summary>`VatPercent` ngoài `-100..100` (WP-03). 🔒 Ánh xạ cho CHECK `CK_CatProducts_VatPercent_Khoang`.</summary>
            public const string VatPercentKhongHopLe = "eCommerce:Catalog:0045";

            /// <summary>Combo/gói chứa **chính nó** hoặc thành phần không hợp lệ (WP-03).</summary>
            public const string ThanhPhanKhongHopLe = "eCommerce:Catalog:0046";

            /// <summary>
            /// Sản phẩm **cha** (đang có sản phẩm con) ⇒ **KHÔNG được bán/publish** (WP-03 nửa sau, `03 §3.1`).
            /// 📌 Cha chỉ là **nhóm hiển thị**: giá và tồn nằm ở con. Cho publish cha ⇒ storefront có một mục
            /// **không có giá/không có ĐVT** và mọi báo cáo bán hàng thấy một SKU không bao giờ bán được.
            /// </summary>
            public const string SanPhamChaKhongBanDuoc = "eCommerce:Catalog:0047";

            /// <summary>
            /// Gán cha tạo **chu trình nhiều mức** (`A → B → A`) — WP-03 nửa sau. `Product.DatCha` chỉ chặn
            /// *"tự làm cha của chính mình"* (`0043`); chuỗi nhiều mức cần đọc cả cây ⇒ app service ném mã này.
            /// </summary>
            public const string ChuTrinhSanPhamChaCon = "eCommerce:Catalog:0048";

            /// <summary>
            /// 🚨 **SLUG TRÙNG trong tenant** (`CAT-003` **ADR-03**) — hàng rào DB
            /// `IX_CatProducts_TenantId_Slug` (`NULLS NOT DISTINCT`, filter `Slug IS NOT NULL`).
            /// 📌 Theo `CAT-003` §6.3, `0201` **bao CẢ ca** *"`Publish` khi thiếu `Slug`"* — cùng mã vì
            /// client xử lý **giống nhau**: *"nhập/đổi slug rồi thử lại"*.
            /// 📌 **VÌ SAO LÀ LỖI NGHIỆP VỤ, KHÔNG PHẢI `500`:** slug là **khoá định danh công khai trên URL**;
            /// hai sản phẩm cùng slug ⇒ **một** trong hai URL **không bao giờ** truy cập được, và **máy tìm kiếm
            /// đánh chỉ mục sai sản phẩm**. Client cần biết *"slug này đã dùng"* để **chọn slug khác**, chứ
        /// không phải "hệ thống hỏng" (đúng họ lỗi Phụ lục B: ràng buộc chặn hành vi **hợp lệ về nghiệp vụ**).
            /// </summary>
            public const string SlugDaTonTai = "eCommerce:Catalog:0201";

            /// <summary>
            /// **Không sinh được slug** từ tên sản phẩm (`CAT-003` **ADR-04**).
            /// 📌 Hàm sinh slug **thuần** trả **chuỗi rỗng** khi tên không còn ký tự dùng được (ví dụ toàn
            /// ký tự đặc biệt / emoji) — nó **cố ý KHÔNG bịa** ra `slug-{guid}` vì `Guid` **không có giá trị SEO**
            /// (ADR-04) và sẽ **che** dữ liệu vào vô nghĩa. ⇒ Chỗ gọi phải **quyết định**: hoặc người dùng
            /// **tự nhập slug**, hoặc sản phẩm **chưa có URL công khai**. Trả mã riêng để client biết cần nhập tay.
            /// </summary>
            public const string KhongSinhDuocSlug = "eCommerce:Catalog:0202";

            // ══════════════════════════════════════════════════════════════════════════════════════
            // 🚨 **DẢI RIÊNG `0201`–`0212` CHO MEDIA + SLUG — THEO `CAT-003` §6.3, KHÔNG PHẢI `0026`+.**
            //
            // **BÀI HỌC THẬT (16/10/2026, sửa ngay trong lượt này):** ở `CAT-003` §16 tôi đã tự chọn
            // dải `0026`–`0031` cho slug + media, **trong khi §6.3 của CÙNG tài liệu đó** đã quy định
            // **dải riêng `0201`–`0212`**. Hệ quả: **một mã hai nghĩa** giữa tài liệu và mã nguồn —
            // đúng họ lỗi mà `CatalogErrorCodeRegistryTests` sinh ra để chặn (xem chú thích ở test đó:
            // `CAT-001` §6.3 và `CAT-002` §12 từng gán **cùng dải** `0001…0009` cho **nghĩa khác nhau**).
            // 📌 Và có **tiền lệ đã chốt** ngay trong `CatalogErrorCodeRegistryTests` dòng 84:
            // *"Dải 0020+ đánh số LẠI cho `CAT-002` (tài liệu §12 đã được cập nhật)"* ⇒ **số phải theo tài liệu**.
            // 🔒 Lần này tôi **không** sửa tài liệu cho khớp mã: tài liệu §6.3 là **hợp đồng với client**.
            //
            // ⚠️ **`0026`/`0027` KHÔNG còn tồn tại** — nếu còn chỗ nào dùng số đó thì đó là **mã chết**.
            // ══════════════════════════════════════════════════════════════════════════════════════

            /// <summary>🚨 **TỆP TẢI LÊN KHÔNG PHẢI ẢNH** (magic bytes không khớp) — `ADR-13`.
            /// 📌 **VÌ SAO MÃ RIÊNG (không dùng mã chung "dữ liệu vào không hợp lệ"):** chỉ dẫn cho người
            /// dùng **rất cụ thể** — *"tệp này không phải ảnh, hãy chọn tệp khác"* — và cho **nhật ký bảo mật**
            /// biết đây **có thể là ý đồ tấn công** (đổi đuôi/tên tệp), **khác hẳn** *"thiếu trường bắt buộc"*.
            /// 🔒 Trả mã riêng còn giúp **phân biệt** khi điều tra: một chuỗi `0206` tăng vọt là **dấu hiệu**.
            /// 📌 Theo `CAT-003` §6.3, `0206` **bao CẢ dung lượng vượt trần** (`NFR-CAT-003-003`: **10 MB**/tệp).
            /// 🔒 Chỗ gọi **ghi `WithData("toiDaByte", …)`** để nhật ký **phân biệt được** *"tấn công"* với
            /// *"quy trình"* — xem `CatalogLimits.AnhToiDaByte`. ⚠️ **KHÔNG** tạo hằng số alias cho dung lượng:
            /// `CatalogErrorCodeRegistryTests` cấm hai hằng số **trùng giá trị**, và alias `0206b` thì **sai định dạng**.</summary>
            public const string TepKhongPhaiAnh = "eCommerce:Catalog:0206";

            /// <summary>🚨 **SẢN PHẨM ĐÃ CÓ ẢNH CHÍNH** (`ADR-12`: tối đa **MỘT** `IsPrimary`/sản phẩm) —
            /// `CAT-003` §6.3 **`0204`** (*"`SortOrder` trùng **hoặc** vượt trần số media"*).
            ///
            /// 🔒 **VÌ SAO PHẢI LÀ MÃ RIÊNG (và đây là chỗ tôi vừa viết SAI rồi sửa ngay trong lượt này):**
            /// mã này là **nhãn cho ràng buộc DB** `IX_CatProductMedia_MotAnhChinh` (đã ánh xạ ở
            /// `ViPhamRangBuocDb`) — nó chặn một hành vi **HỢP LỆ VỀ NGHIỆP VỤ** (đặt ảnh chính khi đã có)
            /// và client cần chỉ dẫn **cụ thể**: *"bỏ đánh dấu ảnh chính hiện tại TRƯỚC"*.
            /// ⚠️ Tôi đã viết `DaCoAnhChinh = TepKhongPhaiAnh` ( alias sang `0206`) ⇒ **hai nghĩa khác hẳn nhau
            /// dùng CÙNG một mã**: client nhận `0206` và hiện *"tệp không hợp lệ, chọn tệp khác"* — trong khi
            /// **tệp hoàn toàn hợp lệ** và việc cần làm là **bỏ ảnh chính cũ**. 🚨 Đây **đúng họ lỗi** mà
            /// `CatalogErrorCodeRegistryTests` tồn tại để chặn, và nó **suýt lọt** vì alias **qua được**
            /// phép kiểm trùng giá trị (hai tên, một giá trị).
            /// 📌 Bài học: **alias chỉ đúng khi hai tên THẬT SỰ cùng một nghĩa** — không phải khi hai việc
            /// *"cùng nhóm"*.</summary>
            public const string DaCoAnhChinh = "eCommerce:Catalog:0204";


            /// <summary>**KHÔNG TÌM THẤY** ảnh theo Id (hoặc ảnh thuộc sản phẩm khác) — `CAT-003` §6.3 `0210`.</summary>
            public const string KhongTimThayAnh = "eCommerce:Catalog:0210";

            /// <summary>🚨 **CHUYỂN TRẠNG THÁI HIỂN THỊ KHÔNG HỢP LỆ** (`CAT-003` §6.3 **`0205`**) — theo **bảng chuyển**
            /// ở `ProductChannelVisibility.ChuyenSang`. Gồm: chuyển tới `KeThua`/`Loi` · hiện sản phẩm **chưa publish**
            /// · **ẩn mà thiếu lý do** · 🚫 **mọi chuyển dịch ra khỏi `NgungBan`** (trạng thái **hấp thụ**).
            /// 📌 **VÌ SAO MÃ RIÊNG (không dùng `0204` = thứ tự ảnh/vượt trần):** chỉ dẫn **rất khác** —
            /// *"xem lại bảng chuyển trạng thái / nhập lý do / publish sản phẩm trước"*, **không** phải *"sửa ảnh"*.
            /// 📌 `WithData` mang **`tu`**, **`sang`**, **`sanPhamId`**, **`kenh`** ⇒ người vận hành biết **chính xác**
            /// cặp nào bị chặn mà **không** phải tự đi tìm.</summary>
            public const string ChuyenTrangThaiHienThiKhongHopLe = "eCommerce:Catalog:0205";
            /// <summary>🚨 **KÊNH KHÔNG TỒN TẠI HOẶC ĐÃ NGỪNG HOẠT ĐỘNG** — `CAT-003` §6.3 **`0207`**.
            /// 📌 **VÌ SAO LÀ LỖI NGHIỆP VỤ (không phải "dữ liệu vào sai"):** người vận hành chọn một kênh
            /// **từ danh sách cũ** (hoặc kênh vừa bị ngừng) ⇒ cần chỉ dẫn **cụ thể**: *"chọn kênh đang hoạt động"*.
            /// 🚨 **VÀ VÌ SAO PHẢI CƯỠNG CHẾ Ở ĐÂY (không chỉ ở UI):** nếu UI là chỗ duy nhất kiểm thì **API**
            /// và **job** vẫn ghi được cấu hình cho một kênh **không tồn tại** ⇒ bản ghi **mồ côi** —
            /// và truy vấn hiển thị sau đó **không** giải thích được vì sao sản phẩm *"ở trên kênh"* mà
            /// kênh đó **không có thật**.
            /// 📌 `WithData` mang **`kenh`** ⇒ thông báo nói **kênh nào**, không bắt người dùng tự đoán.</summary>
            public const string KenhKhongHoatDong = "eCommerce:Catalog:0207";

            /// <summary>🚨 **CÒN LIÊN KẾT ĐANG ĐỒNG BỘ TRÊN KÊNH** ⇒ KHÔNG được ngừng bán — `CAT-003` §6.3 **`0209`**.
            /// 📌 **VÌ SAO CHẶN (đây là bảo vệ TIỀN và UY TÍN):** nếu ta đánh dấu *"ngừng bán"* trên hệ thống
            /// **trong khi** sàn **vẫn đang bán** (listing còn `Synced`), thì:
            /// <list type="bullet">
            ///   <item>khách **vẫn đặt được** trên sàn, nhưng hệ thống **không còn** coi sản phẩm đó thuộc kênh
            ///     ⇒ đơn về **không khớp** với cấu hình ⇒ tranh chấp **ai chịu trách nhiệm**;</item>
            ///   <item>tồn kho **không còn** được phân bổ cho kênh đó ⇒ **bán quá tồn** (oversell) ⇒ phải huỷ đơn
            ///     của khách ⇒ **mất uy tín**, và sàn có thể **phạt**.</item>
            /// </list>
            /// 🔒 Vì vậy guard phải **NÉM kèm DANH SÁCH** listing còn lại (không chỉ nói *"còn listing"*) —
            /// người vận hành cần biết **gỡ cái nào**.</summary>
            public const string ConLienKetDongBo = "eCommerce:Catalog:0209";
        }
    }

    /// <summary>Tên khoá distributed lock — mọi nơi phải dùng chung hàm này để không lệch khoá.</summary>
    public static class LockKeys
    {
        // 🚨 F1 — XC-003 §15.2: khoá của miền KÊNH đã được XOÁ khỏi đây (13/10/2026).
        // Trước đó chúng tồn tại ở CẢ HAI nơi với CHUỖI KHÁC NHAU:
        //   • ở đây: `ecommerce:channel:{channelCode}:{shopId}:token-refresh`
        //   • ở module: `channel:{channelCode}:{shopId}:token-refresh`  (thiếu tiền tố `ecommerce:`)
        // ⇒ Nếu hai đoạn code dùng hai bản khác nhau thì khoá KHÔNG bảo vệ gì, và KHÔNG có lỗi biên dịch nào.
        // Khoá của miền kênh do CHÍNH module ChannelHub sở hữu — xem ChannelHubConsts.LockKeys.

        /// <summary>Khoá khi trừ tồn kho của một SKU trong một kho.</summary>
        /// <remarks>
        /// 📌 F4 — XC-003 §15.2: khoá này còn nằm ở app vì entity Inventory hiện ở <c>src/</c>.
        /// Khi tách module Inventory (GĐ1) thì chuyển khoá này về module đó (quy ước D3 của XC-003).
        /// </remarks>
        public static string InventorySku(string warehouseId, string sku)
            => $"inventory:{warehouseId}:{sku}";

        /// <summary>
        /// Khoá khi **giành quyền tạo** một SKU trong tenant (`CAT-001` **D6/D7**) — chống hai request
        /// đồng thời cùng vượt qua bước "kiểm tra chưa tồn tại" rồi cùng ghi.
        ///
        /// 🚨 VÌ SAO VẪN CẦN KHOÁ KHI DB ĐÃ CÓ UNIQUE INDEX: unique index là **hàng rào cuối** (đúng, và phải
        /// giữ), nhưng nếu chỉ dựa vào nó thì request thua cuộc nhận `DbUpdateException` **khó hiểu** ở tầng DB
        /// thay vì một mã lỗi nghiệp vụ rõ ràng. Khoá ⇒ tuần tự hoá ⇒ kiểm tra trong bộ nhớ **có hiệu lực**.
        ///
        /// ⚠️ Tên khoá **KHÔNG** chứa tiền tố `ecommerce:` — tiền tố do `AbpDistributedLockOptions.KeyPrefix`
        /// cấp (`XC-003` §5.4; tự thêm vào sẽ thành **tiền tố đôi** — đúng lỗi C13 đã gặp).
        /// </remarks>
        public static string CatalogSku(string sku)
            => $"catalog:sku:{sku}";

        /// <summary>
        /// 🚨 **Khoá TOÀN TENANT cho cây danh mục** (`CAT-002` **D8**) — dùng cho **mọi** thao tác có thể
        /// tạo **chu trình** hoặc làm `Path` lệch cây thật (di chuyển nhánh, xoá nút).
        ///
        /// **Vì sao khoá theo TENANT chứ không theo NÚT** (`CAT-002` §8.2): hai người cùng di chuyển **hai
        /// nhánh khác nhau** vẫn có thể tạo chu trình (A→B và B→A) — khoá theo nút **không** chặn được ca đó.
        /// Đánh đổi: cây thành tài nguyên **tuần tự hoá toàn tenant**, chấp nhận được vì di chuyển cây rất ít.
        ///
        /// ⚠️ Bất biến *"cây không có chu trình"* là bất biến **DB KHÔNG bảo vệ được** (`CAT-002` §8.1 #1)
        /// ⇒ khoá này **không** phải "tối ưu hiệu năng" mà là **hàng rào đúng nghĩa**.
        ///
        /// ⚠️ Tên khoá **KHÔNG** chứa tiền tố `ecommerce:` (tiền tố do `AbpDistributedLockOptions.KeyPrefix`
        /// cấp — `XC-003` §5.4; tự thêm sẽ thành **tiền tố đôi**, đúng lỗi C13 đã gặp).
        /// </summary>
        public static string CategoryTree(Guid? tenantId)
            => $"catalog:category-tree:{tenantId?.ToString() ?? "null"}";

        /// <summary>
        /// 🚨 **Khoá theo SẢN PHẨM cho bước SINH TỔ HỢP biến thể** (`CAT-002` D7/BR-015, §8.2).
        /// Khoá theo **sản phẩm** (không theo tenant) **có chủ ý**: hai sản phẩm khác nhau vẫn sinh **song song**;
        /// chỉ hai request trên **cùng một** sản phẩm mới phải tuần tự — nếu không, cả hai cùng chèn
        /// `AttributeHash` giống nhau ⇒ một request nhận **lỗi unique khó hiểu** từ DB.
        /// ⚠️ Tên khoá **KHÔNG** chứa tiền tố `ecommerce:` (`XC-003` §5.4 — tránh **tiền tố đôi**).
        /// </summary>
        public static string VariantCombination(Guid? tenantId, Guid productId)
            => $"catalog:variant-combination:{tenantId?.ToString() ?? "null"}:{productId}";

        /// <summary>Sửa/xoá **định nghĩa thuộc tính** trong khi có người đang sinh tổ hợp (`CAT-002` §8.2).</summary>
        public static string AttributeDefinition(Guid? tenantId)
            => $"catalog:attribute-definition:{tenantId?.ToString() ?? "null"}";

        // 📌 Khoá liên quan tới kênh bán (refresh token, đẩy tồn kho) do CHÍNH module ChannelHub
        // sở hữu — xem modules/ChannelHub/ChannelHub.Domain/ChannelHubConsts.cs.
        // Không khai báo lại ở đây để tránh hai nguồn sự thật cho cùng một khoá lock.
    }
}



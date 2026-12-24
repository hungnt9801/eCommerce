using Volo.Abp.Data;

namespace eCommerce.Kernel.Data;

/// <summary>
/// **HÀM THUẦN: ánh xạ VI PHẠM RÀNG BUỘC DB → LỖI NGHIỆP VỤ** (dùng cho exception filter).
///
/// 🚨 **VÌ SAO CẦN (nợ đã đo được, không phải phòng xa):** PostgreSQL trả `23505` (vi phạm duy nhất) /
/// `23514` (vi phạm `CHECK`) khi một **ràng buộc thật sự chặn** một hành vi **hợp lệ về nghiệp vụ**
/// (retry, double-click, job chạy lại). Nếu để nguyên, ABP trả **`500`** ⇒ client **KHÔNG phân biệt được**
/// *"đã làm rồi"* với *"hệ thống hỏng"* ⇒ **client sẽ retry** ⇒ tạo thêm tải và có thể thành **vòng lặp**.
/// ⇒ Đã đo **`500` ở 3 chỗ** trước khi làm phép ánh xạ này (sổ cái, giữ chỗ trùng nguồn, và ca hai request đồng thời).
///
/// 📌 **VÌ SAO ÁNH XẠ THEO *TÊN RÀNG BUỘC* (không theo bảng):** một bảng có thể có nhiều ràng buộc duy nhất
/// mang **ý nghĩa nghiệp vụ khác nhau** (`InvStockLedger` chặn *"ghi sổ trùng"*, `InvItems` chặn *"âm kho"*).
/// Ánh xạ theo bảng là **đoán**; theo **tên ràng buộc** là **biết chính xác**.
///
/// ⚠️ **BẢO TRÌ:** mỗi khi thêm unique index/`CHECK` mới **có ý nghĩa nghiệp vụ**, phải thêm một dòng vào đây —
/// nếu không, ca đó rơi về mã chung `eCommerce:Db:0001` (vẫn **tốt hơn `500`**, nhưng kém hữu ích cho CSKH).
///
/// 🆕 **`D-210` (`WP-15`, 25/11/2026) — NHÁNH HTTP `409`:** lớp này **cũng** khai mã chung cho
/// **XUNG ĐỘT DỮ LIỆU** (`AbpDbConcurrencyException` — hai người sửa cùng bản ghi, `ConcurrencyStamp` lệch):
/// <see cref="MaXungDot"/> + <see cref="ThongDiepXungDot"/> + <see cref="LaXungDotDuLieu"/>.
/// `BoLocViPhamRangBuocDb` kiểm hàm này **TRƯỚC** nhánh Postgres (hai loại **không chồng nhau**)
/// ⇒ trả HTTP `409` để client **thử lại được**; các mã `403` của vi phạm ràng buộc (`MaChung = 0001`…)
/// **giữ nguyên**. 📌 Vì sao **KHÔNG** dùng lại `0001`: cùng một mã ở `403` (*"phải sửa dữ liệu"*) và `409`
/// (*"thử lại được"*) ⇒ client/alert **không phân biệt được** hai hành vi trái ngược bằng `error.code`.
/// </summary>
public static class ViPhamRangBuocDb
{
    /// <summary>Kết quả ánh xạ: mã nghiệp vụ + thông điệp cho người dùng.</summary>
    public sealed record KetQua(string Code, string Message, bool LaViPhamDuyNhat);

    /// <summary>Mã **chung** khi không nhận ra ràng buộc — vẫn là lỗi **nghiệp vụ/dữ liệu**, KHÔNG phải `500`.</summary>
    public const string MaChung = "eCommerce:Db:0001";

    /// <summary>
    /// Mã **chung** cho **XUNG ĐỘT DỮ LIỆU** — HTTP `409` (`D-210`, `WP-15`).
    /// 📌 **KHÔNG dùng lại <see cref="MaChung"/>:** `0001` là *"dữ liệu bị từ chối, phải SỬA"* (`403`);
    /// `0002` là *"người khác vừa sửa, THỬ LẠI được"* (`409`). Gộp một mã cho cả hai ⇒ client/alert
    /// không phân biệt được hai hành vi **trái ngược** bằng `error.code` (đúng nợ `D-66`⑦).
    /// </summary>
    public const string MaXungDot = "eCommerce:Db:0002";

    /// <summary>Thông điệp cho người dùng khi hai thao tác ghi đụng cùng bản ghi (HTTP `409`).</summary>
    public const string ThongDiepXungDot =
        "Dữ liệu vừa bị người khác thay đổi ⇒ thao tác chưa được áp dụng. Vui lòng thử lại.";

    /// <summary>
    /// Tìm `AbpDbConcurrencyException` trong **chuỗi** exception (đi `InnerException` tối đa 10 lớp).
    /// Phải đi sâu vì ABP/EF có thể bọc nó trong `DbUpdateException` hoặc một lớp `Exception` khác.
    /// 🚨 Trả `false` cho `PostgresException` và `null` — nhánh này **chỉ** nhận xung đột đồng thời
    /// (hai người sửa cùng bản ghi, `ConcurrencyStamp` lệch), **không** nuốt vi phạm ràng buộc.
    /// </summary>
    public static bool LaXungDotDuLieu(Exception? ex)
    {
        var hienTai = ex;
        var soLan = 0;

        while (hienTai is not null && soLan++ < 10)
        {
            if (hienTai is AbpDbConcurrencyException)
            {
                return true;
            }

            hienTai = hienTai.InnerException;
        }

        return false;
    }

    private static readonly Dictionary<string, KetQua> TheoRangBuoc = new(StringComparer.Ordinal)
    {
        // ── KHO: chống âm tồn / giữ chỗ vượt tồn (`CHECK` — `INV-001` ADR-03) ─────────────────────
        ["CK_InvItems_OnHand_KhongAm"] =
            new(MaChung, "Tồn kho sẽ bị ÂM ⇒ thao tác bị từ chối.", false),
        ["CK_InvItems_Reserved_KhongAm"] =
            new(MaChung, "Số lượng giữ chỗ sẽ bị ÂM ⇒ thao tác bị từ chối.", false),
        ["CK_InvItems_Reserved_KhongVuotOnHand"] =
            new("eCommerce:Inventory:0001", "Giữ chỗ VƯỢT tồn thực ⇒ không đủ hàng.", false),
        ["CK_InvStockLedger_Balance_KhongAm"] =
            new(MaChung, "Số dư sổ cái kho sẽ bị ÂM ⇒ thao tác bị từ chối.", false),
        ["CK_InvStockLedger_Delta_KhacKhong"] =
            new(MaChung, "Bút toán kho có độ lệch BẰNG 0 ⇒ vô nghĩa, bị từ chối.", false),

        // ── KHO: chống ghi trùng (`INV-001` ADR-05) ──────────────────────────────────────────────
        ["IX_InvStockLedger_TenantId_ReferenceLineId"] =
            new("eCommerce:Inventory:0010", "Chứng từ này ĐÃ được ghi sổ (dòng này đã có bút toán).", true),

        // ── KHO: danh mục + chứng từ ─────────────────────────────────────────────────────────────
        ["IX_InvWarehouses_TenantId_Code"] =
            new("eCommerce:Inventory:0003", "Mã kho đã tồn tại.", true),
        ["IX_InvStockDocuments_TenantId_Number"] =
            new("eCommerce:Inventory:0014", "Số chứng từ đã tồn tại.", true),
        ["IX_InvStockDocumentLines_TenantId_Doc_Sku"] =
            new("eCommerce:Inventory:0015", "SKU này đã có dòng trong chứng từ (gộp số lượng vào MỘT dòng).", true),

        // ── 🆕 `WP-04` (02/11/2026) — PHIẾU KHO KIỂU NHANH ───────────────────────────────────────
        // 📌 Ca **hợp lệ về nghiệp vụ** cần mã riêng: client gửi lại cùng `IdempotencyKey` (retry mạng, POS gửi
        // hai lần — D-04). Nếu chỉ có `23505` thì client thấy "hệ thống hỏng" và **retry tiếp**; mã `0035` nói rõ
        // *"phiếu đã được tạo rồi"* ⇒ client hiển thị phiếu cũ thay vì tạo phiếu thứ hai.
        ["IX_InvStockDocuments_TenantId_IdempotencyKey"] =
            new("eCommerce:Inventory:0035",
                "Phiếu kho ĐÃ được tạo cho cùng khoá chống trùng (idempotency key) ⇒ không tạo phiếu thứ hai.", true),

        // 📌 Các `CHECK` dưới đây là **hàng rào cuối** cho đường ghi tắt (SQL tay/import) — domain đã chặn trước
        // với mã riêng. Ánh xạ để client **không** thấy `500` khi dữ liệu vào sai.
        ["CK_InvItems_Chieu_KhongAm"] =
            new(MaChung, "Một CHIỀU TỒN (đang chuyển/giao/tạm giữ/lỗi/bảo hành/đặt trước/chờ nhập) sẽ bị ÂM ⇒ từ chối.", false),
        ["CK_InvStockDocuments_Mode_HopLe"] =
            new(MaChung, "Kiểu phiếu (mode) KHÔNG thuộc danh mục Nhanh (1,2,3,4,5,6,8,10,13…19) ⇒ từ chối.", false),
        ["CK_InvStockDocuments_Direction_HopLe"] =
            new(MaChung, "Chiều phiếu phải là 1 (Nhập) hoặc 2 (Xuất) ⇒ từ chối.", false),
        ["CK_InvStockDocuments_Tien_KhongAm"] =
            new("eCommerce:Inventory:0027", "Chiết khấu/số đã trả trên phiếu KHÔNG được âm.", false),
        ["CK_InvStockDocumentLines_VatPercent_HopLe"] =
            new("eCommerce:Inventory:0028", "% VAT của dòng phải trong khoảng 0..100.", false),

        // 🆕 `WP-04` (việc 8) — đơn giá dòng âm. 📌 Map sang mã RIÊNG (`0050`) chứ không dùng mã chung:
        // client cần biết **sửa ở DÒNG** (giá), không phải sửa đầu phiếu (chiết khấu — `0027`).
        ["CK_InvStockDocumentLines_UnitPrice_KhongAm"] =
            new("eCommerce:Inventory:0050", "Đơn giá dòng KHÔNG được âm ⇒ từ chối.", false),

        // ── ĐƠN HÀNG (`SAL-001`) ─────────────────────────────────────────────────────────────────
        // 📌 Dòng này được thêm vì CHÍNH lượt kiểm chứng đã phát hiện thiếu: tạo đơn lần hai từ cùng checkout
        // trả **mã chung** `eCommerce:Db:0001` thay vì mã nói rõ *"đã có đơn rồi"*. Đúng quy tắc bảo trì ở đầu
        // lớp này: **thêm ràng buộc mới ⇒ PHẢI thêm dòng ánh xạ**.
        ["IX_OrdOrders_TenantId_CheckoutIdempotencyKey"] =
            new("eCommerce:Orders:0002",
                "Đã có ĐƠN cho lần checkout này rồi ⇒ không tạo đơn thứ hai.", true),

        // ── ĐƠN HÀNG: NHẬT KÝ TRẠNG THÁI (`SAL-003`, 24/10/2026) ────────────────────────────────
        // 📌 Ràng buộc này là **hàng rào CUỐI** cho bất biến *"mỗi phiên bản của một trục chỉ có ĐÚNG MỘT
        // dòng lịch sử"*. Nếu nó nổ thì tầng ứng dụng đã sai (race/retry) ⇒ **không** được coi là thành công:
        // trả `eCommerce:Order:0007` để cả transaction **rollback** (không có "trạng thái đã đổi mà thiếu
        // lịch sử"), và người vận hành tra được ngay qua tên ràng buộc.
        // ── CATALOG: THƯƠNG HIỆU (`CatBrands`, 27/10/2026 — CAT-002 Q3) ───────────────────────
        // 📌 Hai mã riêng cho mã/slug: client phải biết **sửa trường nào**; gộp thành mã chung
        // "dữ liệu trùng" thì người dùng không biết đổi Code hay Slug.
        ["IX_CatBrands_TenantId_Code"] =
            new("eCommerce:Catalog:0030", "Mã thương hiệu đã tồn tại trong tenant.", true),
        ["IX_RecPayLines_TenantId_Run_GiaoDich"] =
            new("eCommerce:Recon:0011", "Giao dịch này ĐÃ có dòng trong lượt đối soát (BR-05).", true),
        ["IX_CatBrands_TenantId_Slug"] =
            new("eCommerce:Catalog:0031", "Slug thương hiệu đã tồn tại trong tenant.", true),
        ["IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter"] =
            new("eCommerce:Order:0007",
                "Không ghi được NHẬT KÝ trạng thái (đã có dòng cho cùng phiên bản trục) ⇒ thao tác bị huỷ, KHÔNG có chuyển trạng thái nào được ghi.", true),

        // ── CATALOG: MÔ HÌNH HÀNG HÓA NHANH (`CatProductUnits`, 02/11/2026 — WP-03) ─────────────
        // 📌 Chỉ ánh xạ ràng buộc mà NGƯỜI DÙNG có thể gặp **hợp lệ** (nhập trùng/đồng thời) và cần mã để biết
        // sửa trường nào. Các ràng buộc của IMEI/lô/combo/gói/tag **chưa có đường ghi** ⇒ để trong danh sách
        // trắng có lý do (`RangBuocChuaAnhXa.txt`), KHÔNG ánh xạ một mã "cho đủ".
        ["IX_CatProdUnits_TenantId_Barcode"] =
            new("eCommerce:Catalog:0041",
                "Barcode này đã được một ĐVT khác dùng ⇒ quét mã sẽ bán sai món; đổi barcode cho ĐVT này.", true),
        ["IX_CatProdUnits_MotDonViGoc"] =
            new("eCommerce:Catalog:0042",
                "Sản phẩm đã có ĐVT gốc ⇒ chỉ được đánh dấu MỘT đơn vị là gốc.", true),
        ["CK_CatProdUnits_ConversionFactor_Duong"] =
            new("eCommerce:Catalog:0040",
                "Hệ số quy đổi của ĐVT phải LỚN HƠN 0 (0 hoặc âm sẽ làm sai quy đổi tồn kho).", false),
        ["CK_CatProdUnits_SalePrice_KhongAm"] =
            new("eCommerce:Catalog:0007", "Giá bán của ĐVT không được ÂM.", false),
        ["CK_CatProducts_VatPercent_Khoang"] =
            new("eCommerce:Catalog:0045",
                "% VAT phải trong khoảng -100..100 (-1 không chịu thuế, -2 không kê khai, -100 thuế 0%).", false),
        ["CK_CatComboComponents_Quantity_Duong"] =
            new("eCommerce:Catalog:0044", "Số lượng thành phần combo phải LỚN HƠN 0.", false),
        ["CK_CatPackageComponents_Quantity_Duong"] =
            new("eCommerce:Catalog:0044", "Số lượng thành phần gói phải LỚN HƠN 0.", false),

        // ── KHO: giữ chỗ (`INV-002`) ─────────────────────────────────────────────────────────────
        ["IX_InvStockReservations_TenantId_Ref_Sku_Kho"] =
            new("eCommerce:Inventory:0032",
                "Nguồn này (giỏ/đơn) ĐÃ giữ chỗ cho SKU này rồi ⇒ không giữ lần nữa.", true),

        // ── KHO: hạn mức phân bổ RIÊNG TỪNG KÊNH (`INV-003`, bảng `InvChannelLimits`) ────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: người vận hành (hoặc màn hình admin bấm hai lần)
        // khai hạn mức cho cùng một `(kênh, kho)` LẦN HAI ⇒ trước đây là **HTTP 500**, client **không phân biệt**
        // được *"đã có hạn mức rồi"* với *"hệ thống hỏng"* ⇒ **bấm lại** ⇒ vòng lặp (đúng lý do Phụ lục B tồn tại).
        // ⚠️ Đây là ca NẶNG của lỗi C4/F1: cột phân biệt *"cả kênh"* với *"một kho"* chính là `WarehouseId`
        // (NULLABLE) ⇒ thiếu `NULLS NOT DISTINCT` là index **mất tác dụng im lặng** (xem chú thích migration).
        ["IX_InvChannelLimits_TenantId_ChannelCode_WarehouseId"] =
            new("eCommerce:Inventory:0045",
                "Kênh này ĐÃ có hạn mức cho phạm vi đó (cả kênh, hoặc đúng kho này) ⇒ sửa dòng đang có thay vì thêm dòng mới.", true),

        // ── KHO: `CHECK` của `INV-003` + `REC-001` (16/10/2026) ─────────────────────────────────
        // 📌 **QUYẾT ĐỊNH CÓ Ý THỨC — dùng mã CHUNG `eCommerce:Db:0001`, KHÔNG bịa mã nghiệp vụ:**
        // các `CHECK` dưới đây là **hàng rào phòng vệ chiều sâu** trên những đường ghi **ĐANG CHẠY THẬT**
        // (`InvChannelLimits` do người vận hành cấu hình, `ReconRuns` do job 15 phút ghi). Tầng domain **đã**
        // kiểm trước và **NÉM lỗi nghiệp vụ có mã riêng** (`HanMucKenhGiaTriAm` = `0044`, `ArgumentException`
        // cho mốc thời gian/số lệch) ⇒ để DB nổ nghĩa là **có đường ghi TẮT qua domain**, tức là **bug**, chứ
        // không phải một hành vi nghiệp vụ bình thường cần mã riêng.
        // 🔒 Vì sao **KHÔNG** để chúng ở danh sách trắng: danh sách trắng nghĩa *"chưa có đường ghi nào chạm tới"* —
        // điều đó **SAI** với 4 ràng buộc này, và một lời khai sai trong danh sách trắng làm cơ chế mất giá trị.
        // 📌 Chúng **vẫn** phải được ánh xạ (đây là lý do khối này tồn tại): có ánh xạ thì ca đó trả **403 kèm
        // SQLSTATE + tên ràng buộc** (tra được ngay), thay vì `500` mù.
        ["CK_InvChannelLimits_GiaTri_KhongAm"] =
            new(MaChung, "Hạn mức theo kênh KHÔNG được âm (quy ước `0` = TẮT). Giá trị âm chỉ đến được DB nếu có đường ghi bỏ qua tầng domain.", false),
        ["CK_ReconRuns_MocThoiGian_HopLe"] =
            new(MaChung, "Lượt đối soát có mốc KẾT THÚC trước mốc BẮT ĐẦU ⇒ dữ liệu thời gian không hợp lệ.", false),
        ["CK_ReconRuns_SoCapDaDo_KhongAm"] =
            new(MaChung, "Lượt đối soát có số cặp đã đo ÂM ⇒ dữ liệu không hợp lệ.", false),
        ["CK_ReconRuns_SoLechVuot_KhongVuotTong"] =
            new(MaChung, "Lượt đối soát có số lệch VƯỢT NGƯỠNG lớn hơn TỔNG số lệch ⇒ dữ liệu không hợp lệ.", false),

        // ── CATALOG: SLUG là khoá URL công khai (`CAT-003` ADR-03, 16/10/2026) ───────────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: hai người (hoặc hai request đồng thời) cùng
        // chọn một slug ⇒ trước đây là **HTTP 500** ⇒ client **không phân biệt** *"slug đã dùng"* với
        // *"hệ thống hỏng"* ⇒ **gửi lại** ⇒ vòng lặp (đúng lý do Phụ lục B tồn tại).
        // 🔑 Mã riêng `SlugDaTonTai` (`CAT-003` §6.3 = `0201`; KHÔNG mượn `0025` = *"mã danh mục không hợp lệ"*):
        // ca này cần chỉ dẫn *"chọn slug KHÁC"*, không phải *"sửa mã sản phẩm"*.
        // ⚠️ Đây cũng là ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT` là
        // index **mất tác dụng im lặng** (xem chú thích migration `Cat003_ProductSlug_Unique`).
        ["IX_CatProducts_TenantId_Slug"] =
            new(eCommerceConsts.ErrorCodes.Catalog.SlugDaTonTai,
                "Slug này ĐÃ được sản phẩm khác dùng ⇒ URL công khai sẽ trùng. Chọn slug khác.", true),

        // ── KHÁCH HÀNG (`CUS-001`, 16/10/2026) ──────────────────────────────────────────────────
        // 📌 Cả ba ràng buộc dưới đây CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ (retry webhook / bấm hai lần /
        // hai request đồng thời) ⇒ client **cần mã** để phân biệt *"đã có rồi"* với *"hệ thống hỏng"*.
        // Trước đây là `23505` ⇒ **HTTP 500** ⇒ consumer **retry vô hạn** (đúng lý do Phụ lục B tồn tại).
        // ⚠️ Cả ba đều là ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT`
        // là index **mất tác dụng im lặng** (xem chú thích migration `Cus001_Customers_CustomerGroups`).
        ["IX_CusCustomers_TenantId_IdempotencyKey"] =
            new("eCommerce:Customers:0003",
                "Lần gọi này ĐÃ tạo khách rồi (khoá idempotency trùng) ⇒ dùng lại hồ sơ cũ, KHÔNG tạo mới.", true),
        ["IX_CusCustomers_TenantId_IdentityUserId"] =
            new("eCommerce:Customers:0004",
                "Tài khoản này ĐÃ gắn với một hồ sơ khách khác ⇒ một tài khoản chỉ được một hồ sơ (ADR-07).", true),

        // ── 🆕 `WP-07` — CẤP KHÁCH + CẤU HÌNH TỔ CHỨC (04/11/2026) ──────────────────────────────
        // 📌 Cả sáu ràng buộc dưới đây chặn **một hành vi HỢP LỆ VỀ NGHIỆP VỤ**: hai người/API gửi **cùng
        // một mã** (double-click, import hai lần, hai tab). 🔑 Client cần **mã riêng** để hiện
        // *"mã này đã dùng"* thay vì *"hệ thống hỏng"* — và **không** retry tạo rác.
        // 🚨 Tên phải khớp **CHÍNH XÁC** index viết tay trong migration `Wp07_KhachHang_NhanVien`
        // (chuỗi, không phải hằng số) — `RangBuocDbChuaAnhXaTests` đối chiếu **hai chiều** với `schema.sql`.
        ["IX_CusLevels_TenantId_Code"] =
            new("eCommerce:Customers:0021", "Mã cấp khách đã tồn tại ⇒ chọn mã khác.", true),
        ["IX_SetStores_TenantId_Code"] =
            new("eCommerce:Customers:0023", "Mã CỬA HÀNG đã tồn tại ⇒ chọn mã khác.", true),
        ["IX_SetDepartments_TenantId_Code"] =
            new("eCommerce:Customers:0023", "Mã PHÒNG BAN đã tồn tại ⇒ chọn mã khác.", true),
        ["IX_SetStaffs_TenantId_Code"] =
            new("eCommerce:Customers:0023", "Mã NHÂN VIÊN đã tồn tại ⇒ chọn mã khác.", true),
        ["IX_SetStaffs_TenantId_IdentityUserId"] =
            new("eCommerce:Customers:0023",
                "Tài khoản này ĐÃ gắn với một nhân viên khác ⇒ một tài khoản chỉ được một nhân viên.", true),
        ["IX_SetRoleDataScopes_TenantId_RoleName"] =
            new("eCommerce:Customers:0023",
                "Vai trò này ĐÃ có phạm vi dữ liệu ⇒ sửa dòng cũ thay vì thêm dòng thứ hai.", true),
        // ── MEDIA SẢN PHẨM (`CAT-003` ADR-12, 16/10/2026) ─────────────────────────────────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: đặt ảnh chính là thao tác
        // *"đọc ảnh chính hiện tại → bỏ đánh dấu → đánh dấu ảnh mới"*; hai request ĐỒNG THỜI
        // (double-click, hai tab, hai nhân viên) **cùng** thấy *"chưa có ảnh chính"* ⇒ **cả hai** đánh dấu.
        // 🔑 Mã riêng `DaCoAnhChinh` (`CAT-003` §6.3 = `0204`; KHÔNG mượn `0011` = *"thiếu thông tin bắt buộc"*):
        // ca này cần chỉ dẫn *"bỏ đánh dấu ảnh chính hiện tại trước"* — khác hẳn *"điền thêm trường"*.
        // ⚠️ Ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT` là index
        // **mất tác dụng im lặng** (xem chú thích migration `Cat003_ProductMedia`).
        ["IX_CatProductMedia_MotAnhChinh"] =
            new(eCommerceConsts.ErrorCodes.Catalog.DaCoAnhChinh,
                "Sản phẩm này ĐÃ có ảnh chính ⇒ bỏ đánh dấu ảnh chính hiện tại TRƯỚC khi đặt ảnh mới.", true),
        // ── HIỂN THỊ THEO KÊNH (`CAT-003` ADR-08, 16/10/2026) ────────────────────────────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: đặt trạng thái là thao tác
        // *"đọc bản ghi hiện tại → quyết định → ghi"*; hai request ĐỒNG THỜI (double-click, hai tab)
        // **cùng** đọc thấy *"chưa có bản ghi"* ⇒ **cả hai** `INSERT`.
        // 🔑 Mã `eCommerce:Catalog:0205` (KHÔNG mượn `0011` = *"thiếu thông tin bắt buộc"*): ca này cần chỉ dẫn
        // *"cặp `(sản phẩm, kênh)` này ĐÃ có cấu hình hiển thị ⇒ SỬA bản ghi đó, đừng tạo mới"*.
        // ⚠️ Ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT` là index
        // **mất tác dụng im lặng** (xem chú thích migration `Cat003_ProductChannelVisibility`).
        ["IX_CatProductChannelVisibilities_TenantId_SanPham_Kenh"] =
            new(eCommerceConsts.ErrorCodes.Catalog.ChuyenTrangThaiHienThiKhongHopLe,
                "Cặp (sản phẩm, kênh) này ĐÃ có cấu hình hiển thị ⇒ SỬA bản ghi hiện có, KHÔNG tạo bản ghi thứ hai.", true),
        ["IX_CusGroups_TenantId_Code"] =
            new("eCommerce:Customers:0008",
                "Mã nhóm khách này ĐÃ tồn tại trong tenant ⇒ chọn mã khác (KHÔNG tạo hai nhóm cùng mã).", true),

        // ── ĐỐI SOÁT (`REC-001`) ────────────────────────────────────────────────────────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: job chạy lại / hai instance cùng quét
        // (khoá phân tán hết hạn) / đường ghi tay đều có thể chốt **cùng một cặp `(kho, SKU)`** trong một lượt.
        // Trước đây là **500** ⇒ client **không phân biệt** *"đã ghi rồi"* với *"hệ thống hỏng"* ⇒ **chạy lại**.
        // 🔑 Mã `eCommerce:Recon:0001` (KHÔNG mượn mã miền kho — bài học `0040`/`0042`).
        ["IX_ReconRunMismatches_TenantId_Run_Kho_Sku"] =
            new("eCommerce:Recon:0001",
                "Lượt đối soát này ĐÃ ghi dòng lệch cho đúng cặp (kho, SKU) đó ⇒ không ghi lần nữa.", true),

        // ── PRICING: idempotency + sổ giải trình (ADR-13) ────────────────────────────────────────
        ["IX_PrcPriceCalculationRecords_TenantId_IdempotencyKey"] =
            new("eCommerce:Pricing:0006",
                "Khoá idempotency này ĐÃ được dùng ⇒ gọi lại sẽ trả kết quả đã lưu.", true),
        ["IX_PrcPriceLists_TenantId_Code_EffectiveFrom"] =
            new("eCommerce:Pricing:0002", "Bảng giá cùng mã + ngày hiệu lực đã tồn tại.", true),
        ["IX_PrcTierPriceSets_TenantId_Code_EffectiveFrom"] =
            new("eCommerce:Pricing:0002", "Bộ bậc thang cùng mã + ngày hiệu lực đã tồn tại.", true),
        ["IX_PrcTierPrices_TenantId_SetId_Sku_MinQty"] =
            new("eCommerce:Pricing:0008", "Bậc thang TRÙNG `MinQuantity` cho SKU này.", true),

        // ── PRICING: GIÁ VỐN (`S12`, 28/10/2026 — `PrcCostPrices`) ──────────────────────────────
        // 📌 Ràng buộc này CHẶN MỘT HÀNH VI HỢP LỆ VỀ NGHIỆP VỤ: người nhập (hoặc job import NCC sau này)
        // khai giá vốn cho cùng `(SKU, ngày bắt đầu)` **lần hai** — có thể chỉ là **bấm hai lần** / import lại
        // cùng tệp. Trước đây là `500` ⇒ người dùng **không phân biệt** *"đã có giá vốn cho kỳ đó"* với
        // *"hệ thống hỏng"* ⇒ **nhập lại** ⇒ vòng lặp. 🔑 Mã `0009` (KHÔNG mượn `0002` = *"bảng giá thiếu dòng"*):
        // câu trả lời đúng là *"sửa dòng giá vốn đang có"*, không phải *"sửa bảng giá"*.
        // ⚠️ Ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT` là index **mất tác
        // dụng im lặng** (xem chú thích migration `Gd1S12_CostPrice`).
        ["IX_PrcCostPrices_TenantId_Sku_EffectiveFrom"] =
            new("eCommerce:Pricing:0009",
                "Đã có GIÁ VỐN cho SKU này bắt đầu từ ngày đó ⇒ sửa dòng đang có thay vì thêm dòng thứ hai.", true),
        // 🚨 Ba `CHECK` dưới đây là **hàng rào phòng vệ chiều sâu** (`PRC-001` §5.2). Tầng domain đã ném
        // `Pricing:0009` trước ⇒ tới được DB nghĩa là có **đường ghi TẮT qua domain** (SQL tay, import sau này),
        // tức là **bug**, không phải một hành vi nghiệp vụ cần mã riêng. 🔒 Vẫn **phải** ánh xạ: có ánh xạ thì
        // ca đó trả **403 kèm SQLSTATE + tên ràng buộc** (tra được ngay) thay vì `500` mù.
        ["CK_PrcCostPrices_Amount_KhongAm"] =
            new(MaChung,
                "Giá vốn sẽ bị ÂM ⇒ lãi gộp cao hơn sự thật. Chỉ đến được DB nếu có đường ghi bỏ qua tầng domain.", false),
        ["CK_PrcCostPrices_EffectiveRange"] =
            new(MaChung,
                "Giá vốn có kỳ hiệu lực NGƯỢC (kết thúc trước khi bắt đầu) ⇒ dòng này không bao giờ có hiệu lực.", false),
        ["CK_PrcCostPrices_Currency_HopLe"] =
            new(MaChung,
                "Mã tiền tệ của giá vốn KHÔNG đúng ISO-4217 (3 ký tự HOA) ⇒ mọi phép so sánh tiền sẽ vô nghĩa.", false),

        // ── KHO: NGÂN SÁCH TỒN THEO KÊNH (`S13`, 28/10/2026 — `INV-003` · `InvStockAllotments`) ────────────
        // 📌 CHẶN một hành vi **hợp lệ về nghiệp vụ**: hai request đồng thời (hoặc hai tab) cùng cấp ngân sách
        // cho một `(kho, SKU, kênh)` ⇒ trước đây là `500`; client **không phân biệt** *"đã có ngân sách"* với
        // *"hệ thống hỏng"*. 🔑 Mã `0049` (KHÔNG mượn `0045` = *"hạn mức theo kênh đã tồn tại"* — đó là bảng
        // `InvChannelLimits`, **trần bán**, khác **ngân sách tồn**).
        ["IX_InvStockAllotments_TenantId_Kho_Sku_Kenh"] =
            new("eCommerce:Inventory:0049",
                "Đã có NGÂN SÁCH TỒN cho đúng (kho, SKU, kênh) này ⇒ sửa dòng đang có thay vì thêm dòng mới.", true),
        // 🚨 Khoá idempotency của **sổ cái ngân sách** — chặn **nhân đôi ngân sách** khi import/retry.
        ["IX_InvStockAllotmentLedgers_TenantId_IdempotencyKey"] =
            new("eCommerce:Inventory:0049",
                "Khoá idempotency này ĐÃ được dùng cho một lần thay đổi ngân sách ⇒ gọi lại KHÔNG ghi thêm.", true),
        // 🚨 Bốn `CHECK` dưới đây là **hàng rào phòng vệ chiều sâu** (`INV-003` §5.3). Tầng domain đã ném
        // `0049` trước ⇒ tới được DB nghĩa là có **đường ghi TẮT qua domain** (SQL tay), tức là **bug**.
        // 🔒 Vẫn phải ánh xạ: trả 403 kèm tên ràng buộc thay vì `500` mù.
        ["CK_InvStockAllotments_SoLuong_KhongAm"] =
            new(MaChung, "Ngân sách tồn hoặc phần đang giữ chỗ bị ÂM ⇒ ATP không xác định.", false),
        ["CK_InvStockAllotments_Reserved_KhongVuotAllotted"] =
            new(MaChung,
                "Phần đang giữ chỗ VƯỢT ngân sách ⇒ ATP âm (bán nhiều hơn kênh được cấp).", false),
        ["CK_InvStockAllotments_DongBang_CoDauVet"] =
            new(MaChung,
                "Ngân sách ở trạng thái `Frozen` mà THIẾU người/thời điểm đóng băng ⇒ không trả lời được ai đã ngừng bán kênh.", false),
        ["CK_InvStockAllotments_Nha_CoLyDo"] =
            new(MaChung,
                "Ngân sách đã NHẢ mà thiếu lý do ⇒ không đối soát được vì sao kênh hết hàng.", false),
        ["CK_OrdOrderLines_ReturnedQuantity_HopLe"] =
            new(MaChung,
                "Số lượng ĐÃ TRẢ của dòng đơn vượt số đã mua ⇒ dữ liệu trả hàng không hợp lệ.", false),
        ["CK_OrdReturns_RefundedAmount_KhongAm"] =
            new(MaChung, "Tiền hoàn của phiếu trả bị ÂM ⇒ dữ liệu tiền không hợp lệ.", false),
        ["CK_OrdReturns_NhanHang_CoMoc"] =
            new(MaChung, "Phiếu ở trạng thái ĐÃ NHẬN HÀNG mà thiếu mốc thời gian nhận.", false),
        ["CK_OrdReturns_Dong_CoMoc"] =
            new(MaChung, "Phiếu ĐÃ ĐÓNG mà thiếu mốc thời gian đóng.", false),
        ["CK_OrdReturnLines_SoLuong_HopLe"] =
            new(MaChung, "Dòng trả có số lượng ≤ 0 ⇒ vô nghĩa.", false),
        ["CK_OrdReturnLines_Nhan_HopLe"] =
            new(MaChung, "Số lượng ĐÃ NHẬN của dòng trả nằm ngoài [0, Quantity].", false),
        ["CK_OrdReturnLines_Disposition_ChiSauKhiNhan"] =
            new(MaChung, "Chọn cách xử lý hàng (Restock/Damaged) khi CHƯA nhận hàng.", false),
        ["CK_OrdReturnHistory_PhaiDoiTrangThai"] =
            new(MaChung, "Lịch sử phiếu trả ghi một chuyển dịch KHÔNG đổi trạng thái (from = to).", false),

        // ── 🆕 `WP-05` (03/11/2026) — TIỀN/KHỐI LƯỢNG CỦA ĐƠN ──────────────────────────────────
        // 📌 Hàng rào phòng vệ chiều sâu: `Order.DatVanChuyen` đã ném `eCommerce:Order:0011` trước ⇒ tới được
        // DB nghĩa là có **đường ghi TẮT** qua domain (SQL tay / import Nhanh), tức là **bug** — không phải
        // hành vi nghiệp vụ cần mã riêng. Vẫn **phải** ánh xạ: ca đó trả 403 kèm tên ràng buộc, không phải 500 mù.
        ["CK_OrdOrders_TienVaKhoiLuong_KhongAm"] =
            new(MaChung,
                "COD / phí ship / khối lượng của đơn bị ÂM ⇒ dữ liệu tiền không hợp lệ. Chỉ đến được DB nếu có đường ghi bỏ qua tầng domain.", false),

        // ── BÁN HÀNG: PHIẾU TRẢ HÀNG (`S14`, 28/10/2026 — `SAL-006`) ──────────────────────────────
        // 🚨 Bốn unique index là **hàng rào chống trả trùng/trả hai lần**; mất mệnh đề `NULLS NOT DISTINCT` thì
        // khi `TenantId = NULL` (1 tenant) chúng **vô hiệu im lặng** ⇒ cùng một yêu cầu tạo **hai phiếu trả**
        // ⇒ hoàn tiền & nhập kho **gấp đôi**. 🔑 Mã `Sales:0010` (không mượn `Order:*` — aggregate khác).
        ["IX_OrdReturns_TenantId_ReturnNumber"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Mã phiếu trả đã tồn tại trong tenant ⇒ sinh mã khác.", true),
        ["IX_OrdReturns_TenantId_IdempotencyKey"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Yêu cầu trả hàng này ĐÃ được ghi nhận (trùng khoá idempotency) ⇒ không tạo phiếu thứ hai.", true),
        ["IX_OrdReturnLines_TenantId_ReturnId_OrderLineId"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Dòng đơn này ĐÃ có trong phiếu trả ⇒ sửa dòng đang có thay vì thêm dòng mới.", true),
        ["IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter"] =
            new(MaChung,
                "Đã có lịch sử cho đúng phiên bản này của trục ⇒ thao tác bị huỷ, KHÔNG chuyển trạng thái.", true),

        // ── `SAL-006` — trục tiền của phiếu trả và chứng từ hoàn. Domain chặn trước; tới được DB là do chạy
        // đua hoặc có đường ghi tắt.
        ["IX_OrdRefunds_TenantId_ReturnId_AttemptNo"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Lần hoàn này của phiếu trả ĐÃ được ghi nhận ⇒ không ghi lần thứ hai.", true),
        ["IX_OrdRefunds_TenantId_IdempotencyKey"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Yêu cầu hoàn tiền này ĐÃ được ghi nhận (trùng khoá idempotency).", true),
        ["IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Mã hoàn tiền của cổng này ĐÃ gắn với một chứng từ khác.", true),
        ["IX_OrdRefunds_TenantId_ReturnId_Open"] =
            new(eCommerceConsts.ErrorCodes.PhieuTraKhongHopLe,
                "Phiếu trả đang có một lần hoàn tiền chưa ngã ngũ ⇒ không hoàn thêm.", true),
        ["CK_OrdRefunds_Amount_Duong"] =
            new(MaChung, "Số tiền của chứng từ hoàn phải > 0.", false),
        ["CK_OrdRefunds_HoanTay_CoChungTu"] =
            new(eCommerceConsts.ErrorCodes.HoanTayThieuChungTu, "Hoàn tiền tay phải có chứng từ.", false),
        ["CK_OrdRefunds_ThanhCong_CoBangChung"] =
            new(MaChung, "Chứng từ hoàn `Succeeded` mà không có mã cổng lẫn chứng từ.", false),
        ["CK_OrdReturns_Dong_TienDaXong"] =
            new(eCommerceConsts.ErrorCodes.TienHoanChuaNgaNgu,
                "Phiếu trả đóng khi tiền hoàn chưa ngã ngũ.", false),
        ["CK_OrdReturnLines_Snapshot_HopLe"] =
            new(MaChung, "Số đã trả trước cộng số trả lần này vượt số đã mua của dòng đơn.", false),

        // ── CATALOG ──────────────────────────────────────────────────────────────────────────────
        ["IX_CatProducts_TenantId_Sku"] =
            new("eCommerce:Catalog:0004", "SKU đã tồn tại.", true),
        ["IX_CatCategories_TenantId_ParentId_Slug"] =
            new("eCommerce:Catalog:0020", "Danh mục trùng `Slug` trong cùng danh mục cha.", true),

        // ── THANH TOÁN: `PayTransactions` + `PayRefunds` (`S5` — `PAY-001` **F-PAY-4** + §11 #2) ──────────
        // 🚨 **ĐÂY LÀ NỢ `F-PAY-4` ĐƯỢC TRẢ MỘT PHẦN, VÀ LÝ DO PHẢI TRẢ NGAY Ở `S5` CHỨ KHÔNG PHẢI SAU:**
        // trước `S5` hai index đầu **nằm trong danh sách trắng** với lý do *"chưa có đường ghi GĐ1 chạm tới"*.
        // 📌 Lý do đó **hết đúng** ngay khi `S5` dựng endpoint IPN: IPN gửi **trùng/song song** là **hành vi
        // bình thường của cổng** (at-least-once), và trước đây nó rơi về mã chung `eCommerce:Db:0001` ⇒ CSKH
        // đọc *"dữ liệu vi phạm ràng buộc"* thay vì *"giao dịch này đã được ghi rồi"*. 🔒 **Một lý do sai trong
        // danh sách trắng làm cả cơ chế mất giá trị** — nên nó phải được sửa **trong cùng PR** đã làm lý do đó sai.
        //
        // ⚠️ **Mã vẫn là `MaChung` (QUYẾT ĐỊNH CÓ Ý THỨC, KHÔNG PHẢI BỎ DỞ):** `D6` nói *"code là nguồn sự thật"*
        // ⇒ đặt mã nghiệp vụ mới (`0011`…) là **thay đổi hợp đồng với client**, việc của **BA** — không phải
        // việc mà một phiên code tự quyết (đúng `PAY-001` §16.3 #6, cùng họ). ✅ Cái **được** sửa ngay là
        // **thông điệp**: nó nói đúng chuyện gì xảy ra và phải làm gì, thay vì câu chung chung.
        // 📌 Nợ còn lại ghi ở `PAY-001` §16.4: *"cấp mã riêng cho 2 index của `PayTransactions`"*.
        ["IX_PayTransactions_TenantId_ProviderCode_MerchantReference"] =
            new(MaChung,
                "Mã tham chiếu (vnp_TxnRef) này ĐÃ có giao dịch trong cùng tenant + cổng ⇒ KHÔNG tạo giao dịch " +
                "thứ hai. Nếu đây là lần thử lại: dùng lại giao dịch đang có (`TaoGiaoDichAsync` làm việc đó).", true),
        ["IX_PayTransactions_TenantId_ProviderCode_IdempotencyKey"] =
            new(MaChung,
                "Giao dịch này của cổng ĐÃ được ghi nhận rồi (trùng `IdempotencyKey`) ⇒ IPN gửi lặp, KHÔNG ghi " +
                "lần hai. 📌 Đây là hành vi ĐÚNG của chống trùng, không phải lỗi cần sửa.", true),
        ["IX_PayRefunds_TenantId_PaymentTransactionId_RefundRequestId"] =
            new("eCommerce:Payment:0010",
                "Đã có DÒNG HOÀN TIỀN cho đúng lần thứ tự này của giao dịch ⇒ KHÔNG tạo lần hoàn thứ hai " +
                "(hoàn trùng là mất tiền thật). Kiểm `PayRefunds` của giao dịch trước khi gửi lại.", true),
        // 🚨 **Ba `CHECK` về TIỀN** — hàng rào phòng vệ chiều sâu (`PAY-001` §5.3 + §11 #2). Tầng domain **đã**
        // ném mã riêng (`0002` hoàn vượt, `0004` số tiền ≤ 0) ⇒ để DB nổ nghĩa là có **đường ghi TẮT** qua
        // domain, tức là **bug**, không phải một hành vi nghiệp vụ cần mã riêng. 🔑 Nhưng vẫn **phải** ánh xạ:
        // có ánh xạ thì ca đó trả **403 kèm SQLSTATE + tên ràng buộc** (tra được ngay) thay vì `500` mù.
        ["CK_PayTransactions_RefundedAmount_KhongAm"] =
            new(MaChung,
                "Tổng đã hoàn của giao dịch sẽ bị ÂM ⇒ dữ liệu tiền không hợp lệ (số âm còn GIẢM tổng đã hoàn " +
                "⇒ che mất một lần hoàn đã xảy ra).", false),
        ["CK_PayTransactions_RefundedAmount_KhongVuotAmount"] =
            new(MaChung,
                "Tổng đã hoàn VƯỢT số tiền đã thu của giao dịch ⇒ vi phạm bất biến tiền (hoàn nhiều hơn nhận). " +
                "📌 Bất biến này cũng được kiểm ở `PaymentTransaction.RegisterRefund`; tới được DB nghĩa là có " +
                "đường ghi tắt qua domain.", false),
        ["CK_PayRefunds_Amount_Duong"] =
            new(MaChung,
                "Dòng hoàn tiền có số tiền ≤ 0 ⇒ vô nghĩa (và số âm sẽ làm giảm tổng đã hoàn).", false),

        // ── 🆕 `WP-06` (04/11/2026) — POS: HOÁ ĐƠN BÁN LẺ · CA · TRẢ HÀNG ─────────────────────────
        // 🚨 Ba unique index dưới đây là **hàng rào CHỐNG MẤT TIỀN THẬT** của quầy:
        //   • `ClientBillId` trùng ⇒ **POS offline gửi lại tạo hoá đơn thứ hai** ⇒ khách bị tính tiền hai lần;
        //   • `Number` trùng ⇒ hai hoá đơn cùng số ⇒ đối chiếu két/hoá đơn giấy không khớp;
        //   • ca mở trùng ⇒ hai ca trên một quầy ⇒ `ExpectedCash` của cả hai đều sai, không quy được trách nhiệm.
        // ⚠️ Cả ba đều là ca NẶNG của lỗi C4/F1: `TenantId` có thể `NULL` ⇒ thiếu `NULLS NOT DISTINCT` thì
        // index **mất tác dụng IM LẶNG** (migration `Wp06_Pos_BanLe` viết tay mệnh đề đó).
        ["IX_PosRetailBills_TenantId_ClientBillId"] =
            new(eCommerce.Pos.PosErrorCodes.HoaDonDaTonTaiTheoKhoa,
                "Hoá đơn cho khoá này (ClientBillId) ĐÃ tồn tại ⇒ KHÔNG tạo hoá đơn thứ hai. " +
                "Tra lại theo ClientBillId để lấy hoá đơn đã lưu.", true),
        ["IX_PosRetailBills_TenantId_Number"] =
            new(eCommerce.Pos.PosErrorCodes.SoHoaDonTrung,
                "Số hoá đơn đã tồn tại ⇒ gửi lại để được cấp số mới (không phải lỗi nghiệp vụ).", true),
        ["IX_PosRetailReturns_TenantId_Number"] =
            new(eCommerce.Pos.PosErrorCodes.SoPhieuTraTrung,
                "Số phiếu trả đã tồn tại ⇒ gửi lại để được cấp số mới.", true),
        ["IX_PosCashSessions_TenantId_Number"] =
            new(eCommerce.Pos.PosErrorCodes.SoCaTrung,
                "Số ca đã tồn tại ⇒ gửi lại để được cấp số mới.", true),
        ["IX_PosCashSessions_TenantId_WarehouseId_DangMo"] =
            new(eCommerce.Pos.PosErrorCodes.DaCoCaDangMo,
                "Quầy này ĐANG CÓ CA MỞ ⇒ kết ca cũ trước khi mở ca mới (hai ca cùng lúc làm lệch két).", true),

        // 📌 Các `CHECK` dưới đây là **hàng rào CUỐI** cho đường ghi tắt (SQL tay/import/đồng bộ sai). Domain
        // đã ném mã riêng trước ⇒ tới được DB nghĩa là có **đường ghi bỏ qua domain**, tức là **bug**.
        // 🔒 Vẫn **phải** ánh xạ: ca đó trả 403 kèm tên ràng buộc (tra được ngay) thay vì `500` mù.
        ["CK_PosRetailBills_Tien_KhongAm"] =
            new(MaChung, "Một cột TIỀN của hoá đơn bán lẻ bị ÂM ⇒ dữ liệu tiền không hợp lệ.", false),
        // 🔑 Ánh xạ sang mã **0024-cùng-họ nghiệp vụ** (`0004` = chiết khấu hai tầng): đây là luật Nhanh §5.1,
        // client cần câu *"bỏ chiết khấu dòng"*, không phải *"dữ liệu vi phạm ràng buộc"*.
        ["CK_PosRetailBills_ChietKhau_MotTang"] =
            new(eCommerce.Pos.PosErrorCodes.ChietKhauHaiTang,
                "Một hoá đơn chỉ được chiết khấu THEO DÒNG **hoặc** THEO TỔNG, KHÔNG cả hai.", false),
        ["CK_PosRetailBills_No_CoHan"] =
            new(eCommerce.Pos.PosErrorCodes.ThieuThongTinCongNo,
                "Hoá đơn còn NỢ mà THIẾU hạn thanh toán ⇒ khoản phải thu không đòi được.", false),
        ["CK_PosRetailBills_Huy_CoMoc"] =
            new(MaChung, "Hoá đơn ở trạng thái ĐÃ HUỶ mà thiếu mốc thời gian/lý do huỷ.", false),
        ["CK_PosRetailBillLines_SoLuong_Duong"] =
            new(eCommerce.Pos.PosErrorCodes.SoLuongKhongHopLe, "Số lượng dòng hoá đơn phải LỚN HƠN 0.", false),
        ["CK_PosRetailBillLines_DaTra_HopLe"] =
            new(eCommerce.Pos.PosErrorCodes.TraVuotSoDaMua,
                "Số lượng ĐÃ TRẢ của dòng hoá đơn vượt số đã mua ⇒ dữ liệu trả hàng không hợp lệ.", false),
        ["CK_PosRetailBillLines_Tien_KhongAm"] =
            new(eCommerce.Pos.PosErrorCodes.TienKhongHopLe,
                "Đơn giá/chiết khấu/thành tiền của dòng hoá đơn bị ÂM.", false),
        ["CK_PosRetailBillPayments_Tien_KhongAm"] =
            new(eCommerce.Pos.PosErrorCodes.TienKhongHopLe, "Số tiền một dòng thanh toán bị ÂM.", false),
        ["CK_PosCashSessions_Tien_KhongAm"] =
            new(eCommerce.Pos.PosErrorCodes.TienCaKhongHopLe, "Một cột TIỀN của ca thu ngân bị ÂM.", false),
        ["CK_PosCashSessions_KetCa_CoMoc"] =
            new(MaChung, "Ca ở trạng thái ĐÃ KẾT mà thiếu mốc thời gian/người kết ca.", false),
        ["CK_PosRetailReturns_Tien_KhongAm"] =
            new(eCommerce.Pos.PosErrorCodes.TienHoanKhongHopLe, "Một cột TIỀN của phiếu trả bị ÂM.", false),
        // 🚨 Bất biến §5.4: `hàng trả = giảm nợ + hoàn tiền + phí` — sai một đồng là **hai sổ lệch nhau**
        // (kho nhập đủ hàng, tiền chỉ trả một phần) mà không có lỗi nào khi đọc.
        ["CK_PosRetailReturns_Tien_CanBang"] =
            new(eCommerce.Pos.PosErrorCodes.TienHoanKhongHopLe,
                "Tiền phiếu trả KHÔNG CÂN: hàng trả ≠ giảm nợ + hoàn tiền + phí.", false),
        ["CK_PosRetailReturnLines_SoLuong_Duong"] =
            new(eCommerce.Pos.PosErrorCodes.PhieuTraThieuDong, "Số lượng dòng trả phải LỚN HƠN 0.", false),
        ["CK_PosRetailReturnLines_Tien_KhongAm"] =
            new(eCommerce.Pos.PosErrorCodes.TienHoanKhongHopLe, "Đơn giá/tiền hoàn của dòng trả bị ÂM.", false)
    };

    /// <summary>Mã SQLSTATE của PostgreSQL mà ta xử lý.</summary>
    public static bool LaViPhamDuyNhat(string? sqlState) => sqlState == "23505";

    /// <summary>Mã SQLSTATE vi phạm `CHECK`.</summary>
    public static bool LaViPhamCheck(string? sqlState) => sqlState == "23514";

    /// <summary>Mã SQLSTATE vi phạm khoá ngoại.</summary>
    public static bool LaViPhamKhoaNgoai(string? sqlState) => sqlState == "23503";

    /// <summary>
    /// Ánh xạ. `sqlState` **bắt buộc** phải là một trong ba loại trên, nếu không ⇒ trả `null`
    /// (để lỗi thật **nổi lên như `500`** — **KHÔNG** nuốt lỗi hệ thống thành lỗi nghiệp vụ).
    /// 🚨 Đây là ranh giới quan trọng: chỉ ánh xạ **vi phạm ràng buộc dữ liệu**, không ánh xạ lỗi hạ tầng.
    /// </summary>
    public static KetQua? AnhXa(string? sqlState, string? tenRangBuoc)
    {
        if (!LaViPhamDuyNhat(sqlState) && !LaViPhamCheck(sqlState) && !LaViPhamKhoaNgoai(sqlState))
        {
            return null;
        }

        var laDuyNhat = LaViPhamDuyNhat(sqlState);

        if (tenRangBuoc is not null && TheoRangBuoc.TryGetValue(tenRangBuoc, out var kq))
        {
            return kq with { LaViPhamDuyNhat = laDuyNhat };
        }

        // Không nhận ra tên ràng buộc ⇒ mã CHUNG (vẫn là lỗi dữ liệu, KHÔNG phải `500`).
        return new KetQua(
            MaChung,
            LaViPhamKhoaNgoai(sqlState)
                ? "Dữ liệu tham chiếu KHÔNG tồn tại (khoá ngoại) ⇒ thao tác bị từ chối."
                : "Dữ liệu vi phạm ràng buộc toàn vẹn của hệ thống ⇒ thao tác bị từ chối.",
            laDuyNhat);
    }

    /// <summary>Tên các ràng buộc **đã có ánh xạ** — dùng cho test bảo trì (phát hiện thiếu sót).</summary>
    public static IReadOnlyCollection<string> CacRangBuocDaAnhXa => TheoRangBuoc.Keys;
}



namespace eCommerce.Reporting;

/// <summary>
/// **PHÉP CHIẾU (PROJECTION) CỦA READ-MODEL** — `WP-26`, `REP-001` `D-271`.
///
/// 🔒 Số là **hợp đồng dữ liệu** (`D-17`/`D-6`): lưu DB dạng số, **CHỈ THÊM Ở CUỐI**.
/// 📌 `BanHang` gộp **hai** nguồn doanh thu (`BanLe` + `DonHang`); `TonKho` là ảnh trạng thái hiện tại.
/// </summary>
public enum RepProjection : short
{
    /// <summary>0 — doanh thu bán hàng (bán lẻ + đơn hàng).</summary>
    BanHang = 0,

    /// <summary>1 — ảnh tồn kho (trạng thái hiện tại, không phải lịch sử — `D-47` ⑦).</summary>
    TonKho = 1,

    /// <summary>2 — tồn cuối từng ngày, dựng lại được từ sổ cái (`REP-003-arch` §5.1).</summary>
    TonKhoNgay = 2,

    /// <summary>3 — vòng quay theo kỳ; ô của một ngày là mọi kỳ có `PeriodEnd` = ngày đó (`D-723`).</summary>
    VongQuay = 3,

    /// <summary>4 — hiệu suất kênh theo ngày.</summary>
    HieuSuatKenh = 4
}

/// <summary>
/// **TRẠNG THÁI MỘT LƯỢT CHẠY** (`RepRunLog`) — `REP-001` §3.1. Mọi chuyển sai NÉM `0015`.
/// 🔒 Số cố định, chỉ thêm ở cuối. `Skipped` **dự trữ** cho `WP-26` (§6.3, `docDeviation #5`).
/// </summary>
public enum RepRunStatus : short
{
    Queued = 0,
    Running = 1,
    Succeeded = 2,
    PartiallySucceeded = 3,
    Failed = 4,
    Skipped = 5
}

/// <summary>
/// **TRẠNG THÁI KỲ KẾ TOÁN** (`RepPeriodClose`) — `REP-001` §3.3.
/// ⚠️ `DaChot = 2` được **hằng hoá** trong ràng buộc `EXCLUDE USING gist` (migration) — KHÔNG đổi số.
/// </summary>
public enum RepPeriodStatus : short
{
    Mo = 0,
    DangChot = 1,
    DaChot = 2,
    DaMoLai = 3
}

/// <summary>
/// **LOẠI LỆCH SỐ** (`RepConsistencyCheck`) — `REP-001` BR-012. 🔒 Chỉ thêm ở cuối.
/// </summary>
public enum RepMismatchKind : short
{
    SoDong = 0,
    DoanhThu = 1,
    SoChungTu = 2,
    AnhTonKho = 3,

    /// <summary>4 — sự kiện đến muộn rơi vào kỳ đã chốt (không có số — `ExpectedValue`/`ActualValue` NULL).</summary>
    SuKienTre = 4,

    /// <summary>5 — lệch số lượng (`REP-003`).</summary>
    SoLuong = 5,

    /// <summary>6 — lệch giá trị tiền (`REP-003`, `D-728`).</summary>
    GiaTri = 6
}

/// <summary>
/// Tiện ích trên <see cref="RepProjection"/>. Mọi hàm kể đủ từng giá trị và NÉM với giá trị lạ: giá trị mới không được rơi
/// im lặng vào nhánh doanh thu hay tồn kho (`rep-003` §3 R1).
/// </summary>
public static class RepProjectionExtensions
{
    /// <summary>Mã chuỗi ổn định, dùng trong khoá phân tán, khoá idempotency và nhãn metric (KHÔNG dịch theo ngôn ngữ).</summary>
    public static string MaChuoi(this RepProjection projection) => projection switch
    {
        RepProjection.BanHang => "ban-hang",
        RepProjection.TonKho => "ton-kho",
        RepProjection.TonKhoNgay => "ton-kho-ngay",
        RepProjection.VongQuay => "vong-quay",
        RepProjection.HieuSuatKenh => "hieu-suat-kenh",
        _ => throw GiaTriLa(projection)
    };

    /// <summary>`true` nếu phép chiếu là doanh thu (bán lẻ + đơn hàng) của `REP-002`.</summary>
    public static bool LaDoanhThu(this RepProjection projection) => projection switch
    {
        RepProjection.BanHang => true,
        RepProjection.TonKho or RepProjection.TonKhoNgay or RepProjection.VongQuay or RepProjection.HieuSuatKenh => false,
        _ => throw GiaTriLa(projection)
    };

    /// <summary>`true` nếu là phép chiếu của `REP-003`, tức chịu công tắc `Reporting:BaoCaoTonKhoKenh`.</summary>
    public static bool LaRep003(this RepProjection projection) => projection switch
    {
        RepProjection.TonKhoNgay or RepProjection.VongQuay or RepProjection.HieuSuatKenh => true,
        RepProjection.BanHang or RepProjection.TonKho => false,
        _ => throw GiaTriLa(projection)
    };

    private static ArgumentOutOfRangeException GiaTriLa(RepProjection projection)
        => new(nameof(projection), projection, "Phép chiếu không khai.");
}

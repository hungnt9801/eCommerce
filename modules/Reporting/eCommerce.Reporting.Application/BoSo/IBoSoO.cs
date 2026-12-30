namespace eCommerce.Reporting;

/// <summary>
/// **BỘ SO MỘT PHÉP CHIẾU** (`REP-003-arch` §5.6): một cài đặt cho mỗi <see cref="RepProjection"/>. Transient, một thể hiện cho
/// MỘT lượt đối chiếu vì bộ so được giữ trạng thái giữa các ngày. Đọc, không ghi.
/// </summary>
public interface IBoSoO
{
    RepProjection Projection { get; }

    /// <summary>Số đo của bộ so tồn ngày (NFR-013); bộ so khác trả `null`.</summary>
    ThoiGianSoTon? ThoiGian => null;

    /// <summary>So nguồn với read-model của <paramref name="ngay"/>. Bên gọi đi ngày tăng dần tới <paramref name="denNgay"/>.</summary>
    Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default);

    /// <summary>
    /// Đọc trước phần nguồn đắt của ngày <paramref name="tuNgay"/>, TRƯỚC khoá kỳ chốt (`REP-003-arch` §5.6 bậc B1). Chỉ đọc,
    /// không so. Bên cài phải tự kiểm lại số đã đọc khi so. Mặc định không làm gì.
    /// </summary>
    Task QuetTruocAsync(DateOnly tuNgay, CancellationToken ct = default) => Task.CompletedTask;

    /// <summary>
    /// Từ đây, khi so ngày D được đọc trước ngày D+1 (không quá <paramref name="denNgay"/>) trên kết nối khác (`REP-003-arch`
    /// §5.6 bậc B2). Chỉ chốt kỳ gọi: đọc ngoài giao dịch chỉ đúng khi bên gọi giữ khoá kỳ chốt. Bên gọi PHẢI gọi
    /// <see cref="DungDocTruocAsync"/> khi xong, kể cả lúc lỗi. Mặc định không làm gì.
    /// </summary>
    void BatDocTruoc(DateOnly denNgay)
    {
    }

    /// <summary>Huỷ phần đọc trước còn dở và CHỜ nó dừng hẳn. Không ném, để lỗi gốc của bên gọi đi ra. Mặc định không làm gì.</summary>
    ValueTask DungDocTruocAsync() => ValueTask.CompletedTask;
}

/// <summary>Thời gian cộng dồn bốn phần của bộ so `TonKhoNgay` trong một lượt đối chiếu.</summary>
public sealed class ThoiGianSoTon
{
    /// <summary>Phần đọc số dư chạy trong <see cref="IBoSoO.SoNgayAsync"/>: khi chốt kỳ là phần dưới khoá.</summary>
    public TimeSpan SoDu { get; set; }

    public TimeSpan PhatSinh { get; set; }

    public TimeSpan GiaVon { get; set; }

    public TimeSpan ReadModel { get; set; }

    /// <summary>Lượt quét số dư trước khoá, không nằm trong <see cref="SoDu"/>.</summary>
    public TimeSpan SoDuTruocKhoa { get; set; }

    /// <summary>Số quét trước bị bỏ vì có bút toán ghi lùi, đã quét lại dưới khoá.</summary>
    public bool QuetLaiDuoiKhoa { get; set; }
}

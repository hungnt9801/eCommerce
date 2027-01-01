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
}

/// <summary>Thời gian cộng dồn bốn phần của bộ so `TonKhoNgay`.</summary>
public sealed class ThoiGianSoTon
{
    public TimeSpan SoDu { get; set; }

    public TimeSpan PhatSinh { get; set; }

    public TimeSpan GiaVon { get; set; }

    public TimeSpan ReadModel { get; set; }

    /// <summary>Cộng số đo của một bộ so; `null` (bộ so khác `TonKhoNgay`) thì bỏ qua.</summary>
    public void Cong(ThoiGianSoTon? them)
    {
        if (them is null)
        {
            return;
        }

        SoDu += them.SoDu;
        PhatSinh += them.PhatSinh;
        GiaVon += them.GiaVon;
        ReadModel += them.ReadModel;
    }
}

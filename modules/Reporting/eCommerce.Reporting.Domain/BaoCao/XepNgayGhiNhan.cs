namespace eCommerce.Reporting;

/// <summary>Lý do một đơn được (hoặc không được) xếp vào một ngày. Không lưu DB.</summary>
public enum LoaiXepNgay
{
    GiuNguyen = 0,
    NgayGiao = 1,
    NgayXacNhan = 2,
    BiKyChotChan = 3,
    KhongCoVanDon = 4,
    GiuOMo = 5
}

/// <summary>Hai mốc của vận đơn đại diện cho đơn: lúc giao và lúc đối soát xác nhận.</summary>
public readonly record struct MocVanDon(DateTime MocGiaoUtc, DateTime XacNhanUtc)
{
    /// <summary>Mốc dựng từ ngày tạo đơn (nguồn `DonHang` chưa theo mốc giao); chỉ <see cref="TuNgayTao"/> đặt `true`.</summary>
    public bool TheoNgayTao { get; init; }

    public static MocVanDon TuNgayTao(DateTime creationTimeUtc) => new(creationTimeUtc, creationTimeUtc) { TheoNgayTao = true };
}

/// <summary>`Ngay` trống ⇔ `KhongCoVanDon`. Với `BiKyChotChan` là ngày giao, chỉ đối chiếu dùng; đường ghi phải ném.</summary>
public readonly record struct KetQuaXepNgay(LoaiXepNgay Loai, DateOnly? Ngay);

/// <summary>
/// **XẾP NGÀY GHI NHẬN CỦA MỘT ĐƠN** — hàm thuần dùng chung cho job, rebuild và đối chiếu (`REP-002-arch` §5.1, `D-683`).
/// Hai cài đặt riêng làm mọi kỳ cũ báo lệch giả. Đơn huỷ xử lý ở bên gọi.
/// </summary>
public static class XepNgayGhiNhan
{
    /// <summary>Xét theo thứ tự, dừng ở điều kiện đầu tiên đúng.</summary>
    /// <param name="ngayFactHienCo">Ngày của fact đang lưu cho đơn; thuộc kỳ đã chốt thì giữ nguyên, kể cả khi không có vận đơn.</param>
    public static KetQuaXepNgay Tinh(MocVanDon? vanDon, DateOnly? ngayFactHienCo, IReadOnlyList<KyDaChot> kyDaChot, int gioLech)
    {
        ArgumentNullException.ThrowIfNull(kyDaChot);

        if (ngayFactHienCo is { } cu && LuatKyChot.TimKy(kyDaChot, cu) is not null)
        {
            return new KetQuaXepNgay(LoaiXepNgay.GiuNguyen, cu);
        }

        if (vanDon is not { } moc)
        {
            return new KetQuaXepNgay(LoaiXepNgay.KhongCoVanDon, null);
        }

        var ngayGiao = NgayKinhDoanh.TuUtc(moc.MocGiaoUtc, gioLech);

        if (LuatKyChot.TimKy(kyDaChot, ngayGiao) is null)
        {
            return new KetQuaXepNgay(LoaiXepNgay.NgayGiao, ngayGiao);
        }

        var ngayXacNhan = NgayKinhDoanh.TuUtc(moc.XacNhanUtc, gioLech);

        if (LuatKyChot.TimKy(kyDaChot, ngayXacNhan) is null)
        {
            return new KetQuaXepNgay(LoaiXepNgay.NgayXacNhan, ngayXacNhan);
        }

        // `D-707`: ngày tạo đã chốt mà fact đang ở ô mở (chắc chắn mở, ngày chốt đã dừng ở điều kiện đầu) thì giữ đơn ở đó.
        // Ném ở đây làm cả lượt lùi, kể cả doanh thu `BanLe`.
        return moc.TheoNgayTao && ngayFactHienCo is { } dangMo
            ? new KetQuaXepNgay(LoaiXepNgay.GiuOMo, dangMo)
            : new KetQuaXepNgay(LoaiXepNgay.BiKyChotChan, ngayGiao);
    }
}

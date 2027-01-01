namespace eCommerce.Reporting;

/// <summary>Lượng nhập của một (kho, SKU) đã cộng theo nhóm tuổi; nhập = mua vào + chuyển đến + khách trả.</summary>
public readonly record struct NhapTheoTuoi(
    decimal Tu0Den30, decimal Tu31Den60, decimal Tu61Den90, decimal Tu91Den180, decimal Tren180);

/// <summary>Tồn chia theo tuổi. Sáu nhóm, kể cả <see cref="KhongRo"/>, cộng lại bằng <see cref="TonCuoi"/>.</summary>
public readonly record struct TuoiTon(
    decimal TonCuoi, decimal Tu0Den30, decimal Tu31Den60, decimal Tu61Den90, decimal Tu91Den180, decimal Tren180, decimal KhongRo)
{
    public TuoiTon Cong(TuoiTon khac)
        => new(
            TonCuoi + khac.TonCuoi,
            Tu0Den30 + khac.Tu0Den30,
            Tu31Den60 + khac.Tu31Den60,
            Tu61Den90 + khac.Tu61Den90,
            Tu91Den180 + khac.Tu91Den180,
            Tren180 + khac.Tren180,
            KhongRo + khac.KhongRo);
}

/// <summary>
/// Ngày nhập đầu tiên của bốn nhóm đầu: 0–30 là <c>[Tu30, D]</c>, 31–60 là <c>[Tu60, Tu30)</c>, 61–90 là <c>[Tu90, Tu60)</c>,
/// 91–180 là <c>[Tu180, Tu90)</c>; trước <see cref="Tu180"/> là trên 180 ngày.
/// </summary>
public readonly record struct MocTuoiTon(DateOnly Tu30, DateOnly Tu60, DateOnly Tu90, DateOnly Tu180);

/// <summary>
/// **TUỔI TỒN** của một (kho, SKU) (`rep-003` §6.1, `D-725`): tồn cuối ngày xem trừ dần từ lần nhập gần nhất trở về trước.
/// Phần không tìm thấy lần nhập là "không rõ tuổi", không dồn vào trên 180 ngày.
/// </summary>
public static class TinhTuoiTon
{
    public static MocTuoiTon Moc(DateOnly ngayXem)
        => new(ngayXem.AddDays(-30), ngayXem.AddDays(-60), ngayXem.AddDays(-90), ngayXem.AddDays(-180));

    /// <summary>
    /// Nhóm gần lấy trước nên mỗi nhóm nhận số nhỏ hơn giữa phần tồn còn lại và tổng nhập của nhóm, trùng với trừ từng ngày.
    /// Phải gọi cho từng (kho, SKU) rồi mới cộng (`D-762` (6)). Số âm là dữ liệu hỏng nên ném, không kẹp `0`.
    /// </summary>
    public static TuoiTon Tinh(decimal tonCuoi, NhapTheoTuoi nhap)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tonCuoi);

        var conLai = tonCuoi;

        decimal Lay(decimal nhapCuaNhom)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(nhapCuaNhom, nameof(nhap));
            var lay = Math.Min(conLai, nhapCuaNhom);
            conLai -= lay;
            return lay;
        }

        var nhom1 = Lay(nhap.Tu0Den30);
        var nhom2 = Lay(nhap.Tu31Den60);
        var nhom3 = Lay(nhap.Tu61Den90);
        var nhom4 = Lay(nhap.Tu91Den180);
        var nhom5 = Lay(nhap.Tren180);

        return new TuoiTon(tonCuoi, nhom1, nhom2, nhom3, nhom4, nhom5, conLai);
    }
}

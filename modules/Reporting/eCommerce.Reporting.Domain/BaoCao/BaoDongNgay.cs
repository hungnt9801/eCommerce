using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>Phần của một đơn mà việc xếp ngày cần biết; bộ nạp ở tầng Application kèm thêm chứng từ.</summary>
/// <param name="NgayCu">Các ngày đang có fact `DonHang` của đơn. Bình thường 0 hoặc 1 phần tử.</param>
public record DonCanXep(Guid OrderId, bool DaHuy, MocVanDon? VanDon, IReadOnlyList<DateOnly> NgayCu);

/// <param name="CacNgay">Bao đóng S, tăng dần: mọi ngày phải tính lại và thay ô trong cùng một UoW.</param>
/// <param name="DonTheoNgay">Đơn góp doanh thu theo ngày đích. Ngày trong `CacNgay` mà vắng ở đây là ô rỗng.</param>
/// <param name="SoDonGiuNguyen">Số đơn giữ fact ở kỳ đã chốt, theo ngày fact; bên gọi log, không ghi.</param>
/// <param name="SoDonGiuOMo">Số đơn giữ ở ô mở vì ngày tạo đã chốt (`D-707`), theo ngày của ô; đã nằm trong `DonTheoNgay`.</param>
public sealed record KetQuaBaoDong<TDon>(
    IReadOnlyList<DateOnly> CacNgay,
    IReadOnlyDictionary<DateOnly, IReadOnlyList<TDon>> DonTheoNgay,
    IReadOnlyDictionary<DateOnly, int> SoDonGiuNguyen,
    IReadOnlyDictionary<DateOnly, int> SoDonGiuOMo)
    where TDon : DonCanXep;

/// <summary>
/// **BAO ĐÓNG S** (`REP-002-arch` §5.4): một đơn đổi ngày kéo cả ô cũ lẫn ô mới vào cùng lượt, nên không dòng nào nằm ở hai ô
/// (`23505`) hay mất khỏi cả hai. Không tự đọc dữ liệu: mọi lần đọc đi qua bộ nạp của bên gọi.
/// </summary>
public static class BaoDongNgay
{
    /// <param name="ngayYeuCau">Ngày phải tính (gọi có `tu`/`den`, hoặc rebuild); lượt tự động theo mốc giao để rỗng.</param>
    /// <param name="donMam">Đơn đã nạp trước vòng lặp; lượt có ngày yêu cầu để rỗng.</param>
    /// <param name="napUngVien">Mọi đơn có thể thuộc ô của một ngày, gồm cả đơn đang có fact ở ô đó. Gọi một lần cho mỗi ngày của S.</param>
    /// <exception cref="BusinessException">
    /// `Reports:0011` khi một đơn hoặc một ngày của S bị kỳ đã chốt chặn; `Reports:0003` khi S vượt trần một lượt.
    /// </exception>
    public static async Task<KetQuaBaoDong<TDon>> TinhAsync<TDon>(
        IEnumerable<DateOnly> ngayYeuCau,
        IReadOnlyList<TDon> donMam,
        Func<DateOnly, Task<IReadOnlyList<TDon>>> napUngVien,
        IReadOnlyList<KyDaChot> kyDaChot,
        int gioLech)
        where TDon : DonCanXep
    {
        ArgumentNullException.ThrowIfNull(ngayYeuCau);
        ArgumentNullException.ThrowIfNull(donMam);
        ArgumentNullException.ThrowIfNull(napUngVien);
        ArgumentNullException.ThrowIfNull(kyDaChot);

        var hangDoi = new SortedSet<DateOnly>(ngayYeuCau);
        var yeuCau = hangDoi.ToHashSet();
        var s = new SortedSet<DateOnly>();
        var daXep = new HashSet<Guid>();
        var theoNgay = new Dictionary<DateOnly, List<TDon>>();
        var giuNguyen = new Dictionary<DateOnly, int>();
        var giuOMo = new Dictionary<DateOnly, int>();

        void CanTinh(DateOnly ngay)
        {
            if (!s.Contains(ngay))
            {
                hangDoi.Add(ngay);
            }
        }

        void XepDon(TDon don)
        {
            if (!daXep.Add(don.OrderId))
            {
                return;
            }

            // Ô mở đang chứa fact của đơn phải tính lại, kể cả đơn đã huỷ: không thì dòng đó ở lại doanh thu.
            foreach (var cu in don.NgayCu.Where(x => LuatKyChot.TimKy(kyDaChot, x) is null))
            {
                CanTinh(cu);
            }

            if (don.DaHuy)
            {
                return;
            }

            var kq = Xep(don, kyDaChot, gioLech);

            switch (kq.Loai)
            {
                case LoaiXepNgay.GiuNguyen:
                    giuNguyen[kq.Ngay!.Value] = giuNguyen.GetValueOrDefault(kq.Ngay!.Value) + 1;
                    break;

                case LoaiXepNgay.KhongCoVanDon:
                    break;

                case LoaiXepNgay.BiKyChotChan:
                    LuatKyChot.ChanNeuDaChot(kyDaChot, kq.Ngay!.Value);
                    break;

                default:
                    if (kq.Loai == LoaiXepNgay.GiuOMo)
                    {
                        giuOMo[kq.Ngay!.Value] = giuOMo.GetValueOrDefault(kq.Ngay!.Value) + 1;
                    }

                    var ngay = kq.Ngay!.Value;

                    if (!theoNgay.TryGetValue(ngay, out var ds))
                    {
                        theoNgay[ngay] = ds = [];
                    }

                    ds.Add(don);
                    CanTinh(ngay);
                    break;
            }
        }

        // Đơn thuộc ô của một ngày: đang có fact ở đó hoặc ngày ghi nhận là ngày đó. Đơn bị kỳ chốt chặn vẫn tính là thuộc để `XepDon` ném.
        bool ThuocO(TDon don, DateOnly ngay)
        {
            if (don.NgayCu.Contains(ngay))
            {
                return true;
            }

            if (don.DaHuy)
            {
                return false;
            }

            var kq = Xep(don, kyDaChot, gioLech);

            return kq.Loai == LoaiXepNgay.BiKyChotChan || kq.Ngay == ngay;
        }

        foreach (var don in donMam)
        {
            XepDon(don);
        }

        while (hangDoi.Count > 0)
        {
            var ngay = hangDoi.Min;
            hangDoi.Remove(ngay);
            s.Add(ngay);
            ChanNeuQuaTran(s);

            // Ngày do bao đóng kéo thêm chỉ nhận đơn thuộc ô của nó: nhận cả đơn ngày khác thì đơn ấy kéo tiếp S, lan ngược hết khoảng mở.
            // Ngày được yêu cầu nhận mọi ứng viên: lượt gọi tay đẩy được mốc, đơn bỏ lại ở đó không còn đơn mầm nào nhặt.
            var nhanMoiUngVien = yeuCau.Contains(ngay);

            foreach (var don in await napUngVien(ngay))
            {
                if (nhanMoiUngVien || ThuocO(don, ngay))
                {
                    XepDon(don);
                }
            }
        }

        // Hàng rào cuối: không ô nào của S được xoá nếu ngày đã chốt.
        foreach (var ngay in s)
        {
            LuatKyChot.ChanNeuDaChot(kyDaChot, ngay);
        }

        return new KetQuaBaoDong<TDon>(
            s.ToList(), theoNgay.ToDictionary(x => x.Key, x => (IReadOnlyList<TDon>)x.Value), giuNguyen, giuOMo);
    }

    /// <summary>Ngày ghi nhận của một đơn chưa huỷ. Đường ghi và đối chiếu cùng gọi để đơn có hai ngày fact cho cùng kết quả.</summary>
    public static KetQuaXepNgay Xep(DonCanXep don, IReadOnlyList<KyDaChot> kyDaChot, int gioLech)
    {
        ArgumentNullException.ThrowIfNull(don);
        ArgumentNullException.ThrowIfNull(kyDaChot);

        // Fact nằm ở hai ngày là dữ liệu hỏng: ngày đã chốt (nếu có) quyết định.
        var ngayFact = don.NgayCu.Where(x => LuatKyChot.TimKy(kyDaChot, x) is not null)
            .Concat(don.NgayCu)
            .Select(x => (DateOnly?)x)
            .FirstOrDefault();

        return XepNgayGhiNhan.Tinh(don.VanDon, ngayFact, kyDaChot, gioLech);
    }

    private static void ChanNeuQuaTran(SortedSet<DateOnly> s)
    {
        if (s.Count > KhoangTongHop.SoNgayToiDa)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangQuaDai)
                .WithData("tu", s.Min)
                .WithData("den", s.Max)
                .WithData("soNgay", s.Count)
                .WithData("toiDa", KhoangTongHop.SoNgayToiDa)
                .WithData("lyDo", "Số ngày phải tính lại vượt trần một lượt — chia khoảng nhỏ hơn rồi chạy lại.");
        }
    }
}

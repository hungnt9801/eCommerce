using eCommerce.Kernel.Money;

namespace eCommerce.Reporting;

/// <summary>Một ô `(ngày, nguồn)` của bảng tổng hợp trong phạm vi đọc.</summary>
public sealed record OLaiGop(
    DateOnly Ngay,
    NguonBaoCao Nguon,
    int SoChungTu,
    decimal DoanhThu,
    decimal ChietKhauChungTu,
    decimal? PhiSan,
    decimal? PhiShip,
    int? SoDonCoPhiSan,
    int? SoDonThieuPhiShip,
    int? SoDonThieuPhiSan)
{
    /// <summary>Ô tổng hợp trước khi có cột phí (năm cột phí cùng trống).</summary>
    public bool ThieuPhi => PhiSan is null;
}

/// <summary>Các dòng fact cùng ô, SKU, số lượng và đơn giá vốn. `ThanhTien` là tổng của cả nhóm, `SoLuong` là của một dòng.</summary>
public sealed record NhomDongLaiGop(
    DateOnly Ngay, NguonBaoCao Nguon, string Sku, decimal SoLuong, decimal? DonGiaVon, int SoDong, decimal ThanhTien);

/// <summary>Số liệu lãi gộp của một phạm vi. Số trống nghĩa là chưa biết.</summary>
public sealed record SoLieuLaiGop
{
    public required decimal DoanhThu { get; init; }

    public required decimal ChietKhauChungTu { get; init; }

    public required decimal? GiaVon { get; init; }

    public required decimal? PhiSan { get; init; }

    public required decimal? PhiShip { get; init; }

    public required int? SoDonThieuPhiShip { get; init; }

    public required int? SoDonThieuPhiSan { get; init; }

    public required int SoChungTuDonHang { get; init; }

    public required decimal? LaiGop { get; init; }

    public required decimal? TyLeLaiGop { get; init; }

    public required bool CostMissing { get; init; }

    public required bool SettlementPending { get; init; }

    public required bool FeesNotAggregated { get; init; }

    public required bool ReadModelBeforeGrossMargin { get; init; }

    public required bool OrderLevelFeesNotAllocated { get; init; }
}

/// <summary>Số liệu của một SKU. `LaiGopDong` là trước chiết khấu chứng từ và phí cấp đơn.</summary>
public sealed record HangLaiGop(string Sku, decimal SoLuong, decimal ThanhTien, decimal? GiaVon, bool CostMissing, decimal? LaiGopDong);

public sealed record CauNoiLaiGop(decimal TongLaiGopDong, decimal ChietKhauChungTu, decimal PhiSan, decimal PhiShip, decimal LaiGop);

/// <summary>
/// **GỘP LÃI GỘP LÚC ĐỌC** (`REP-002` §6.1, `D-570`, `D-571`): hàm thuần trên các ô và nhóm dòng của một phạm vi. Số chưa biết lan
/// thành trống; không bao giờ thay bằng `0`.
/// </summary>
public static class TongHopLaiGop
{
    /// <param name="locSku">Người gọi lọc theo SKU ⇒ không có lãi gộp sau phí.</param>
    public static SoLieuLaiGop TinhPhamVi(
        IReadOnlyCollection<OLaiGop> cacO,
        IReadOnlyCollection<NhomDongLaiGop> dong,
        IReadOnlyList<KyDaChot> kyChot,
        bool locSku,
        IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(cacO);
        ArgumentNullException.ThrowIfNull(dong);
        ArgumentNullException.ThrowIfNull(kyChot);

        var oThieuPhi = OThieuPhi(cacO);
        var chuaTongHop = false;
        var truocLaiGop = false;

        foreach (var (ngay, _) in oThieuPhi)
        {
            if (LuatKyChot.TimKy(kyChot, ngay) is null)
            {
                chuaTongHop = true;
            }
            else
            {
                truocLaiGop = true;
            }
        }

        // Dòng của ô chưa có cột phí mang `CostMissing` chỉ vì giá trị mặc định của migration, nên không bật cờ.
        var thieuGiaVon = dong.Any(x => x.DonGiaVon is null && !oThieuPhi.Contains((x.Ngay, x.Nguon)));

        var doanhThu = Money.Vnd(cacO.Sum(x => x.DoanhThu));
        var giaVon = GiaVon(dong, oThieuPhi, lamTron);
        var phiSan = CongPhi(cacO.Select(x => x.PhiSan));
        var phiShip = CongPhi(cacO.Select(x => x.PhiShip));
        var laiGop = locSku || thieuGiaVon || chuaTongHop || truocLaiGop
            ? null
            : TinhLaiGop.LaiGop(doanhThu, giaVon, phiSan, phiShip);

        return new SoLieuLaiGop
        {
            DoanhThu = doanhThu.Amount,
            ChietKhauChungTu = cacO.Sum(x => x.ChietKhauChungTu),
            GiaVon = giaVon?.Amount,
            PhiSan = phiSan?.Amount,
            PhiShip = phiShip?.Amount,
            SoDonThieuPhiShip = CongSoDem(cacO.Select(x => x.SoDonThieuPhiShip)),
            SoDonThieuPhiSan = CongSoDem(cacO.Select(x => x.SoDonThieuPhiSan)),
            SoChungTuDonHang = cacO.Where(x => x.Nguon == NguonBaoCao.DonHang).Sum(x => x.SoChungTu),
            LaiGop = laiGop?.Amount,
            TyLeLaiGop = laiGop is null || doanhThu.IsZero ? null : Money.TyLe(laiGop, doanhThu),
            CostMissing = thieuGiaVon,
            SettlementPending = cacO.Sum(x => x.SoDonCoPhiSan ?? 0) > 0,
            FeesNotAggregated = chuaTongHop,
            ReadModelBeforeGrossMargin = truocLaiGop,
            OrderLevelFeesNotAllocated = locSku
        };
    }

    /// <summary>Hàng SKU của phạm vi, thành tiền giảm dần rồi SKU.</summary>
    public static IReadOnlyList<HangLaiGop> TheoSku(
        IReadOnlyCollection<OLaiGop> cacO, IReadOnlyCollection<NhomDongLaiGop> dong, IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(cacO);
        ArgumentNullException.ThrowIfNull(dong);

        var oThieuPhi = OThieuPhi(cacO);

        return dong
            .GroupBy(x => x.Sku, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var nhom = g.ToList();
                var thanhTien = Money.Vnd(nhom.Sum(x => x.ThanhTien));
                var giaVon = GiaVon(nhom, oThieuPhi, lamTron);

                return new HangLaiGop(
                    nhom.Select(x => x.Sku).Order(StringComparer.Ordinal).First(),
                    nhom.Sum(x => x.SoLuong * x.SoDong),
                    thanhTien.Amount,
                    giaVon?.Amount,
                    nhom.Any(x => x.DonGiaVon is null && !oThieuPhi.Contains((x.Ngay, x.Nguon))),
                    giaVon is null ? null : (thanhTien - giaVon).Amount);
            })
            .OrderByDescending(x => x.ThanhTien)
            .ThenBy(x => x.Sku, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Các số hạng của `Σ lãi gộp dòng − chiết khấu chứng từ − phí sàn − phí ship = lãi gộp kỳ`. Trống khi lọc SKU, thiếu giá vốn hoặc có
    /// ô chưa có phí. `LaiGop` là số của kỳ, không tính lại từ các số hạng: tính lại thì đẳng thức luôn đúng và che mất chỗ lệch.
    /// </summary>
    /// <param name="hang">Hàng của MỌI SKU trong phạm vi, không phải trang đang xem.</param>
    public static CauNoiLaiGop? CauNoi(SoLieuLaiGop tong, IReadOnlyCollection<HangLaiGop> hang)
    {
        ArgumentNullException.ThrowIfNull(tong);
        ArgumentNullException.ThrowIfNull(hang);

        // Lãi gộp kỳ có số nghĩa là không lọc SKU, đủ giá vốn và mọi ô đã có phí.
        if (tong.LaiGop is not { } laiGop || tong.PhiSan is not { } phiSan || tong.PhiShip is not { } phiShip)
        {
            return null;
        }

        var tongDong = Money.Zero(Currency.Vnd);

        foreach (var x in hang)
        {
            if (x.LaiGopDong is not { } laiGopDong)
            {
                return null;
            }

            tongDong += Money.Vnd(laiGopDong);
        }

        return new CauNoiLaiGop(tongDong.Amount, tong.ChietKhauChungTu, phiSan, phiShip, laiGop);
    }

    private static HashSet<(DateOnly Ngay, NguonBaoCao Nguon)> OThieuPhi(IReadOnlyCollection<OLaiGop> cacO)
        => cacO.Where(x => x.ThieuPhi).Select(x => (x.Ngay, x.Nguon)).ToHashSet();

    private static Money? GiaVon(
        IReadOnlyCollection<NhomDongLaiGop> dong, HashSet<(DateOnly Ngay, NguonBaoCao Nguon)> oThieuPhi, IRoundingPolicy lamTron)
        => dong.Any(x => oThieuPhi.Contains((x.Ngay, x.Nguon)))
            ? null
            : TinhLaiGop.GiaVon(dong.Select(x => new NhomGiaVon(x.SoLuong, x.DonGiaVon, x.SoDong)), lamTron);

    private static Money? CongPhi(IEnumerable<decimal?> so)
    {
        var tong = Money.Zero(Currency.Vnd);

        foreach (var x in so)
        {
            if (x is not { } co)
            {
                return null;
            }

            tong += Money.Vnd(co);
        }

        return tong;
    }

    private static int? CongSoDem(IEnumerable<int?> so)
    {
        var tong = 0;

        foreach (var x in so)
        {
            if (x is not { } co)
            {
                return null;
            }

            tong += co;
        }

        return tong;
    }
}

using eCommerce.Inventory.Reporting;
using eCommerce.Reporting.Inventory;
using static eCommerce.Reporting.ChuTrongTep;

namespace eCommerce.Reporting;

/// <summary>
/// Nội dung tệp tồn kho luân chuyển của một kỳ, hàm thuần (`REP-003` §0.1 D12). Không tính số mới ngoài dòng tổng.
/// </summary>
public static class TepTonKho
{
    /// <param name="trang">Phạm vi và cờ đọc; danh sách của nó không dùng.</param>
    /// <param name="dong">Có giá vốn thì mỗi phần tử phải là <see cref="InventoryTurnoverCostDto"/>.</param>
    /// <param name="tenKho">Mã, tên theo id kho; id vắng mặt thì ghi chính id và `—`.</param>
    /// <param name="kyCoSo">Kỳ có dòng vòng quay nào không, không kể bộ lọc.</param>
    public static IReadOnlyList<IReadOnlyList<object?>> Dung(
        InventoryReportPageDto<InventoryTurnoverDto> trang,
        ExportInventoryTurnoverInput loc,
        IReadOnlyList<(InventoryTurnoverDto So, Guid RunId)> dong,
        bool coGiaVon,
        IReadOnlyDictionary<Guid, WarehouseNameDto> tenKho,
        bool kyCoSo)
    {
        ArgumentNullException.ThrowIfNull(trang);
        ArgumentNullException.ThrowIfNull(loc);
        ArgumentNullException.ThrowIfNull(dong);
        ArgumentNullException.ThrowIfNull(tenKho);

        var tep = new List<IReadOnlyList<object?>>
        {
            Dong("Báo cáo tồn kho luân chuyển"),
            Dong($"Kỳ: {Ngay(trang.TuNgay)} – {Ngay(trang.DenNgay)}"),
            Dong($"Số liệu tồn kho tính đến hết ngày {Ngay(trang.DenNgay)}")
        };

        var boLoc = BoLoc(loc, tenKho);

        if (boLoc is not null)
        {
            tep.Add(Dong(boLoc));
        }

        tep.AddRange(NhanCuaTrang(trang).Select(x => Dong(x)));

        if (trang.PeriodNotEnded)
        {
            tep.Add(Dong($"Kỳ chưa kết thúc, có số từ ngày {Ngay(trang.DenNgay.AddDays(1))}"));
        }
        else if (dong.Count == 0 && !trang.ReadModelBeforeChannelReport)
        {
            tep.Add(Dong(kyCoSo
                ? "Không có dòng nào khớp bộ lọc"
                : "Kỳ này chưa được tổng hợp — xem Vận hành tổng hợp"));
        }

        tep.Add(Dong());

        var tieuDe = new List<object?>
        {
            "Mã kho", "Tên kho", "SKU", "Tồn đầu kỳ", "Tồn cuối kỳ", "Tồn bình quân", "Vòng quay", "Ngày tồn kho", "Phân loại",
            "Số ngày có số"
        };

        if (coGiaVon)
        {
            tieuDe.AddRange(["Giá vốn hàng bán (VND)", "Giá trị tồn đầu kỳ (VND)", "Giá trị tồn cuối kỳ (VND)"]);
        }

        tieuDe.AddRange(["Ghi chú", CotRunId]);
        tep.Add(tieuDe);

        var soNgayKy = trang.DenNgay.DayNumber - trang.TuNgay.DayNumber + 1;

        foreach (var (x, runId) in dong)
        {
            var kho = tenKho.GetValueOrDefault(x.WarehouseId);
            var o = new List<object?>
            {
                kho?.Code ?? x.WarehouseId.ToString(), kho?.Name ?? ChuaBiet, x.Sku, x.OpeningQty, x.ClosingQty, x.AverageQty,
                So(x.TurnoverRatio), So(x.DaysOfInventory), PhanLoai(x), x.CoveredDays
            };

            if (coGiaVon)
            {
                var tien = (InventoryTurnoverCostDto)x;
                o.AddRange([So(tien.CogsAmount), So(tien.OpeningValueAmount), So(tien.ClosingValueAmount)]);
            }

            o.AddRange([GhiChu(x, soNgayKy), runId.ToString()]);
            tep.Add(o);
        }

        if (dong.Count > 0)
        {
            tep.Add(DongTong(dong.Select(x => x.So).ToList(), coGiaVon));
        }

        return tep;
    }

    private static IReadOnlyList<object?> DongTong(IReadOnlyList<InventoryTurnoverDto> dong, bool coGiaVon)
    {
        var tong = new List<object?>
        {
            "Tổng", null, null, dong.Sum(x => x.OpeningQty), dong.Sum(x => x.ClosingQty), dong.Sum(x => x.AverageQty), ChuaBiet,
            ChuaBiet, null, null
        };
        var ghiChu = new List<string> { "Không cộng vòng quay và ngày tồn kho" };

        if (coGiaVon)
        {
            var tien = dong.Cast<InventoryTurnoverCostDto>().ToList();
            tong.AddRange(
            [
                So(TongHoacTrong(tien.Select(x => x.CogsAmount))),
                So(TongHoacTrong(tien.Select(x => x.OpeningValueAmount))),
                So(TongHoacTrong(tien.Select(x => x.ClosingValueAmount)))
            ]);
        }

        var thieu = dong.Count(x => x.CostMissing);

        if (thieu > 0)
        {
            ghiChu.Add($"Thiếu giá vốn ở {thieu} dòng");
        }

        // Ô cuối là RunId: để trống nhưng vẫn phải có, dòng "Tổng" đủ số ô như tiêu đề.
        tong.AddRange([string.Join("; ", ghiChu), null]);
        return tong;
    }

    /// <summary>Một dòng trống giá vốn thì tổng trống; `SUM` bỏ qua ô trống sẽ ra số thiếu mà không ai biết.</summary>
    private static decimal? TongHoacTrong(IEnumerable<decimal?> so)
    {
        var tong = 0m;

        foreach (var x in so)
        {
            if (x is not { } v)
            {
                return null;
            }

            tong += v;
        }

        return tong;
    }

    private static string? NhanThieu(InventoryTurnoverDto x)
        => x.FactLinesWithoutWarehouse > 0 ? "chưa biết đơn xuất từ kho nào"
            : x.CostMissing ? "chưa có giá vốn — đã duyệt giá vốn thì cần tính lại báo cáo"
            : null;

    private static string PhanLoai(InventoryTurnoverDto x)
        => x.MovementClass switch
        {
            MovementClass.Fast => "Bán nhanh",
            MovementClass.Moving => "Trung bình",
            MovementClass.Slow => "Bán chậm",
            MovementClass.Dead => "Hàng chết",
            MovementClass.Unclassified => x.FactLinesWithoutWarehouse > 0 ? "chưa biết đơn xuất từ kho nào"
                : x.CostMissing ? "chưa phân loại — thiếu giá vốn"
                : "chưa phân loại",
            _ => throw new ArgumentOutOfRangeException(nameof(x), x.MovementClass, "Lớp luân chuyển lạ.")
        };

    private static string GhiChu(InventoryTurnoverDto x, int soNgayKy)
    {
        var ghiChu = new List<string>();

        if (NhanThieu(x) is { } thieu)
        {
            ghiChu.Add(thieu);
        }
        else if (x.TurnoverRatio is null)
        {
            ghiChu.Add("không tính được vòng quay: giá trị tồn bình quân bằng 0");
        }
        else if (x.DaysOfInventory is null)
        {
            ghiChu.Add("không tính được ngày tồn kho: vòng quay bằng 0");
        }

        if (x.CoveredDays < soNgayKy)
        {
            ghiChu.Add($"thiếu dữ liệu {soNgayKy - x.CoveredDays} ngày trong kỳ");
        }

        return string.Join("; ", ghiChu);
    }

    private static string? BoLoc(ExportInventoryTurnoverInput loc, IReadOnlyDictionary<Guid, WarehouseNameDto> tenKho)
    {
        var phan = new List<string>();

        if (loc.WarehouseId is { } kho)
        {
            phan.Add(tenKho.GetValueOrDefault(kho) is { } ten ? $"kho = {ten.Code} – {ten.Name}" : $"kho = {kho}");
        }

        if (!string.IsNullOrWhiteSpace(loc.Sku))
        {
            phan.Add($"SKU = {loc.Sku.Trim()}");
        }

        if (loc.MovementClass is { } lop)
        {
            phan.Add($"phân loại = {lop}");
        }

        return phan.Count == 0 ? null : "Bộ lọc: " + string.Join("; ", phan);
    }

    private static IEnumerable<string> NhanCuaTrang(InventoryReportPageDto<InventoryTurnoverDto> trang)
    {
        if (trang.ReadModelBeforeGrossMargin)
        {
            yield return KyChotTruocLaiGop;
        }

        if (trang.FeesNotAggregated)
        {
            yield return PhiChuaTongHop;
        }

        if (trang.ReadModelBeforeChannelReport)
        {
            yield return KyChotTruocBaoCao;
        }

        if (trang.HasOpenMismatch)
        {
            yield return ConLech;
        }
    }
}

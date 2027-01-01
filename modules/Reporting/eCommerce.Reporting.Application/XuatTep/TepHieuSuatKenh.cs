using System.Globalization;
using eCommerce.Reporting.Channels;
using static eCommerce.Reporting.ChuTrongTep;

namespace eCommerce.Reporting;

/// <summary>Nội dung tệp hiệu suất kênh, hàm thuần (`REP-003` §0.1 D12). Số tổng lấy từ <see cref="GopOKenh"/>.</summary>
public static class TepHieuSuatKenh
{
    public const string CotTienHoan = "Tiền đã hoàn trong ngày";

    public const string NhanTienHoan =
        CotTienHoan + ": đã gồm thuế; chưa trừ vào doanh thu ròng và lãi gộp; có thể là của đơn bán ngày trước";

    /// <param name="phamVi">Phạm vi, độ mới và cờ đọc.</param>
    /// <param name="dong">Có lãi gộp thì mỗi phần tử phải là <see cref="ChannelPerformanceMarginDto"/>.</param>
    /// <param name="tong">Số gộp của đúng các ô trong <paramref name="dong"/>; `null` khi không có ô nào.</param>
    /// <param name="kyCoSo">Khoảng có ô kênh nào không, không kể bộ lọc.</param>
    public static IReadOnlyList<IReadOnlyList<object?>> Dung(
        ChannelReportDto phamVi,
        ExportChannelPerformanceInput loc,
        IReadOnlyList<(ChannelPerformanceDto So, Guid RunId)> dong,
        SoGopKenh? tong,
        bool coLaiGop,
        int gioLechUtc,
        bool kyCoSo)
    {
        ArgumentNullException.ThrowIfNull(phamVi);
        ArgumentNullException.ThrowIfNull(loc);
        ArgumentNullException.ThrowIfNull(dong);

        var tep = new List<IReadOnlyList<object?>>
        {
            Dong("Báo cáo hiệu suất kênh"),
            Dong($"Kỳ: {Ngay(phamVi.TuNgay)} – {Ngay(phamVi.DenNgay)}. Đơn vị tiền: VND"),
            Dong(DoMoi(phamVi, gioLechUtc))
        };

        var boLoc = BoLoc(loc);

        if (boLoc is not null)
        {
            tep.Add(Dong(boLoc));
        }

        tep.Add(Dong("Doanh thu ròng — chưa VAT, chưa gồm phí ship thu khách"));
        tep.Add(Dong(NhanTienHoan));
        tep.Add(Dong("AOV — doanh thu ròng / số đơn tính doanh thu"));

        if (coLaiGop)
        {
            tep.Add(Dong("Lãi gộp 2 — sau phí sàn và phí ship trả hãng; doanh thu ròng chưa gồm phí ship thu khách "
                         + "(xem cột Phí ship thu)"));
        }

        tep.AddRange(NhanCuaPhamVi(phamVi, tong is not null).Select(x => Dong(x)));

        if (tong is null && !phamVi.ReadModelBeforeChannelReport)
        {
            tep.Add(Dong(kyCoSo
                ? "Không có dòng nào khớp bộ lọc"
                : "Kỳ này chưa được tổng hợp — xem Vận hành tổng hợp"));
        }

        tep.Add(Dong());

        var tieuDe = new List<object?>
        {
            "Ngày", "Kênh", "Shop", "Đơn tạo trong ngày", "Đơn huỷ phát sinh trong ngày", "Đơn hoàn phát sinh trong ngày",
            "SL bán", "Doanh thu gộp", "Giảm giá", "Thuế", "Phí sàn dự kiến", "Phí sàn thực tế", "Doanh thu ròng", CotTienHoan,
            "Số đơn tính doanh thu", "AOV", "Phí ship thu"
        };

        if (coLaiGop)
        {
            // Đứng ngay sau "Phí ship thu" (`REP-003` §10).
            tieuDe.AddRange(["Lãi gộp 1 (trước phí)", "Lãi gộp 2 (sau phí)"]);
        }

        tieuDe.AddRange(["Ghi chú", CotRunId]);
        tep.Add(tieuDe);

        foreach (var (x, runId) in dong)
        {
            var o = new List<object?>
            {
                Ngay(x.BusinessDate), x.ChannelCode,
                x.ChannelShopId is null ? null : x.ChannelShopName ?? ChuaBiet,
                x.GrossOrders, x.CancelledOrders, x.ReturnedOrders, x.UnitsSold, x.GrossRevenueAmount, x.DiscountAmount,
                x.TaxAmount, So(x.ChannelFeeEstimatedAmount), So(x.ChannelFeeActualAmount), x.NetRevenueAmount, x.RefundAmount,
                x.RevenueOrderCount, So(x.AovAmount), x.ShippingCollectedAmount
            };

            if (coLaiGop)
            {
                var lai = (ChannelPerformanceMarginDto)x;
                o.AddRange([So(lai.GrossMargin1Amount), So(lai.GrossMargin2Amount)]);
            }

            o.AddRange([GhiChu(x, coLaiGop), runId.ToString()]);
            tep.Add(o);
        }

        if (tong is not null)
        {
            tep.Add(DongTong(tong, dong, coLaiGop));
        }

        return tep;
    }

    private static IReadOnlyList<object?> DongTong(
        SoGopKenh so, IReadOnlyList<(ChannelPerformanceDto So, Guid RunId)> dong, bool coLaiGop)
    {
        var o = new List<object?>
        {
            "Tổng", null, null, so.GrossOrders, so.CancelledOrders, so.ReturnedOrders, so.UnitsSold, so.GrossRevenueAmount,
            so.DiscountAmount, so.TaxAmount, So(so.ChannelFeeEstimatedAmount), So(so.ChannelFeeActualAmount), so.NetRevenueAmount,
            so.RefundAmount, so.RevenueOrderCount, So(so.AovAmount), so.ShippingCollectedAmount
        };
        var ghiChu = new List<string>();

        if (coLaiGop)
        {
            o.AddRange([So(so.GrossMargin1Amount), So(so.GrossMargin2Amount)]);

            if (so.CostMissing)
            {
                ghiChu.Add($"thiếu giá vốn ở {so.CostMissingCellCount} ô");
            }

            if (so.SettlementPending)
            {
                ghiChu.Add("lãi gộp 2 tạm tính");
            }
        }

        if (dong.Any(x => x.So.ChannelFeeEstimatedAmount is null || x.So.ChannelFeeActualAmount is null))
        {
            ghiChu.Add("phí sàn là tổng các số đã biết");
        }

        if (so.RevenueOrderCount == 0)
        {
            ghiChu.Add("AOV: không có đơn tính doanh thu");
        }

        ThemThieuPhi(ghiChu, so.ShippingFeeMissingCount, so.ChannelFeeMissingCount, so.RevenueOrderCount, coLaiGop);

        if (so.CodUnreconciled)
        {
            ghiChu.Add("COD chưa đối soát");
        }

        if (so.HasUnclassifiedTaxSku)
        {
            ghiChu.Add("cảnh báo: còn SKU chưa phân loại thuế");
        }

        o.AddRange([string.Join("; ", ghiChu), null]);
        return o;
    }

    private static string GhiChu(ChannelPerformanceDto x, bool coLaiGop)
    {
        var ghiChu = new List<string>();

        if (coLaiGop && x.CostMissing)
        {
            ghiChu.Add("chưa có giá vốn");
        }

        if (x.ChannelFeeEstimatedAmount is null)
        {
            ghiChu.Add("chưa có số phí sàn dự kiến");
        }

        if (x.ChannelFeeActualAmount is null)
        {
            ghiChu.Add("phí sàn thực tế: chờ settlement (REC-002)");
        }

        if (x.AovAmount is null)
        {
            ghiChu.Add("AOV: không có đơn tính doanh thu");
        }

        if (coLaiGop && x.SettlementPending)
        {
            ghiChu.Add("lãi gộp 2 tạm tính");
        }

        ThemThieuPhi(ghiChu, x.ShippingFeeMissingCount, x.ChannelFeeMissingCount, x.RevenueOrderCount, coLaiGop);

        if (x.CodUnreconciled)
        {
            ghiChu.Add("COD chưa đối soát");
        }

        if (x.UnclassifiedTaxSkuCount > 0)
        {
            ghiChu.Add($"cảnh báo: {x.UnclassifiedTaxSkuCount} SKU chưa phân loại thuế");
        }

        return string.Join("; ", ghiChu);
    }

    private static void ThemThieuPhi(List<string> ghiChu, int thieuShip, int thieuSan, int soDon, bool coLaiGop)
    {
        if (thieuShip > 0)
        {
            ghiChu.Add($"{thieuShip}/{soDon} đơn chưa có số phí ship");
        }

        if (thieuSan > 0)
        {
            ghiChu.Add($"{thieuSan} đơn sàn chưa có số phí sàn");
        }

        if (coLaiGop && (thieuShip > 0 || thieuSan > 0))
        {
            ghiChu.Add("lãi gộp đang cao hơn thật nếu các đơn này có phí");
        }
    }

    private static string DoMoi(ChannelReportDto phamVi, int gioLechUtc)
    {
        var luc = phamVi.LastSuccessAtUtc is { } utc
            ? "Số liệu kênh cập nhật đến "
              + utc.AddHours(gioLechUtc).ToString("HH:mm 'ngày' dd/MM/yyyy", CultureInfo.InvariantCulture) + " (giờ Việt Nam)"
            : "Số liệu kênh chưa tổng hợp thành công lần nào";

        return phamVi.IsIntraday ? $"{luc}. Số trong ngày hiện tại là tạm tính" : $"{luc}. Cập nhật theo đêm (T+1)";
    }

    private static string? BoLoc(ExportChannelPerformanceInput loc)
    {
        var phan = new List<string>();

        if (!string.IsNullOrWhiteSpace(loc.ChannelCode))
        {
            phan.Add($"kênh = {loc.ChannelCode.Trim()}");
        }

        if (loc.ChannelShopId is { } shop)
        {
            phan.Add($"shop = {shop}");
        }

        return phan.Count == 0 ? null : "Bộ lọc: " + string.Join("; ", phan);
    }

    private static IEnumerable<string> NhanCuaPhamVi(ChannelReportDto phamVi, bool coTong)
    {
        if (phamVi.ReadModelBeforeGrossMargin)
        {
            yield return KyChotTruocLaiGop;
        }

        if (phamVi.FeesNotAggregated)
        {
            yield return PhiChuaTongHop;
        }

        if (phamVi.ReadModelBeforeChannelReport)
        {
            yield return coTong ? TongThieuNgayChot : KyChotTruocBaoCao;
        }

        if (phamVi.HasOpenMismatch)
        {
            yield return ConLech;
        }
    }
}

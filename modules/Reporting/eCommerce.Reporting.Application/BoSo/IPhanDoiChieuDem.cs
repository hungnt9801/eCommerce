using eCommerce.Inventory.Reporting;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Reporting;

/// <summary>Những gì L3 đã đọc sẵn để phép chiếu chọn ngày so thêm.</summary>
/// <param name="HomNay">Ngày kinh doanh lúc nhịp bắt đầu.</param>
/// <param name="DauCuaSoUtc">Đầu cửa sổ đọc lại theo giờ ghi của nguồn (`REP-003-arch` §5.2).</param>
public sealed record BoiCanhDoiChieuDem(DateOnly HomNay, DateTime DauCuaSoUtc, int GioLech, IReadOnlyList<KyDaChot> KyChot);

/// <summary>Lượt L3 đã so xong mọi ngày, sắp ghi dòng lượt.</summary>
/// <param name="BatDauUtc">Giờ bắt đầu của lượt.</param>
/// <param name="DauCuaSoUtc">Đầu cửa sổ đọc của lượt, như <see cref="BoiCanhDoiChieuDem.DauCuaSoUtc"/>.</param>
public sealed record BoiCanhKetLuot(Guid RunId, Guid? TenantId, DateTime BatDauUtc, DateTime DauCuaSoUtc);

/// <summary>
/// **PHẦN RIÊNG CỦA L3 CHO MỘT PHÉP CHIẾU** (`REP-003-arch` §5.6). Đăng ký một cài đặt là phép chiếu vào nhịp đối chiếu đêm; nó
/// cũng phải có <see cref="IBoSoO"/> và mốc làn (<see cref="RptLaneMark"/>).
/// </summary>
public interface IPhanDoiChieuDem
{
    RepProjection Projection { get; }

    /// <summary>Ngày phải so ngoài ngày làn vừa ghi và ngày lookback. Gọi trong một UoW chỉ đọc.</summary>
    Task<IReadOnlyList<DateOnly>> NgayThemAsync(BoiCanhDoiChieuDem boiCanh);

    /// <summary>
    /// Phần kiểm không theo ngày của phép chiếu, gọi một lần trong một UoW chỉ đọc trước khi ghi dòng lượt; lỗi thì lượt lỗi.
    /// Trả việc phải phát SAU khi dòng lượt `Succeeded` đã commit, để lượt thử lại trong đêm không đếm đôi. Trống ⇒ không có gì.
    /// </summary>
    Task<Action?> KiemCuoiLuotAsync(BoiCanhKetLuot boiCanh) => Task.FromResult<Action?>(null);
}

/// <summary>
/// Tồn cuối ngày: ngày làn bỏ vì kỳ chốt mà bút toán ghi lùi chạm tới. "Ghi lùi" là ghi SAU lúc chốt: số ghi trước đó đã qua
/// đối chiếu của chính lượt chốt.
/// </summary>
[ExposeServices(typeof(IPhanDoiChieuDem))]
public class PhanDoiChieuDemTonKhoNgay : IPhanDoiChieuDem, ITransientDependency
{
    /// <summary>Giờ ghi bút toán được gán trước lúc commit (`D-577` (2)).</summary>
    private static readonly TimeSpan BienGhiTreTruocChot = TimeSpan.FromMinutes(15);

    private readonly IStockLedgerReportReader _soCai;

    public PhanDoiChieuDemTonKhoNgay(IStockLedgerReportReader soCai)
    {
        _soCai = soCai;
    }

    public RepProjection Projection => RepProjection.TonKhoNgay;

    public async Task<IReadOnlyList<DateOnly>> NgayThemAsync(BoiCanhDoiChieuDem boiCanh)
    {
        ArgumentNullException.ThrowIfNull(boiCanh);

        var ngay = new List<DateOnly>();

        // Các kỳ chốt trước cửa sổ đọc chung một câu; mỗi kỳ chốt trong cửa sổ có mốc đọc riêng.
        foreach (var nhom in boiCanh.KyChot.GroupBy(x => MocGhiSauChot(x, boiCanh.DauCuaSoUtc)))
        {
            var som = await _soCai.GetEarliestOccurredAsync(
                nhom.Key, NgayKinhDoanh.KetThucUtc(nhom.Max(x => x.Den), boiCanh.GioLech));

            ngay.AddRange(TapNgayDoiChieu.KyChotBiCham(
                boiCanh.HomNay, som is { } s ? NgayKinhDoanh.TuUtc(s, boiCanh.GioLech) : null, nhom.ToList()));
        }

        return ngay;
    }

    private static DateTime MocGhiSauChot(KyDaChot ky, DateTime dauCuaSoUtc)
    {
        var sauChot = DateTime.SpecifyKind(ky.ChotLucUtc, DateTimeKind.Utc) - BienGhiTreTruocChot;

        return sauChot > dauCuaSoUtc ? sauChot : dauCuaSoUtc;
    }
}

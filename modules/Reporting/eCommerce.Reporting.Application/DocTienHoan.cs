using System.Data;
using eCommerce.Sales.Reporting;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Một khoản hoàn thành công đủ dữ liệu: mọi trường bắt buộc đã được kiểm.</summary>
public sealed record KhoanHoan(
    string ChannelCode, Guid? ChannelShopId, decimal Amount, string Currency, DateTime OccurredAtUtc, DateTime RecordedAtUtc);

/// <summary>
/// **NƠI DUY NHẤT CỦA `Reporting` ĐỌC TIỀN HOÀN** (`REP-003-arch` §5.5): tập ngày, tính thử, tính ô và bộ so đều đi qua đây.
///
/// Cổng `Sales` đọc lần hoàn và dòng lịch sử bằng nhiều câu nên phải chạy trên MỘT ảnh: lớp này mở UoW lồng `RepeatableRead`, chỉ
/// đọc, không xin khoá báo cáo. Bên ghi gọi SAU khi đã có khoá ô để ảnh không cũ hơn khoá (`D-579` (2)). Không nâng mức cô lập của
/// UoW bên ngoài: ảnh chốt ngay ở câu xin khoá.
///
/// Đây cũng là chỗ ném duy nhất cho khoản hoàn sai dữ liệu (`D-729` (2), `D-748`, `D-749`, `D-750`): hai mốc được kiểm trước khi bên
/// gọi kịp cộng tiền hay lọc theo ngày.
/// </summary>
public class DocTienHoan : ITransientDependency
{
    private readonly IOrderReportReader _don;
    private readonly IUnitOfWorkManager _uow;
    private readonly ILogger<DocTienHoan> _nhatKy;

    public DocTienHoan(IOrderReportReader don, IUnitOfWorkManager uow, ILogger<DocTienHoan> nhatKy)
    {
        _don = don;
        _uow = uow;
        _nhatKy = nhatKy;
    }

    /// <summary>Khoản hoàn có một trong hai mốc trong <c>[fromUtc, toUtc)</c>.</summary>
    /// <exception cref="BusinessException">`0005` có khoản hoàn sai dữ liệu liên quan tới khoảng.</exception>
    public async Task<IReadOnlyList<KhoanHoan>> DocAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        IReadOnlyList<OrderRefundReportDto> dong;

        using (var uow = _uow.Begin(requiresNew: true, isTransactional: true, isolationLevel: IsolationLevel.RepeatableRead))
        {
            dong = await _don.GetRefundsAsync(fromUtc, toUtc, ct);
            await uow.CompleteAsync(ct);
        }

        if (dong.FirstOrDefault(x => x.OccurredAtUtc is null || x.RecordedAtUtc is null) is { } sai)
        {
            var lyDo = sai.OrderId is null ? "không đọc được phiếu trả"
                : sai.ChannelCode is null ? "không đọc được đơn"
                : "không ghép được kết quả hoàn";

            _nhatKy.LogError("Tiền hoàn sai dữ liệu: {LyDo}. Phiếu trả {ReturnId}, lần hoàn {RefundId}.", lyDo, sai.ReturnId, sai.RefundId);

            throw new BusinessException(ReportingErrorCodes.DongMoCoi)
                .WithData("ReturnId", sai.ReturnId)
                .WithData("RefundId", (object?)sai.RefundId ?? string.Empty)
                .WithData("lyDo", lyDo);
        }

        return dong
            .Select(x => new KhoanHoan(
                x.ChannelCode!, x.ChannelShopId, x.Amount, x.Currency!, x.OccurredAtUtc!.Value, x.RecordedAtUtc!.Value))
            .ToList();
    }
}

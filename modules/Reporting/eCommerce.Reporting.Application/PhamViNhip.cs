using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Tracing;

namespace eCommerce.Reporting;

/// <summary>
/// Scope log của một nhịp worker (`XC-005` BR-002, A1): ngoài HTTP không ai đặt mã nên mỗi nhịp sinh một `CorrelationId` mới.
/// `JobName` ở đây là tên worker, không phải cột `RepRunLog.JobName` (`rep-003` §13).
/// </summary>
internal static class PhamViNhip
{
    /// <summary>Gọi ngay trong dòng log đầu nhịp, vì dòng đó phải là câu lệnh đầu tiên của `DoWorkAsync`.</summary>
    public static string MaMoi(out string ma) => ma = Guid.NewGuid().ToString("N");

    public static IDisposable Mo(ILogger nhatKy, IServiceProvider goc, string tenWorker, string maTuongQuan)
        => new PhamVi(
            goc.GetService<ICorrelationIdProvider>()?.Change(maTuongQuan),
            nhatKy.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = maTuongQuan, ["JobName"] = tenWorker }));

    private sealed class PhamVi(IDisposable? tuongQuan, IDisposable? scopeLog) : IDisposable
    {
        public void Dispose()
        {
            scopeLog?.Dispose();
            tuongQuan?.Dispose();
        }
    }
}

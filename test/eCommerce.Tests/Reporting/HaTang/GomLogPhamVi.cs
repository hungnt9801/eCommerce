using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace eCommerce.Tests.Reporting.HaTang;

/// <summary>
/// Bộ gom log ghi kèm scope đang mở, qua <see cref="IExternalScopeProvider"/> như provider thật: scope mở ở logger này thấy được
/// ở log của logger khác trong cùng luồng gọi.
/// </summary>
public sealed class GomLogPhamVi : ILoggerProvider, ILogger, ISupportExternalScope
{
    public sealed record DongLog(
        LogLevel Muc, string Noi, IReadOnlyDictionary<string, object?> Truong, IReadOnlyDictionary<string, object?> PhamVi);

    private IExternalScopeProvider _phamVi = new LoggerExternalScopeProvider();

    public ConcurrentQueue<DongLog> Dong { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _phamVi = scopeProvider;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => _phamVi.Push(state);

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var phamVi = new Dictionary<string, object?>();
        _phamVi.ForEachScope(Chep, phamVi);

        var truong = new Dictionary<string, object?>();
        Chep(state, truong);

        Dong.Enqueue(new DongLog(logLevel, formatter(state, exception), truong, phamVi));
    }

    private static void Chep(object? nguon, Dictionary<string, object?> dich)
    {
        if (nguon is IEnumerable<KeyValuePair<string, object?>> cap)
        {
            foreach (var x in cap)
            {
                dich[x.Key] = x.Value;
            }
        }
    }

    public void Dispose()
    {
    }

    /// <summary>
    /// `rep-003` §13, `XC-005` BR-002: dòng đầu nhịp mang `JobName`, `CorrelationId`; mọi dòng sau nó nằm trong scope cùng hai giá
    /// trị đó. Trả mã tương quan của nhịp.
    /// </summary>
    public static string KiemMotNhip(IReadOnlyList<DongLog> nhip, string tenWorker)
    {
        Assert.True(nhip.Count > 1, "Nhịp phải có log sau dòng đầu thì mới kiểm được scope.");

        var dau = nhip[0];
        Assert.Equal(LogLevel.Information, dau.Muc);
        var ma = Assert.IsType<string>(dau.Truong["CorrelationId"]);
        Assert.NotEmpty(ma);
        Assert.Equal(tenWorker, dau.Truong["JobName"]);

        Assert.All(nhip.Skip(1), x => Assert.Equal(
            ((object?)ma, (object?)tenWorker),
            (x.PhamVi.GetValueOrDefault("CorrelationId"), x.PhamVi.GetValueOrDefault("JobName"))));

        return ma;
    }
}

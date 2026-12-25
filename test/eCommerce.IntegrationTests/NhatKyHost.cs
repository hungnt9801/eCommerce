using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace eCommerce.IntegrationTests;

/// <summary>Gom log của Host trong tiến trình test, kèm việc UoW đang mở lúc ghi dòng log có transaction hay không.</summary>
public sealed class NhatKyHost : ILoggerProvider
{
    public sealed record Dong(LogLevel Muc, string Noi, bool? UowCoTransaction);

    private readonly ConcurrentQueue<Dong> _dong = new();

    /// <summary>Đọc `IsTransactional` của UoW hiện hành; `null` = không có UoW.</summary>
    public Func<bool?>? DocUow { get; set; }

    /// <summary>Những dòng log có chứa <paramref name="dau"/>.</summary>
    public List<Dong> Tim(string dau) => _dong.Where(d => d.Noi.Contains(dau, StringComparison.Ordinal)).ToList();

    public ILogger CreateLogger(string categoryName) => new Ghi(this);

    public void Dispose()
    {
    }

    private sealed class Ghi(NhatKyHost chu) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var noi = formatter(state, exception);

            // Chỉ giữ dòng có dấu `[...]` của dự án: log khung quá nhiều, và đọc UoW ở mọi dòng là thừa.
            if (noi.Contains("-API-", StringComparison.Ordinal) || noi.Contains("[PAY-", StringComparison.Ordinal)
                || noi.Contains("[SAL-", StringComparison.Ordinal))
            {
                chu._dong.Enqueue(new Dong(logLevel, noi, chu.DocUow?.Invoke()));
            }
        }
    }
}

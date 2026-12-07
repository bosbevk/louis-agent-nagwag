using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>One log line: its category, its level, its words and the exception it was given.</summary>
internal sealed record LogEntry(string Category, LogLevel Level, string Text, Exception? Exception)
{
    /// <summary>The exception and every exception inside it.</summary>
    public IEnumerable<Exception> Exceptions
    {
        get
        {
            for (var inner = Exception; inner is not null; inner = inner.InnerException)
                yield return inner;
        }
    }
}

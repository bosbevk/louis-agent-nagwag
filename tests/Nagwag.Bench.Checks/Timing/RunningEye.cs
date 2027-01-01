using System.Diagnostics;
using Nagwag.Bench.Cli;

namespace Nagwag.Bench.Checks.Timing;

/// <summary>Knows whether the chat with an Eye runs on this computer, which a timing would slow down.</summary>
public static class RunningEye
{
    /// <summary>The name its program runs under.</summary>
    private static readonly string Program = typeof(BenchComposition).Assembly.GetName().Name!;

    /// <summary>Whether one runs now.</summary>
    public static bool IsThere()
    {
        var running = Process.GetProcessesByName(Program);
        foreach (var one in running) one.Dispose();
        return running.Length > 0;
    }
}

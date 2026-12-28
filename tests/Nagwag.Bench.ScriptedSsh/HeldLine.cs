using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.ScriptedSsh;

/// <summary>A program that has a line of its own open, for a test to kill.</summary>
internal static class HeldLine
{
    /// <summary>Opens the line on this port, says how that came out, and waits to be killed.</summary>
    public static async Task<int> HoldAsync(int port)
    {
        var eye = new Uri($"http://127.0.0.1:{port}/mcp");
        var itself = Environment.ProcessPath!;
        await using var line = new EyeLine(eye, new EyeLineOptions { Host = "opens" }, itself);

        Console.WriteLine(await line.OpenAsync());
        await Console.Out.FlushAsync();
        await Task.Delay(TimeSpan.FromMinutes(2));
        return 0;
    }
}

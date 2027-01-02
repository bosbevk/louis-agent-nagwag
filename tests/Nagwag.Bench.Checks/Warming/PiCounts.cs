using System.Globalization;

namespace Nagwag.Bench.Checks.Warming;

/// <summary>How busy the Eye's Pi is, what memory it has left and whether it slowed itself, at one moment.</summary>
/// <param name="Busy">The processor's busy time since the Pi started, in the kernel's own ticks.</param>
/// <param name="Total">All of its time since then, in the same ticks.</param>
/// <param name="FreeMegabytes">The memory a program could still get.</param>
/// <param name="FreeCameraMegabytes">What is left of the memory the camera's pictures need.</param>
/// <param name="Throttled">The Pi's own word for having been too hot or short of power, 0x0 for never.</param>
/// <param name="Movements">The newest movements in the Eye's log, or none when there is no such log.</param>
public sealed record PiCounts(long Busy, long Total, long FreeMegabytes, long FreeCameraMegabytes, string Throttled,
    IReadOnlyList<CountedMovement>? Movements)
{
    /// <summary>The word of a Pi that never slowed itself since it started.</summary>
    public const string NeverThrottled = "0x0";

    private const string ThrottledIs = "throttled=";
    private const string LogIsThere = "log=there";

    /// <summary>
    /// The line that has the Pi print all of it, which only reads, and only the log's end: reading a long log whole
    /// would warm the Pi.
    /// </summary>
    /// <param name="log">The Eye's log, a path of plain names in its account's own folder.</param>
    public static string Ask(string log) =>
        $"cat /proc/stat /proc/meminfo; vcgencmd get_throttled; test -r {log} && echo {LogIsThere} && " +
        $"tail -c 262144 {log} | grep -F '{CountedMovement.Words}'";

    /// <summary>What the Pi printed, or none when a part of it is missing.</summary>
    public static PiCounts? From(string printed)
    {
        var lines = printed.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        // User, nice, system, idle, waiting for the disk, two kinds of interrupt, and time taken by a host.
        long[] ticks = [.. FindWords("cpu").Take(8).Select(Number)];
        var free = FindWords("MemAvailable:");
        var camera = FindWords("CmaFree:");
        var throttled = lines.FirstOrDefault(line => line.StartsWith(ThrottledIs, StringComparison.Ordinal));
        if (ticks.Length < 8 || free.Length == 0 || camera.Length == 0 || throttled is null) return null;

        var total = ticks.Sum();
        var movements = lines.Contains(LogIsThere)
            ? lines.Select(CountedMovement.From).OfType<CountedMovement>().ToList()
            : null;
        return new PiCounts(total - ticks[3] - ticks[4], total, Number(free[0]) / 1024, Number(camera[0]) / 1024,
            throttled[ThrottledIs.Length..], movements);

        string[] FindWords(string name) =>
            lines.Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .FirstOrDefault(words => words[0] == name)?[1..] ?? [];

        static long Number(string word) =>
            long.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;
    }

    /// <summary>How busy the processor was since an earlier moment, in percent of all its cores.</summary>
    public int BusyPercentSince(PiCounts earlier) =>
        Total > earlier.Total ? (int)Math.Round(100.0 * (Busy - earlier.Busy) / (Total - earlier.Total)) : 0;
}

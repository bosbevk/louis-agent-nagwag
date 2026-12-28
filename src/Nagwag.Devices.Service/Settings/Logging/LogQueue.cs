using System.Globalization;
using Microsoft.Extensions.Logging.Console;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Settings.Logging;

/// <summary>
/// How many lines may wait for the log, in .NET's own setting. A setting can make the queue shorter and never longer,
/// and one with no room for a line is refused.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
internal static class LogQueue
{
    /// <summary>.NET's key for it.</summary>
    public const string Key = "Logging:Console:MaxQueueLength";

    // A field, not a setting's range on the settings page: past its most nothing is refused, only held to it.
    private static readonly AllowedRange<int> Lengths = new(1, 2500);

    /// <summary>
    /// The words that refuse a queue with no room for a line, or none. .NET would stop on one too, but with words that
    /// name no setting.
    /// </summary>
    public static string? FindRefusal(IConfiguration configuration)
    {
        // One that is no number has been refused before this, as any setting nothing can read is.
        var isLength = int.TryParse(configuration[Key], CultureInfo.InvariantCulture, out var length);
        return isLength && length < Lengths.Least ? RangeRefusal.Find(Key, length, Lengths) : null;
    }

    /// <summary>
    /// Has a full queue drop the line, and holds a longer queue to the longest it may be. A log nobody reads then never
    /// holds a sensor's loop, nor fills the memory.
    /// </summary>
    public static void Hold(ConsoleLoggerOptions console)
    {
        console.QueueFullMode = ConsoleLoggerQueueFullMode.DropWrite;
        console.MaxQueueLength = Math.Min(console.MaxQueueLength, Lengths.Most);
    }
}

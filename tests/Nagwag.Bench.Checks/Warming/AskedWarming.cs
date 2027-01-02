using System.Globalization;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Checks.Warming;

/// <summary>For how long a person has the Eye's warmth read, and which log of the Eye tells of its movements.</summary>
public sealed record AskedWarming(int Minutes, string Log)
{
    /// <summary>The longest test, twelve hours.</summary>
    private const int MostMinutes = 720;

    /// <summary>What nobody having said anything means: half an hour, and the log the Eye's own unit writes.</summary>
    private static readonly AskedWarming Usual = new(30, "eye-logs/eye.log");

    /// <summary>What these words ask for, or none when they aren't that.</summary>
    public static AskedWarming? From(IReadOnlyList<string> words)
    {
        if (words.Count == 0) return Usual;
        if (words.Count > 2 || !int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
                            || minutes is < 1 or > MostMinutes)
            return null;

        // It goes into a line the Pi's shell reads, so only names that can be nothing but names are taken.
        var log = words.ElementAtOrDefault(1) ?? Usual.Log;
        return log.Split('/').All(EyeLineOptions.IsPlainName) ? new AskedWarming(minutes, log) : null;
    }
}

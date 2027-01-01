using System.Globalization;

namespace Nagwag.Bench.Checks.Warming;

/// <summary>One movement the Eye's heat sensor counted, as the Eye wrote it in its log.</summary>
/// <param name="Number">Its number since the Eye's service started.</param>
/// <param name="Line">The log's whole line, with its time where the log has one.</param>
public sealed record CountedMovement(long Number, string Line)
{
    /// <summary>The words of the Eye's log line that come before the number.</summary>
    public const string Words = "counted a new movement, number ";

    /// <summary>The movement this line tells of, or none when it tells of something else.</summary>
    public static CountedMovement? From(string line)
    {
        var at = line.IndexOf(Words, StringComparison.Ordinal);
        if (at < 0) return null;

        var word = line[(at + Words.Length)..].Split(' ')[0];
        return long.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? new CountedMovement(number, line)
            : null;
    }
}

using LouisAgent.Core.Usage.Records;

namespace Nagwag.Bench.Cli.Approvals;

/// <summary>
/// Which message of the person's is being answered. The chat numbers each one in the scope it opens for its costs, and
/// this goes by that number.
/// </summary>
internal static class PersonsMessage
{
    /// <summary>The message being answered now, by its chat and its number there; none when nobody says.</summary>
    public static string? FindNow() => UsageScope.Current is { Session: { } session, Turn: { } turn }
        ? $"{session}/{turn}"
        : null;
}

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Parked;

/// <summary>
/// Whether a model's words say that a vehicle only stands there. In doubt they don't, so the watchman hears of it.
/// </summary>
internal static class ParkedWords
{
    private static readonly string[] Standing = ["parked", "stands", "standing", "stationary"];

    /// <summary>
    /// What a vehicle does that is more than standing, or that shows somebody is at it. Each is the start of a word.
    /// </summary>
    private static readonly string[] MoreThanStanding =
    [
        "alarm", "arriv", "back", "being", "boot", "brok", "burn", "com", "damag", "door", "driv", "engine", "fire",
        "flash", "headlight", "leav", "light", "mov", "open", "pass", "pull", "revers", "roll", "run", "slow", "smash",
        "smok", "start", "stop", "trunk", "turn", "wait", "window"
    ];

    /// <summary>Whether it is said to stand, and nothing more is said of it.</summary>
    public static bool Say(string does)
    {
        var words = does.ToLowerInvariant()
            .Split([' ', ',', '.', ';', '-', '/'], StringSplitOptions.RemoveEmptyEntries);
        return words.Any(Standing.Contains) &&
               !words.Any(word => MoreThanStanding.Any(start => word.StartsWith(start, StringComparison.Ordinal)));
    }
}

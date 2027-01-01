namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;

/// <summary>Reads out of words how a thing stands, whichever word says it.</summary>
internal static class StandingWays
{
    private static readonly Dictionary<string, Standing> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["open"] = Standing.Open,
        ["opened"] = Standing.Open,
        ["ajar"] = Standing.Open,
        ["unlocked"] = Standing.Open,
        ["unlatched"] = Standing.Open,
        ["closed"] = Standing.Closed,
        ["shut"] = Standing.Closed,
        ["locked"] = Standing.Closed,
        ["latched"] = Standing.Closed,
        ["broken"] = Standing.Broken,
        ["damaged"] = Standing.Broken,
        ["bent"] = Standing.Broken,
        ["smashed"] = Standing.Broken,
        ["moved"] = Standing.Moved,
        ["displaced"] = Standing.Moved
    };

    /// <summary>The ways of standing that these words name, in their order.</summary>
    public static IEnumerable<Standing> ListIn(string words) =>
        words.Split([' ', ',', '.', ';', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Where(Words.ContainsKey).Select(word => Words[word]);

    /// <summary>
    /// Whether it is open or shut. A gate is always one of them, so only that it turned is news. A broken one is news
    /// by itself.
    /// </summary>
    public static bool IsOpenOrShut(this Standing way) => way is Standing.Open or Standing.Closed;
}

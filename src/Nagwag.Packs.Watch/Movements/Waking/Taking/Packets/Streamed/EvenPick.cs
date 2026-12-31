namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>Picks a few out of many so that they still tell of the whole time.</summary>
internal static class EvenPick
{
    /// <summary>
    /// This many of them with the same distance in between, as near as can be, and always the last one.
    /// </summary>
    public static IReadOnlyList<T> Of<T>(IReadOnlyList<T> all, int most)
    {
        if (all.Count <= most) return all;
        if (most == 1) return [all[^1]];

        return [.. Enumerable.Range(0, most).Select(place => all[place * (all.Count - 1) / (most - 1)])];
    }
}

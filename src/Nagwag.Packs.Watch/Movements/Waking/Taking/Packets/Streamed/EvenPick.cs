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

    /// <summary>
    /// This many photos, two or more, with the same time in between as near as can be, the first and the last among
    /// them. It is for photos that were picked from before, whose holes aren't equal any more.
    /// </summary>
    public static IReadOnlyList<VisitPhoto> ByTime(IReadOnlyList<VisitPhoto> all, int most)
    {
        if (all.Count <= most) return all;

        var (began, whole) = (all[0].At, all[^1].At - all[0].At);
        var picked = new List<VisitPhoto>(most) { all[0] };
        var next = 1;
        for (var place = 1; place < most - 1; place++)
        {
            var wanted = began + whole * place / (most - 1);
            // Enough of them stay behind this one for the places that follow.
            var choices = all.Count - (most - place) - next + 1;
            var nearest = Enumerable.Range(next, choices).MinBy(one => (all[one].At - wanted).Duration());
            picked.Add(all[nearest]);
            next = nearest + 1;
        }

        return [.. picked, all[^1]];
    }
}

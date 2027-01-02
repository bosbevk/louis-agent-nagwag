namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>What two packets that wait have to fit in to be read as one.</summary>
/// <param name="Photos">How many photos go to the model at once.</param>
/// <param name="MayShowSomebody">
/// Whether somebody is on a photo, or nobody knows yet. Such a photo is never left out.
/// </param>
internal sealed record StripRoom(int Photos, Func<VisitPhoto, bool> MayShowSomebody)
{
    /// <summary>Picks the earlier photos of a joined packet; none when those that have to stay don't fit.</summary>
    /// <param name="earlier">The photos before its newest one, the oldest first.</param>
    public IReadOnlyList<VisitPhoto>? Pick(IReadOnlyList<VisitPhoto> earlier)
    {
        // Asked once for each, since the person finder may find somebody at any moment.
        var shows = earlier.ToLookup(MayShowSomebody);
        VisitPhoto[] stay = [.. shows[true]];
        var left = Photos - 1 - stay.Length;
        return left < 0 ? null : [.. stay.Concat(PickOthers([.. shows[false]], left)).OrderBy(one => one.Number)];
    }

    /// <summary>A few of the photos with nobody, so the strip still tells of the whole time.</summary>
    private static IReadOnlyList<VisitPhoto> PickOthers(IReadOnlyList<VisitPhoto> others, int most) =>
        most > 1 ? EvenPick.ByTime(others, most) : EvenPick.Of(others, most);
}

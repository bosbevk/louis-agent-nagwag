using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;

/// <summary>
/// Tells the person of those who may be there, in the program's own words and seldom enough to keep the screen
/// readable. The waking's one loop alone uses it.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="clock">The time.</param>
/// <param name="isQuiet">Whether the person asked for quiet.</param>
/// <param name="tell">Tells the person one thing, with the photo it is about.</param>
internal sealed class MaybeTeller(AwakeParts parts, TimeProvider clock, Func<bool> isQuiet,
    Action<AwakeNews, OfferedPhoto?> tell)
{
    /// <summary>When the last line that may wait was told, whichever visit it was of; none before the first.</summary>
    private long? _lineAt;

    /// <summary>How long until something is due; none while nothing waits.</summary>
    public TimeSpan? UntilDue() => parts.Story?.Judge switch
    {
        { Maybes.HasSure: true } => TimeSpan.Zero,
        { Maybes.HasWaiting: true, LinesEvery: var every } => LeftOf(every),
        _ => null
    };

    /// <summary>Tells what is due now. In quiet nothing is, and what waited then is never told.</summary>
    public void TellDue()
    {
        if (parts.Story?.Judge is not { } judge) return;

        if (isQuiet())
        {
            judge.Maybes.Hush();
            return;
        }

        Tell(judge.Maybes.TakeSure(), isUnsure: false);
        if (judge.Maybes.HasWaiting && LeftOf(judge.LinesEvery) <= TimeSpan.Zero) TellWaiting(judge.Maybes);
    }

    /// <summary>Another visit begins, so what still waits of this one is told now.</summary>
    public void EndVisit()
    {
        TellDue();
        if (parts.Story?.Judge is { Maybes: { HasWaiting: true } maybes }) TellWaiting(maybes);
    }

    private TimeSpan LeftOf(TimeSpan every) =>
        _lineAt is { } last ? TimeSpan.FromTicks(Math.Max(0, (every - clock.GetElapsedTime(last)).Ticks)) : default;

    private void TellWaiting(MaybePeople maybes)
    {
        Tell(maybes.TakeWaiting(), isUnsure: true);
        _lineAt = clock.GetTimestamp();
    }

    /// <summary>One line, which offers the photo it is about.</summary>
    private void Tell(MaybeLine? line, bool isUnsure)
    {
        if (line is null) return;

        var offered = line.Photo is { } photo ? new OfferedPhoto(photo) : null;
        var hasPhoto = offered is not null && parts.Offered.TryKeep(offered);
        var at = line.Photo?.TakenAt ?? line.GoneAt ?? clock.GetUtcNow();
        var news = new AwakeNews(at, Said: null, Why: null, HasPhoto: hasPhoto, PhotoAt: line.Photo?.TakenAt)
        {
            Steps = line.Words,
            IsUnsure = isUnsure
        };
        tell(news, hasPhoto ? offered : null);
    }
}

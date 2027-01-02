using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Telling.Away;

/// <summary>
/// Says whether the person knows already that the Eye is away. The listening and a look each find that out, and one
/// line of it is enough. Only one thread may use it.
/// </summary>
/// <param name="clock">The time.</param>
internal sealed class AwayOnce(TimeProvider clock)
{
    /// <summary>How long after a look failed the listening may still find out the same.</summary>
    private static readonly TimeSpan SameTrouble = TimeSpan.FromMinutes(1);

    /// <summary>When a look last said it; none when nothing was, or when the Eye was heard since.</summary>
    private long? _toldAt;

    /// <summary>Whether this line of a look is left out, since the listening has said it.</summary>
    /// <param name="news">What the line is about; none for a line of the program's.</param>
    /// <param name="lost">What can't be heard now.</param>
    public bool LeavesOut(AwakeNews? news, EyeNews? lost)
    {
        if (news?.Why is not NoLook.EyeAway) return false;
        if (lost is EyeNews.EyeLost) return true;

        _toldAt = clock.GetTimestamp();
        return false;
    }

    /// <summary>Whether this news of the listening is left out, since a look has just said it.</summary>
    public bool LeavesOut(EyeNews? news)
    {
        if (news is EyeNews.EyeHeard) _toldAt = null;
        return news is EyeNews.EyeLost && _toldAt is { } at && clock.GetElapsedTime(at) < SameTrouble;
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Bench.Cli.Telling.Absence;

/// <summary>What the person reads once a look works again: that the Eye is back, and what was missed.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class ReturnWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>
    /// The line of a look that works again after an absence whose end is told in the listening's words; none when there
    /// is nothing left to say.
    /// </summary>
    /// <param name="news">That it sees again.</param>
    /// <param name="saysBack">Whether this line says that the Eye is back, or the person read that already.</param>
    public string? Write(AwakeNews news, bool saysBack)
    {
        string?[] parts = [saysBack ? MessageText.Format(LinkUserText.EyeHeard) : null, TellMissed(news)];
        var said = string.Join(' ', parts.OfType<string>());
        if (said.Length == 0) return null;

        var line = new NoLookHoles(_times.Minute(news.At, clock.GetLocalNow()), said);
        return MessageText.Format(AwakeUserText.CantTell, line);
    }

    /// <summary>When something moved that nobody could look at; none when that is just now.</summary>
    public string? TellMissed(AwakeNews news)
    {
        if (news.MissedAt is not { } missedAt) return null;

        var missed = new MissedAtHoles(_times.Minute(missedAt, clock.GetLocalNow()));
        return MessageText.Format(AwakeUserText.MissedThen, missed);
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The line the person reads after the AI was woken, or wasn't. Its time, the offer of the photo and why nobody could
/// look are the program's own words; only what it saw is the AI's.
/// </summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class AwakeWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The line for this.</summary>
    public string Write(AwakeNews news)
    {
        var at = _times.Time(news.MovementAt, clock.GetLocalNow());
        if (news.Said is { } said)
        {
            var told = new ToldHoles(at, said);
            return MessageText.Format(news.HasPhoto ? AwakeUserText.ToldWithPhoto : AwakeUserText.Told, told);
        }

        var reason = MessageText.Format(ReasonOf(news.Why ?? NoLook.AiFailed));
        if (news.EyeSaid is { Length: > 0 } eyeSaid)
        {
            var quoted = new EyeSaidHoles(reason, eyeSaid);
            reason = MessageText.Format(AwakeUserText.EyeSaid, quoted);
        }

        var unseen = new NoLookHoles(at, reason);
        return MessageText.Format(AwakeUserText.CantTell, unseen);
    }

    /// <summary>Why nobody could look, as the person reads it.</summary>
    private static AwakeUserText ReasonOf(NoLook why) => why switch
    {
        NoLook.HourFull => AwakeUserText.HourFull,
        NoLook.PersonBusy => AwakeUserText.PersonBusy,
        NoLook.RealCamera => AwakeUserText.RealCamera,
        NoLook.NoEvent => AwakeUserText.NoEvent,
        NoLook.UsedEvent => AwakeUserText.UsedEvent,
        NoLook.EyeAway => AwakeUserText.EyeAway,
        NoLook.CameraBusy => AwakeUserText.CameraBusy,
        NoLook.Refused => AwakeUserText.Refused,
        NoLook.NoPhoto => AwakeUserText.NoPhoto,
        NoLook.NotRead => AwakeUserText.NotRead,
        _ => AwakeUserText.AiFailed
    };
}

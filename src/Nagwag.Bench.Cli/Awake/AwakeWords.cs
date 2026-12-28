using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The line the person reads after the AI was woken, or wasn't. Its time, the offer of the photo, why nobody could
/// look and that somebody is there when the AI had no word for them are the program's own; the rest is the AI's.
/// </summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class AwakeWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The line for this.</summary>
    public string Write(AwakeNews news)
    {
        var at = _times.Minute(news.MovementAt, clock.GetLocalNow());
        if ((news.Said ?? TellOf(news.Sees)) is { } said)
        {
            var offer = news.HasPhoto ? AwakeUserText.ToldWithPhoto : AwakeUserText.Told;
            return MessageText.Format(offer, new ToldHoles(at, said));
        }

        var unseen = new NoLookHoles(at, ReasonFor(news));
        return MessageText.Format(AwakeUserText.CantTell, unseen);
    }

    /// <summary>The program's own sentence for people the AI had no word for; none when it isn't about any.</summary>
    private static string? TellOf(PeopleSeen? people) => people switch
    {
        PeopleSeen.One => MessageText.Format(AwakeUserText.SeesSomebody),
        PeopleSeen.MoreThanOne => MessageText.Format(AwakeUserText.SeesMore),
        _ => null
    };

    /// <summary>The whole sentence for why nobody could look, with what the Eye itself said of it.</summary>
    private string ReasonFor(AwakeNews news)
    {
        var why = news.Why ?? NoLook.AiFailed;
        if (why is NoLook.HourFull)
        {
            var again = news.LooksAgainAt ?? throw new InvalidOperationException();
            var until = new UntilHoles(_times.Minute(again, clock.GetLocalNow()));
            return MessageText.Format(AwakeUserText.HourFull, until);
        }

        var reason = MessageText.Format(ReasonOf(why));
        if (news.EyeSaid is not { Length: > 0 } eyeSaid) return reason;

        var quoted = new EyeSaidHoles(reason, eyeSaid);
        return MessageText.Format(AwakeUserText.EyeSaid, quoted);
    }

    /// <summary>Why nobody could look, as the person reads it.</summary>
    private static AwakeUserText ReasonOf(NoLook why) => why switch
    {
        NoLook.PersonBusy => AwakeUserText.PersonBusy,
        NoLook.EyeAway => AwakeUserText.EyeAway,
        NoLook.CameraBusy => AwakeUserText.CameraBusy,
        NoLook.Refused => AwakeUserText.Refused,
        NoLook.NoPhoto => AwakeUserText.NoPhoto,
        NoLook.NotRead => AwakeUserText.NotRead,
        _ => AwakeUserText.AiFailed
    };
}

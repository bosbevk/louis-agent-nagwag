using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Signs;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Bench.Cli.Awake.Signs;

/// <summary>The short line that tells the person the watching goes on, all of it in the program's own words.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class SignWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The line for this; none when it would tell the person nothing they want to read.</summary>
    /// <param name="sign">What goes on.</param>
    /// <param name="wasSomebodyThere">Whether somebody was seen since it was last said that it is quiet.</param>
    public ChatText? Write(SignOfLife sign, bool wasSomebodyThere)
    {
        var now = clock.GetLocalNow();
        // A look's line comes often, so it says its second too.
        var second = _times.Time(sign.At, now);
        var minute = _times.Minute(sign.At, now);
        var text = (sign.Kind, sign.People) switch
        {
            (SignKind.QuietAgain, _) => TellQuiet(minute),
            (SignKind.StillThere, _) => Tell(second, sign.Words, ChatVoice.Sure) with { Leaves = WhoIsThere.Somebody },
            (SignKind.StillCannotSee, _) => Tell(second, MessageText.Format(SignUserText.CannotSee), ChatVoice.Wrong),
            (SignKind.StillLooking, PeopleSeen.CannotTell) =>
                Tell(second, MessageText.Format(SignUserText.Unclear), ChatVoice.Unsure),
            (SignKind.StillLooking, not PeopleSeen.None) => Tell(second, Looked(sign), ChatVoice.Sure),
            (SignKind.SensorsQuiet, PeopleSeen.None) when wasSomebodyThere => TellQuiet(minute),
            _ => null
        };
        return text is null ? null : text with { At = sign.At };
    }

    private static ChatText TellQuiet(string at)
    {
        var quiet = Tell(at, MessageText.Format(SignUserText.NobodyCameBack), ChatVoice.Sure);
        return quiet with { Leaves = WhoIsThere.Nobody };
    }

    private static ChatText Tell(string at, string sentence, ChatVoice voice)
    {
        var told = new ToldHoles(at, sentence);
        return new ChatText(MessageText.Format(AwakeUserText.Told, told)) { Voice = voice };
    }

    /// <summary>The line that says why the watch goes on with single photos, at the time it is told.</summary>
    public ChatText Write(StreamTrouble why)
    {
        var now = clock.GetLocalNow();
        var reason = why switch
        {
            StreamTrouble.NotOffered => SignUserText.SinglesNotOffered,
            StreamTrouble.OlderEye => SignUserText.SinglesOlderEye,
            StreamTrouble.TooWarm => SignUserText.SinglesTooWarm,
            StreamTrouble.WarmthUnread => SignUserText.SinglesWarmthUnread,
            StreamTrouble.EyeLost => SignUserText.SinglesEyeLost,
            _ => SignUserText.SinglesNotAllowed
        };
        return Tell(_times.Time(now, now), MessageText.Format(reason), ChatVoice.Wrong) with { At = now };
    }

    /// <summary>Whom a look that found nothing new saw.</summary>
    private static string Looked(SignOfLife sign)
    {
        // A place is said for everybody or for nobody, or the one without would sound as if they are elsewhere.
        var isPlaced = sign.Who.Count > 0 && sign.Who.All(one => one.Place is not null || one.Landmark is not null);
        var who = isPlaced ? string.Join("; ", sign.Who.Select(Placed)) : Name(sign);
        return MessageText.Format(SignUserText.Looked, new WhoHoles(who));
    }

    /// <summary>Everybody by name, or only how many where not all of them have one.</summary>
    private static string Name(SignOfLife sign)
    {
        if (sign.Who.Count > 0) return AwakeWords.Join([.. sign.Who.Select(one => AwakeWords.NameOf(one.Person))]);

        return MessageText.Format(sign.People is PeopleSeen.One ? SignUserText.Somebody : SignUserText.More);
    }

    /// <summary>One person with the room landmark and picture side the look has for them.</summary>
    private static string Placed(PersonInSight one)
    {
        var side = one.Place switch
        {
            FirstPlace.Left => MessageText.Format(SignUserText.OnTheLeft),
            FirstPlace.Right => MessageText.Format(SignUserText.OnTheRight),
            null => null,
            _ => MessageText.Format(SignUserText.InTheMiddle)
        };
        var where = one.Landmark is not null && side is not null ? $"{one.Landmark} {side}" : one.Landmark ?? side;
        return MessageText.Format(SignUserText.Placed, new PersonPlaceHoles(AwakeWords.NameOf(one.Person), where!));
    }
}

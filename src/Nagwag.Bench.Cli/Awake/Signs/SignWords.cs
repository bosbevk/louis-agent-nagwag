using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Signs;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Bench.Cli.Awake.Signs;

/// <summary>The short line that tells the person the watching goes on, all of it in the program's own words.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class SignWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The line for this.</summary>
    public string Write(SignOfLife sign)
    {
        var now = clock.GetLocalNow();
        // A look's line comes often, so it says its second too.
        if (sign.Kind is SignKind.StillLooking or SignKind.StillCannotSee)
        {
            var sentence = sign.Kind is SignKind.StillLooking
                ? AddOpen(Looked(sign), sign)
                : MessageText.Format(SignUserText.CannotSee);
            return MessageText.Format(AwakeUserText.Told, new ToldHoles(_times.Time(sign.At, now), sentence));
        }

        var said = AddOpen(Quiet(sign, _times.Minute(sign.PhotoAt, now)), sign);
        return MessageText.Format(AwakeUserText.Told, new ToldHoles(_times.Minute(sign.At, now), said));
    }

    /// <summary>These words, and after them where whatever is still open was last seen.</summary>
    private static string AddOpen(string said, SignOfLife sign) =>
        sign.StillOpen.Length == 0 ? said : $"{said} {sign.StillOpen}";

    /// <summary>What a look that found nothing new saw.</summary>
    private static string Looked(SignOfLife sign)
    {
        if (sign.People is PeopleSeen.None) return MessageText.Format(SignUserText.NobodyThere);
        if (sign.People is PeopleSeen.CannotTell) return MessageText.Format(SignUserText.Unclear);

        // A place is said for everybody or for nobody, or the one without would sound as if they are elsewhere.
        var isPlaced = sign.Who.Count > 0 && sign.Who.All(one => one.Place is not null);
        var who = isPlaced ? string.Join("; ", sign.Who.Select(Placed)) : Name(sign);
        return MessageText.Format(SignUserText.Looked, new WhoHoles(who));
    }

    /// <summary>Whom the last photo showed. Quiet sensors never say the place is empty.</summary>
    private static string Quiet(SignOfLife sign, string photoAt)
    {
        if (sign.People is PeopleSeen.None)
            return MessageText.Format(SignUserText.QuietNobody, new PhotoAtHoles(photoAt));

        var still = sign.Who.Count > 1 ? SignUserText.QuietMany : SignUserText.QuietOne;
        return MessageText.Format(still, new WhoAtHoles(Start(Name(sign)), photoAt));
    }

    /// <summary>Everybody by name, or only how many where not all of them have one.</summary>
    private static string Name(SignOfLife sign)
    {
        if (sign.Who.Count > 0) return Join([.. sign.Who.Select(one => AwakeWords.NameOf(one.Person))]);

        return MessageText.Format(IsOne(sign) ? SignUserText.Somebody : SignUserText.More);
    }

    /// <summary>One person with the part of the picture they are in.</summary>
    private static string Placed(PersonInSight one)
    {
        var where = one.Place switch
        {
            FirstPlace.Left => SignUserText.OnTheLeft,
            FirstPlace.Right => SignUserText.OnTheRight,
            _ => SignUserText.InTheMiddle
        };
        return MessageText.Format(where, new NameHoles(AwakeWords.NameOf(one.Person)));
    }

    private static bool IsOne(SignOfLife sign) => sign.People is PeopleSeen.One;

    private static string Join(IReadOnlyList<string> names) => AwakeWords.Join(names);

    /// <summary>The words with a capital, since they start a sentence.</summary>
    private static string Start(string words) => char.ToUpper(words[0], CultureInfo.InvariantCulture) + words[1..];
}

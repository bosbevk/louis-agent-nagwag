using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Messages.Open.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Things;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements.Story.Open;

/// <summary>
/// The program's words for what is open, to the person and to an AI. None of them is a model's: a thing has our own
/// word from the list, so they may stand outside a frame.
/// </summary>
/// <param name="clock">The time, and the person's own time of day.</param>
internal sealed class OpenWords(TimeProvider clock)
{
    private const string ToTheSecond = "HH:mm:ss";

    /// <summary>What was seen no longer ago than this was seen a moment ago, and anything else at its time.</summary>
    private static readonly TimeSpan AMoment = TimeSpan.FromMinutes(1);

    /// <summary>What is open, and that nobody may be calmed; empty while nothing is.</summary>
    public string TellTheAi(IReadOnlyList<OpenThing> things, DateTimeOffset? toldToGetUpAt)
    {
        var open = TellOpen(things, toldToGetUpAt, OpenMessage.YouToldToGetUp);
        return open.Count == 0 ? "" : string.Join('\n', [.. open, MessageText.Format(OpenMessage.NeverCalm)]);
    }

    /// <summary>What is open, as facts alone.</summary>
    public string TellInTheStory(IReadOnlyList<OpenThing> things, DateTimeOffset? toldToGetUpAt) =>
        string.Join('\n', TellOpen(things, toldToGetUpAt, OpenMessage.ToldToGetUp));

    /// <summary>When and where each thing was last, for a line of the person's.</summary>
    public string TellLastSeen(IReadOnlyList<OpenThing> things) => string.Join(' ', things.Select(thing =>
    {
        var seen = new ThingSeenHoles(NameOf(thing), JoinWith(", ", TellAt(thing.LastAt), SpotOf(thing)));
        return MessageText.Format(OpenMessage.LastSeen, seen);
    }));

    /// <summary>What the person hears of a thing, without the full stop, as every step's words are.</summary>
    /// <param name="kind">What happened with it.</param>
    /// <param name="thing">The thing, as it was last seen.</param>
    /// <param name="at">When the look was that this is about.</param>
    public string TellStep(StepKind kind, OpenThing thing, DateTimeOffset at) => kind is StepKind.ThingOutOfSight
        ? TellOutOfSight(thing, at)
        : TellSeen(kind is StepKind.ThingSeenAgain, thing);

    private static string TellSeen(bool isAgain, OpenThing thing)
    {
        var name = new ThingHoles(NameOf(thing));
        var sees = MessageText.Format(isAgain ? OpenMessage.SeesAgain
            : "aeiou".Contains(name.Thing[0]) ? OpenMessage.SeesAn : OpenMessage.SeesA, name);
        var who = new WhoHoles(thing.Last.Who);
        var has = who.Who.Length == 0 ? "" : MessageText.Format(OpenMessage.HasIt, who);
        return JoinWith(": ", sees, JoinWith(", ", has, SpotOf(thing)));
    }

    private string TellOutOfSight(OpenThing thing, DateTimeOffset at)
    {
        var when = at - thing.LastAt <= AMoment ? MessageText.Format(OpenMessage.AMomentAgo) : TellAt(thing.LastAt);
        var (spot, who) = (SpotOf(thing), TellWith(thing));
        // "It was on the right a moment ago, with man 1", or without a place "It was with man 1 a moment ago".
        var seen = spot.Length > 0
            ? JoinWith(", ", $"{spot} {when}", who)
            : $"{(who.Length > 0 ? who : MessageText.Format(OpenMessage.There))} {when}";
        return MessageText.Format(OpenMessage.OutOfSight, new ThingSeenHoles(NameOf(thing), seen));
    }

    private List<string> TellOpen(IReadOnlyList<OpenThing> things, DateTimeOffset? toldToGetUpAt, OpenMessage told)
    {
        List<string> open = [.. things.Select(TellThing)];
        if (toldToGetUpAt is not { } at) return open;

        var time = new TimeHoles(LocalTimes.Write(at, clock, ToTheSecond));
        open.Add(MessageText.Format(told, time));
        return open;
    }

    private string TellThing(OpenThing thing)
    {
        var at = $"{LocalTimes.Write(thing.LastAt, clock, ToTheSecond)} {SpotOf(thing)}".TrimEnd();
        var seen = new ThingSeenHoles(NameOf(thing), JoinWith(", ", at, TellWith(thing)));
        var open = MessageText.Format(OpenMessage.ThingIsOpen, seen);
        return thing.IsInTheNewest ? open : $"{open} {MessageText.Format(OpenMessage.NotInTheNewest)}";
    }

    private string TellAt(DateTimeOffset at)
    {
        var time = new TimeHoles(LocalTimes.Write(at, clock));
        return MessageText.Format(OpenMessage.AtTime, time);
    }

    private static string TellWith(OpenThing thing)
    {
        var who = new WhoHoles(thing.Last.Who);
        return who.Who.Length == 0 ? "" : MessageText.Format(OpenMessage.With, who);
    }

    private static string NameOf(OpenThing thing) => ThingWords.NameOf(thing.Last.Thing);

    private static string SpotOf(OpenThing thing) => StateWords.TellSpot(thing.Last.Spot);

    private static string JoinWith(string between, params string[] parts) =>
        string.Join(between, parts.Where(part => part.Length > 0));
}

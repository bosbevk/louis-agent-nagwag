using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Naming;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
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
    public string Write(AwakeNews news) => Read(news).Line;

    /// <summary>The line, and in it the time and the sentence on their own, each made once.</summary>
    public (string At, string Sentence, string Line) Read(AwakeNews news)
    {
        var at = _times.Minute(news.MovementAt, clock.GetLocalNow());
        if ((TellSaid(news) ?? TellOf(news)) is { } said)
        {
            var offer = news.HasPhoto ? AwakeUserText.ToldWithPhoto : AwakeUserText.Told;
            return (at, said, MessageText.Format(offer, new ToldHoles(at, said)));
        }

        var reason = ReasonFor(news);
        return (at, reason, MessageText.Format(AwakeUserText.CantTell, new NoLookHoles(at, reason)));
    }

    /// <summary>
    /// The AI's words, and after them that those it named too surely only look like the ones of before; none when it
    /// said nothing.
    /// </summary>
    private static string? TellSaid(AwakeNews news)
    {
        if (news is not { Said: { } said, OnlyLooksLike: { Count: > 0 } people }) return news.Said;

        // Its words may have been cut, and another sentence follows them.
        var whole = said[^1] is '.' or '!' or '?' or '"' ? said : $"{said}.";
        return people.Aggregate(whole, (told, person) =>
        {
            var like = new LooksLikeAgainHoles(told, person.TellName());
            return MessageText.Format(AwakeUserText.LooksLikeAgain, like);
        });
    }

    /// <summary>The program's own sentence for people the AI had no word for; none when it isn't about any.</summary>
    private static string? TellOf(AwakeNews news) => news.Sees switch
    {
        _ when news.TellsNames => TellNames(news.Names!),
        PeopleSeen.One => MessageText.Format(AwakeUserText.SeesSomebody),
        PeopleSeen.MoreThanOne => MessageText.Format(AwakeUserText.SeesMore),
        _ => null
    };

    /// <summary>The sentence with everybody's name.</summary>
    private static string TellNames(IReadOnlyList<SeenPerson> names)
    {
        var all = names.Select(NameOf).ToList();
        var people = all is [var only]
            ? only
            : MessageText.Format(AwakeUserText.AndLast, new LastOfHoles(string.Join(", ", all[..^1]), all[^1]));
        var named = new NamedHoles(people);
        return MessageText.Format(AwakeUserText.SeesNamed, named);
    }

    /// <summary>One person's name. Nobody is ever said to be the one of before.</summary>
    private static string NameOf(SeenPerson person)
    {
        if (!person.IsAgain) return person.TellName();

        var like = new LooksLikeHoles(person.TellName());
        return MessageText.Format(AwakeUserText.LooksLike, like);
    }

    /// <summary>
    /// The whole sentence for why nobody could look. What the Eye itself said names tools and states, so it is never
    /// part of it.
    /// </summary>
    private string ReasonFor(AwakeNews news)
    {
        var why = news.Why ?? NoLook.AiFailed;
        if (why is NoLook.HourFull)
        {
            var again = news.LooksAgainAt ?? throw new InvalidOperationException();
            var until = new UntilHoles(_times.Minute(again, clock.GetLocalNow()));
            return MessageText.Format(AwakeUserText.HourFull, until);
        }

        return MessageText.Format(ReasonOf(why));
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

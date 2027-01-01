using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Awake.Placing;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.First;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Naming;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Placing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Names;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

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

    /// <summary>
    /// The line, the sentence in it on its own, and all that was seen when that sentence is only a part of it.
    /// </summary>
    public (string Sentence, string? InFull, string Line) Read(AwakeNews news)
    {
        var (sentence, inFull, line) = ReadWithNames(news);
        SeenPerson[] people =
        [
            .. news.People, .. news.Names ?? [], .. news.Doubts?.OnlyLooksLike ?? [], .. news.Doubts?.AlsoSees ?? [],
            .. news.Doubts?.WithOwnSentence ?? []
        ];
        return (WithoutNumbers(sentence), inFull is null ? null : WithoutNumbers(inFull), WithoutNumbers(line));

        string WithoutNumbers(string words) => SomebodyWords.Tell(WornNames.Tell(words, people));
    }

    /// <summary>These words of the chat with nobody called by a number, as the watch's own lines have it.</summary>
    /// <param name="words">What the AI wrote.</param>
    /// <param name="known">Those the chat knows by their looks.</param>
    public static string NameByClothes(string words, IReadOnlyList<ListedPerson> known)
    {
        List<SeenPerson> people =
            [.. known.Select(one => new SeenPerson(one.Number, one.Word, one.Looks, IsAgain: false))];
        return SomebodyWords.Tell(WornNames.Tell(words, people));
    }

    private (string Sentence, string? InFull, string Line) ReadWithNames(AwakeNews news)
    {
        var at = _times.Time(news.At, clock.GetLocalNow());
        if ((TellSaid(news) ?? TellOf(news)) is { } said)
        {
            var offer = news is { HasPhoto: true, Asks: true } ? AwakeUserText.ToldWithPhoto : AwakeUserText.Told;
            var inFull = news.InFull is { } all ? AddDoubts(all, news.Doubts) : null;
            return (said, inFull, MessageText.Format(offer, new ToldHoles(at, said)));
        }

        // It is about the looking and not about a photo, so it has the time of now, to the second.
        var (now, reason) = (clock.GetUtcNow(), ReasonFor(news));
        var why = new NoLookHoles(_times.Time(now, clock.GetLocalNow()), reason);
        return (reason, null, MessageText.Format(AwakeUserText.CantTell, why));
    }

    /// <summary>
    /// The AI's words with what the program adds to them: whom they name too surely, and that it saw more than fits;
    /// none when it said nothing.
    /// </summary>
    private static string? TellSaid(AwakeNews news)
    {
        if (news.Said is not { } said) return null;

        var told = AddDoubts(said, news.Doubts);
        if (news.IsOlder) told = MessageText.Format(AwakeUserText.Earlier, new SawMoreHoles(told));
        if (news.InFull is null) return told;

        var part = new SawMoreHoles(EndWhole(told));
        return MessageText.Format(AwakeUserText.SawMore, part);
    }

    /// <summary>These words, and after them whom they name too surely or leave out.</summary>
    internal static string AddDoubts(string said, Doubts? doubts)
    {
        if (doubts is null) return said;

        var told = doubts.OnlyLooksLike.Aggregate(EndWhole(said), (words, person) =>
        {
            var like = new LooksLikeAgainHoles(words, person.TellName());
            return MessageText.Format(AwakeUserText.LooksLikeAgain, like);
        });
        if (doubts.AlsoSees.Count > 0)
        {
            var also = new AlsoSeesHoles(told, NameAll(doubts.AlsoSees));
            told = MessageText.Format(AwakeUserText.AlsoSees, also);
        }

        if (doubts.HasOthers) told = MessageText.Format(AwakeUserText.OthersLookLike, new SawMoreHoles(told));
        return PlacingWords.AddTo(EndWhole(told), doubts.WithOwnSentence);
    }

    /// <summary>These words with a full stop when they have none, since another sentence follows them.</summary>
    private static string EndWhole(string said) => said[^1] is '.' or '!' or '?' or '"' ? said : $"{said}.";

    /// <summary>The sentence for who a small copy of the photo shows at first sight.</summary>
    private static string TellFirst(FirstSight first)
    {
        var one = first.Who switch
        {
            FirstWho.Man => FirstSightText.Man,
            FirstWho.Woman => FirstSightText.Woman,
            FirstWho.Child => FirstSightText.Child,
            _ => FirstSightText.Person
        };
        var many = new ManyHoles(first.Count);
        var who = first.Count > 1 ? MessageText.Format(FirstSightText.Many, many) : MessageText.Format(one);
        var holes = new FirstSightHoles(who, PlacingWords.WhereIs(first.Where));
        return MessageText.Format(first.Sure ? FirstSightText.Sees : FirstSightText.Thinks, holes);
    }

    /// <summary>
    /// The program's own words for what happened or for people the AI had no word for; none when there are none.
    /// </summary>
    private static string? TellOf(AwakeNews news) => news.Sees switch
    {
        _ when news.Steps is { } steps => steps,
        _ when news.First is { } first => TellFirst(first),
        _ when news.TellsNames => TellNames(news.Names!),
        PeopleSeen.One => PlacingWords.AddTo(MessageText.Format(AwakeUserText.SeesSomebody), news.NamesRead),
        PeopleSeen.MoreThanOne => PlacingWords.AddTo(MessageText.Format(AwakeUserText.SeesMore), news.NamesRead),
        _ => null
    };

    /// <summary>The sentence with everybody's name, and one more for each with a sentence of their own.</summary>
    private static string TellNames(IReadOnlyList<SeenPerson> names)
    {
        var others = names.Where(person => !person.HasOwnSentence).ToList();
        var named = others.Count == 0
            ? null
            : MessageText.Format(AwakeUserText.SeesNamed, new NamedHoles(NameAll(others)));
        return PlacingWords.AddTo(named, names.Where(person => person.HasOwnSentence));
    }

    /// <summary>All of them in a row, each as what they are.</summary>
    private static string NameAll(IReadOnlyList<SeenPerson> names) => Join([.. names.Select(NameOf)]);

    /// <summary>These names in a row, with "and" before the last.</summary>
    internal static string Join(IReadOnlyList<string> all)
    {
        if (all is [var only]) return only;

        var people = new LastOfHoles(string.Join(", ", all.SkipLast(1)), all[^1]);
        return MessageText.Format(AwakeUserText.AndLast, people);
    }

    /// <summary>
    /// One person's name, or that they can't be placed yet. Nobody is ever said to be the one of before.
    /// </summary>
    internal static string NameOf(SeenPerson person)
    {
        if (person.Number is null)
        {
            var nameless = new UnplacedHoles(person.TellName());
            return MessageText.Format(PlacingText.Unplaced, nameless);
        }

        if (!person.OnlyLooksAlike) return person.TellName();

        var like = new LooksLikeHoles(person.TellName());
        return MessageText.Format(AwakeUserText.LooksLike, like);
    }

    /// <summary>
    /// The whole sentence for why nobody could look. What the Eye itself said names tools and states, so it is never
    /// part of it.
    /// </summary>
    private string ReasonFor(AwakeNews news)
    {
        if (news is { Why: NoLook.NoCredit, Since: { } since })
        {
            var began = new StillNoCreditHoles(_times.Minute(since, clock.GetLocalNow()));
            return MessageText.Format(AwakeUserText.StillNoCredit, began);
        }

        var why = news.Why ?? NoLook.AiFailed;
        var reason = ReasonOf(why);
        var said = MessageText.Format(reason);
        var isOfTheReading = reason is AwakeUserText.NotRead or AwakeUserText.AiFailed or AwakeUserText.AnswerLost
            or AwakeUserText.TooSlow;
        if (!isOfTheReading) return said;

        var next = news.TriesAgain ? AwakeUserText.TriesAgain : AwakeUserText.LookYourself;
        return $"{said} {MessageText.Format(next)}";
    }

    /// <summary>Why nobody could look, as the person reads it.</summary>
    private static AwakeUserText ReasonOf(NoLook why) => why switch
    {
        NoLook.NoCredit => AwakeUserText.NoCredit,
        NoLook.CreditBack => AwakeUserText.CreditBack,
        NoLook.EyeAway => AwakeUserText.EyeAway,
        NoLook.CameraBusy => AwakeUserText.CameraBusy,
        NoLook.Refused => AwakeUserText.Refused,
        NoLook.NoPhoto => AwakeUserText.NoPhoto,
        NoLook.CannotLook => AwakeUserText.CannotLook,
        NoLook.NotRead => AwakeUserText.NotRead,
        NoLook.AnswerNotTheForm or NoLook.AnswerCutShort or NoLook.AnswerRefused => AwakeUserText.AnswerLost,
        NoLook.ReaderTooSlow => AwakeUserText.TooSlow,
        NoLook.SeesAgain => AwakeUserText.SeesAgain,
        _ => AwakeUserText.AiFailed
    };
}

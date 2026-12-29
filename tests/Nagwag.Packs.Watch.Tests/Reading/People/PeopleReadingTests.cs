using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.Reading.People;

/// <summary>
/// The list of people beside a reading: what it is read as, and that nothing wrong with it ever costs the reading.
/// </summary>
public sealed class PeopleReadingTests
{
    /// <summary>All looks but the last, and that last one as the form allows it.</summary>
    private const string MostLooks = """
        "clothing":"coat","colour":"black","hat":"cap","shoes":"boots"
        """;

    private const string Looks = $$"""{{{MostLooks}},"carries":"bag"}""";

    /// <summary>Somebody as the form writes them, when a list was sent.</summary>
    private const string AMan = $$"""{"word":"man","looks":{{Looks}},"match":"on_the_list","like":1}""";

    private const string AnotherMan = $$"""{"word":"man","looks":{{Looks}},"match":"cannot_tell","like":null}""";

    private static readonly ListedPerson[] Sent = [new(1, PersonWord.Man, Clear)];

    private static readonly PictureToRead NoStrip = new(ReadingTry.Jpeg(1), null);

    /// <summary>Each person is read as they are listed, in the same order.</summary>
    [Test]
    public async Task ThePeople_AreReadInTheirOrder()
    {
        var look = await ReadAsync(Answer("more_than_one", $"[{AMan},{AnotherMan}]"));

        Assert.That(look.Persons, Is.EqualTo(new[] { Man(like: 1), Man() }));
    }

    /// <summary>
    /// Whether they are on the list has three answers, and none is taken for another. An answer and a number that don't
    /// go together are a doubt.
    /// </summary>
    [TestCase("on_the_list", "1", 1, false)]
    [TestCase("somebody_else", "null", null, true)]
    [TestCase("cannot_tell", "null", null, false)]
    [TestCase("on_the_list", "null", null, false)]
    [TestCase("somebody_else", "1", null, false)]
    [TestCase("cannot_tell", "1", null, false)]
    public async Task TheThreeAnswers_AreNeverMixedUp(string match, string like, int? number, bool isSomebodyElse)
    {
        var person = $$"""{"word":"man","looks":{{Looks}},"match":"{{match}}","like":{{like}}}""";

        var read = (await ReadAsync(Answer("one", $"[{person}]"))).Persons.Single();

        Assert.That((read.Like, read.IsSomebodyElse), Is.EqualTo((number, isSomebodyElse)));
    }

    /// <summary>
    /// When the count and the list disagree, the one that says more people counts. A list that is empty takes nobody
    /// away, and one that is there never makes fewer of them.
    /// </summary>
    [TestCase("one", 0, PeopleSeen.One)]
    [TestCase("more_than_one", 1, PeopleSeen.MoreThanOne)]
    [TestCase("none", 1, PeopleSeen.One)]
    [TestCase("cannot_tell", 1, PeopleSeen.One)]
    [TestCase("one", 2, PeopleSeen.MoreThanOne)]
    [TestCase("none", 2, PeopleSeen.MoreThanOne)]
    [TestCase("none", 0, PeopleSeen.None)]
    [TestCase("cannot_tell", 0, PeopleSeen.CannotTell)]
    public async Task TheOneThatSaysMorePeople_Counts(string people, int listed, PeopleSeen counted)
    {
        var persons = string.Join(',', Enumerable.Repeat(AnotherMan, listed));

        var look = await ReadAsync(Answer(people, $"[{persons}]"));

        Assert.That((look.MostPeople, look.Persons.Count), Is.EqualTo((counted, listed)));
        Assert.That(look.Reading.People, Is.EqualTo(await CountAloneAsync(people)), "the form's own count stays");
    }

    /// <summary>What the same count is read as with nobody on the list.</summary>
    private static async Task<PeopleSeen> CountAloneAsync(string people) =>
        (await ReadAsync(Answer(people, "[]"))).Reading.People;

    /// <summary>
    /// A list that is wrong in any one way, or that isn't there, is no list. The rest of the answer is read as ever, so
    /// the person who was seen is told of.
    /// </summary>
    [TestCase("{}")]
    [TestCase("null")]
    [TestCase("[null]")]
    [TestCase("""[{"word":"man"}]""")]
    [TestCase("""[{"word":"man","looks":null,"match":"cannot_tell","like":null}]""")]
    [TestCase($"""[{AnotherMan},"man"]""")]
    [TestCase($$"""[{"word":"robot","looks":{{Looks}},"match":"cannot_tell","like":null}]""")]
    [TestCase($$"""[{"word":"man, woman","looks":{{Looks}},"match":"cannot_tell","like":null}]""")]
    [TestCase($$"""[{"word":"man","looks":{{{MostLooks}},"carries":"man 1"},"match":"cannot_tell","like":null}]""")]
    [TestCase($$"""[{"word":"man","word":"man","looks":{{Looks}},"match":"cannot_tell","like":null}]""")]
    [TestCase($$"""[{"word":"man","looks":{{Looks}},"match":"on_the_list","like":"1"}]""")]
    [TestCase($$"""[{"word":"man","looks":{{Looks}},"match":"cannot_tell","like":null,"name":"Jan"}]""")]
    public async Task AListThatIsWrong_CostsTheListAlone(string persons)
    {
        var look = await ReadAsync(Answer("one", persons));

        Assert.Multiple(() =>
        {
            Assert.That(look.Persons, Is.Empty);
            Assert.That(look.Reading.People, Is.EqualTo(PeopleSeen.One));
            Assert.That(look.Reading.Seen.Single().What, Is.EqualTo("A man stands at the gate."));
        });
        // The same answer with a list that is right has one, so it is the list that was refused.
        Assert.That((await ReadAsync(Answer("one", $"[{AnotherMan}]"))).Persons, Has.Count.EqualTo(1));
    }

    /// <summary>An answer that was no reading without the list is none with it either.</summary>
    [TestCase("no form")]
    [TestCase("[]")]
    [TestCase("""{"seen":[],"cannot_tell":[],"people":"none","writing_to_you":false,"persons":[]}""")]
    public void AnAnswerThatIsNoReading_StaysNone(string answer) =>
        Assert.That(Assert.ThrowsAsync<ReadingFailedException>(() => ReadAsync(answer))!.Why,
            Is.EqualTo(ReadingFailure.NotTheForm));

    /// <summary>Whoever is listed lives on, however little of the rest can be used.</summary>
    [TestCase("\"none\"")]
    [TestCase("\"2\"")]
    public async Task SomebodyListed_IsAReadingOfTheirOwn(string people)
    {
        var look = await ReadAsync($$"""
            {"seen":[null],"cannot_tell":[],"people":{{people}},"writing_to_you":false,"persons":[{{AnotherMan}}]}
            """);

        Assert.That((look.Persons.Count, look.MostPeople), Is.EqualTo((1, PeopleSeen.One)));
    }

    /// <summary>
    /// An answer that broke off anywhere in the list costs the list alone, whether or not the model says that it ran
    /// out of room.
    /// </summary>
    [Test]
    public async Task AnAnswerCutInTheList_KeepsTheReading([Values("length", "stop")] string because,
        [Values("", "[", "[{\"word\":\"ma", $"[{AMan}", $"[{AMan},{{")] string begun)
    {
        var whole = Answer("one", "|");

        var look = await ReadAsync(whole[..whole.IndexOf('|')] + begun, because);

        Assert.That((look.Reading.People, look.Reading.Seen.Single().What, look.Persons.Count),
            Is.EqualTo((PeopleSeen.One, "A man stands at the gate.", 0)));
    }

    /// <summary>
    /// One that broke off before the list, or whose own lines only speak of one, is no reading, as it always was.
    /// </summary>
    [TestCase("""{"seen":[{"what":"A man.","pictures":[1]}],"cannot_tell":[],"people":"one","writing""")]
    [TestCase("""{"seen":[{"what":"\"persons\":[","pictures":[1]}],"cannot_tell":["persons""")]
    public void AnAnswerCutBeforeTheList_StaysNone(string answer) =>
        Assert.That(
            (Assert.ThrowsAsync<ReadingFailedException>(() => ReadAsync(answer, "length"))!.Why,
                Assert.ThrowsAsync<ReadingFailedException>(() => ReadAsync(answer))!.Why),
            Is.EqualTo((ReadingFailure.CutShort, ReadingFailure.NotTheForm)));

    /// <summary>The list's own tokens never ask a model for more than a person may set for an answer.</summary>
    [TestCase(1000, 2000)]
    [TestCase(7500, 8000)]
    [TestCase(8000, 8000)]
    public async Task TheTokens_StayWithinTheMost(int set, int asked)
    {
        var model = PretendModel.Saying(Answer("one", "[]"));

        await new PictureReader(model, ReadingLimits.Default with { AnswerTokens = set }, TimeProvider.System)
            .ReadLookAsync(NoStrip, Sent, CancellationToken.None);

        Assert.That(model.Asks.Single().Options!.MaxOutputTokens, Is.EqualTo(asked));
    }

    /// <summary>Of a crowd as many as fit are read, and all of them still count as more than one.</summary>
    [Test]
    public async Task ACrowd_IsReadUpToTheMost()
    {
        var look = await ReadAsync(Answer("one", $"[{string.Join(',', Enumerable.Repeat(AnotherMan, 21))}]"));

        Assert.That((look.Persons.Count, look.MostPeople), Is.EqualTo((20, PeopleSeen.MoreThanOne)));
    }

    /// <summary>With nobody on the list, neither it nor whom somebody looks like is in the request.</summary>
    [Test]
    public async Task WithNobodyOnTheList_NothingIsAskedOfIt()
    {
        var (without, with) = (await AskAsync([]), await AskAsync(Sent));

        Assert.Multiple(() =>
        {
            Assert.That(TextOf(without), Does.Contain("persons: ").And.Not.Contain("like:").And.Not.Contain("list to"));
            Assert.That(SchemaOf(without), Does.Contain("persons").And.Not.Contain("like"));
            Assert.That(TextOf(with), Does.Contain("like: ").And.Contain("1: man, clothing coat, colour black"));
            Assert.That(SchemaOf(with), Does.Contain("\"like\"").And.Contain("somebody_else"));
        });
    }

    /// <summary>
    /// The list never breaks off or runs out an answer that fitted without it: there are tokens and time for it on top
    /// of what the person allows a reading. After that it ends as any reading does.
    /// </summary>
    [Test]
    public async Task TheList_HasRoomAndTimeOfItsOwn()
    {
        var ask = await AskAsync(Sent);
        var clock = new FakeTimeProvider();
        var read = new PictureReader(PretendModel.Silent(), ReadingLimits.Default, clock)
            .ReadLookAsync(NoStrip, Sent, CancellationToken.None);
        clock.Advance(ReadingLimits.Default.OnePicture + TimeSpan.FromSeconds(4.9));
        var isStillRead = !read.IsCompleted;
        clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.That((ask.Options!.MaxOutputTokens, isStillRead), Is.EqualTo((5000, true)));
        Assert.That(Assert.ThrowsAsync<ReadingFailedException>(() => read.WaitAsync(TimeSpan.FromSeconds(20)))!.Why,
            Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A whole answer with this count and this list.</summary>
    private static string Answer(string people, string persons) =>
        $$"""
          {"seen":[{"what":"A man stands at the gate.","pictures":[1]}],"cannot_tell":[],"people":"{{people}}",
          "writing_to_you":false,"persons":{{persons}}}
          """;

    /// <summary>Has this answer read, to a request that sent the list.</summary>
    private static Task<LookReading> ReadAsync(string answer, string because = "stop") =>
        new PictureReader(PretendModel.Saying(answer, new ChatFinishReason(because)), ReadingLimits.Default,
                TimeProvider.System)
            .ReadLookAsync(NoStrip, Sent, CancellationToken.None);

    /// <summary>The request that goes out with these on the list.</summary>
    private static async Task<KeptAsk> AskAsync(IReadOnlyList<ListedPerson> listed)
    {
        var model = PretendModel.Saying(Answer("one", "[]"));
        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
            .ReadLookAsync(NoStrip, listed, CancellationToken.None);
        return model.Asks.Single();
    }

    /// <summary>All the words of a request.</summary>
    private static string TextOf(KeptAsk ask) => ask.Words();

    /// <summary>The form a request asks for.</summary>
    private static string SchemaOf(KeptAsk ask) =>
        ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value.GetRawText();
}

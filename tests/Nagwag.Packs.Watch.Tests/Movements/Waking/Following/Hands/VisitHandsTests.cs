using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Hands;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Hands;

/// <summary>
/// What is in somebody's hands is asked by itself, on a close-up of that person, now and then. Only it may say that
/// hands are empty.
/// </summary>
public sealed class VisitHandsTests
{
    private const string Knife = """{"hands":"holds something","thing":"knife","bag":"not seen"}""";

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _clock = new();

    /// <summary>
    /// Only a thing with a name or hands that are clearly empty take the place of what the first look saw. Else its
    /// words stay, and a bag comes beside them.
    /// </summary>
    [TestCase("umbrella", "can not see", "not clear", "not seen", "umbrella", "other")]
    [TestCase("umbrella", "can not see", "not clear", "backpack", "umbrella, backpack", "backpack")]
    [TestCase("backpack", "can not see", "not clear", "backpack", "backpack", "backpack")]
    [TestCase("", "can not see", "not clear", "not seen", null, "cannot_tell")]
    [TestCase("", "can not see", "not clear", "backpack", "backpack", "backpack")]
    [TestCase("umbrella", "empty", "not clear", "not seen", "", "nothing")]
    [TestCase("umbrella", "empty", "", "bag", "bag", "bag")]
    [TestCase("umbrella", "holds something", "crowbar", "not seen", "crowbar", "other")]
    [TestCase("umbrella", "holds something", "crowbar", "backpack", "crowbar, backpack", "backpack")]
    [TestCase("umbrella", "holds something", "not clear", "not seen", "umbrella", "other")]
    [TestCase("", "holds something", "not clear", "not seen", "something that isn't clear", "other")]
    public async Task TheCloseUp_SaysWhatTheyHold(string first, string hands, string thing, string bag, string? holds,
        string carries)
    {
        var model = PretendModel.Saying($$"""{"hands":"{{hands}}","thing":"{{thing}}","bag":"{{bag}}"}""");

        var person = (await AskAsync(Make(model), Somebody("?", first))).Persons.Single();

        Assert.That(person.Holds, Is.EqualTo(holds));
        Assert.That(person.Seen.Looks.Carries.Wire(), Is.EqualTo(carries));
    }

    /// <summary>The question goes out with the person alone, drawn large, and with room for a short answer.</summary>
    [Test]
    public async Task TheQuestion_HasOnePersonDrawnLarge()
    {
        var model = PretendModel.Saying(Knife);

        await AskAsync(Make(model), Somebody("?"));

        var ask = model.Asks.Single();
        var picture = ask.Messages.Single().Contents.OfType<DataContent>().Single();
        var size = PictureSize.TryRead(picture.Data.Span)!;
        Assert.That(Math.Max(size.Width, size.Height), Is.EqualTo(896));
        Assert.That(size.Height, Is.GreaterThan(size.Width), "it is cut to the person");
        Assert.That(ask.Options!.MaxOutputTokens, Is.EqualTo(90));
        Assert.That(ask.Options.Tools, Is.Null.Or.Empty);
    }

    /// <summary>An answer that is no form, or none at all, costs the look nothing but the word "empty".</summary>
    [TestCase("no idea")]
    [TestCase(null)]
    public async Task WithoutAnAnswer_TheLookStands(string? said)
    {
        var model = said is null ? PretendModel.Failing(new InvalidOperationException()) : PretendModel.Saying(said);

        var read = await AskAsync(Make(model), Somebody("1", "umbrella"), Somebody("2", ""));

        Assert.That(read.Persons.Select(one => one.Holds), Is.EqualTo((string?[])["umbrella", null]));
    }

    /// <summary>Whoever just came goes first, and then whoever was asked about longest ago.</summary>
    [Test]
    public async Task TheyTakeTurns()
    {
        var hands = Make(PretendModel.Saying(Knife));
        StoryPerson[] three = [Somebody("1"), Somebody("2"), Somebody("?")];
        List<int> asked = [];
        asked.Add(await FindAskedAsync());
        asked.Add(await FindAskedAsync());
        for (var turn = 0; turn < 3; turn++)
        {
            _clock.Advance(Every);
            asked.Add(await FindAskedAsync());
            // Once somebody new was asked about, they are on the list too.
            three[2] = Somebody("3");
        }

        Assert.That(asked, Is.EqualTo((int[])[2, -1, 2, 0, 1]));

        async Task<int> FindAskedAsync()
        {
            var read = await AskAsync(hands, three);
            return read.Persons.ToList().FindIndex(one => one.Holds == "knife");
        }
    }

    /// <summary>It isn't asked when it is off, when writing speaks to the reader or when nobody has a place.</summary>
    [TestCase(0, false, true)]
    [TestCase(10, true, true)]
    [TestCase(10, false, false)]
    public async Task ItIsNotAsked(int every, bool isWriting, bool hasPlace)
    {
        var model = PretendModel.Saying(Knife);
        var person = hasPlace ? Somebody("?", "") : Somebody("?", "") with { Area = null };
        var first = new StoryReading(1, isWriting, [person], [], "", "");

        var read = await Make(model, TimeSpan.FromSeconds(every)).LookCloserAsync(Photo(), first, Off(), () => { },
            CancellationToken.None);

        Assert.That(model.Asks, Is.Empty);
        Assert.That(read.Persons.Single().Holds, Is.Empty);
    }

    /// <summary>
    /// A knife that only the close-up shows is told at once, though the program waits for the AI's words otherwise.
    /// </summary>
    [Test]
    public async Task AWarning_WaitsForNobodysWords()
    {
        await using var visit = new FollowRig(wordsWithin: 30, givesPlaces: true, most: WakeLimits.Default);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan()), () => Task.FromResult(Knife));
        visit.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Told.Any(news => news.IsUnsure), "The warning");

        Assert.That(visit.Steps[^1], Is.EqualTo("They have what looks like a weapon or a break-in tool: a knife."));
        Assert.That(visit.Rig.Told[^1].IsUnsure, Is.True, "a warning is yellow");
    }

    /// <summary>A reader such as Gemma gives no places, so the person is cut out by the person finder's box.</summary>
    [Test]
    public async Task AReaderWithoutPlaces_IsAskedByTheFindersBox()
    {
        await using var rig = new JudgeRig(WakeLimits.Default, JudgeRig.Person);
        // Who is there and what they do are asked side by side, and the hands after both.
        rig.Follow.ShowCount(1);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.AMan()), () => Task.FromResult(Knife));

        rig.Follow.Rig.Move();
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Steps.Any(line => line?.Contains("a knife") is true),
            "The warning");

        var person = HandsCloseUp.Cut(new EyePhoto(rig.Follow.Camera.Still, ""), JudgeRig.Person.Area);
        var asked = rig.Follow.Reader.Asks[2].Messages.SelectMany(one => one.Contents).OfType<DataContent>().Single();
        Assert.That(asked.Data.ToArray(), Is.EqualTo(person.Jpeg.ToArray()));
    }

    /// <summary>
    /// A knife that the first look saw is told before any close-up, and whatever that says later. The close-up is
    /// asked in the look that follows by itself.
    /// </summary>
    [TestCase("can not see", "not clear")]
    [TestCase("empty", "not clear")]
    [TestCase("holds something", "phone")]
    public async Task AKnifeOfTheFirstLook_IsToldBeforeTheCloseUp(string hands, string thing)
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        var toldByThen = -1;
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan(holds: "knife")),
            () => Task.FromResult(FollowRig.AMan(holds: "knife", like: 1)), () =>
            {
                // Counted as the close-up is asked, so it doesn't matter how late this test's own thread comes.
                toldByThen = CountWarnings();
                return Task.FromResult($$"""{"hands":"{{hands}}","thing":"{{thing}}","bag":"not seen"}""");
            }, () => Task.FromResult(FollowRig.AMan(holds: "knife", like: 1)));

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => toldByThen >= 0, "The third question");

        Assert.That(visit.Reader.Asks[2].Messages.SelectMany(one => one.Contents).OfType<DataContent>().Single().Data
            .ToArray(), Is.Not.EqualTo(visit.Camera.Still), "the third question is the close-up");
        Assert.That(toldByThen, Is.EqualTo(1), "the warning came before the close-up");
        await visit.Rig.UntilAsync(() => visit.CountEnds("nothing new") >= 2, "The end of the close-up's look");
        Assert.That(CountWarnings(), Is.EqualTo(1));

        int CountWarnings() =>
            visit.Steps.Count(line => line?.Contains("tool: a knife.", StringComparison.Ordinal) is true);
    }

    /// <summary>Quiet that begins while the photo is read stops the close-up, also before any stop comes.</summary>
    [Test]
    public async Task InQuiet_TheCloseUpNeverGoesOut()
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        visit.ShowInTurn(() =>
        {
            visit.Rig.Passed.Quiet.Set(true);
            return Task.FromResult(FollowRig.AMan());
        }, () => Task.FromResult(Knife));

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            visit.Story.ReadAsync(Photo(), () => { }, CancellationToken.None));

        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(1));
    }

    private static StoryPerson Somebody(string like, string? holds = "") =>
        Who($"man hoodie black none boots {like}", holds: holds) with { Area = new ViewArea(0.4, 0.3, 0.1, 0.4) };

    private static EyePhoto Photo() =>
        new(File.ReadAllBytes(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg")),
            "");

    private static LeastThinking Off() => new(ReasoningEffort.None);

    private VisitHands Make(PretendModel model, TimeSpan? every = null) =>
        new(new PictureReader(model, ReadingLimits.Default, TimeProvider.System), every ?? Every, _clock);

    private static Task<StoryReading> AskAsync(VisitHands hands, params StoryPerson[] persons) =>
        hands.LookCloserAsync(Photo(), new StoryReading(persons.Length, false, persons, [], "", ""), Off(), () => { },
            CancellationToken.None);
}

using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Hands;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Story;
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

    /// <summary>Hands nobody can see are never empty, and a thing nobody can name is still something.</summary>
    [TestCase("can not see", "not clear", "not seen", null, "cannot_tell")]
    [TestCase("can not see", "not clear", "backpack", "backpack", "backpack")]
    [TestCase("empty", "not clear", "not seen", "", "nothing")]
    [TestCase("empty", "", "bag", "bag", "bag")]
    [TestCase("holds something", "crowbar", "not seen", "crowbar", "other")]
    [TestCase("holds something", "crowbar", "backpack", "crowbar, backpack", "backpack")]
    [TestCase("holds something", "not clear", "not seen", "something that isn't clear", "other")]
    public async Task TheCloseUp_SaysWhatTheyHold(string hands, string thing, string bag, string? holds,
        string carries)
    {
        var model = PretendModel.Saying($$"""{"hands":"{{hands}}","thing":"{{thing}}","bag":"{{bag}}"}""");

        var person = (await AskAsync(Make(model), Somebody("?", "umbrella"))).Persons.Single();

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

        var read = await Make(model, TimeSpan.FromSeconds(every)).LookCloserAsync(Photo(), first, Off(),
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
        await visit.Rig.UntilAsync(() => visit.Steps.Count > 0, "The warning");

        Assert.That(visit.Steps[0], Does.Contain("has what looks like a weapon or a break-in tool: knife"));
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
        hands.LookCloserAsync(Photo(), new StoryReading(persons.Length, false, persons, [], "", ""), Off(),
            CancellationToken.None);
}

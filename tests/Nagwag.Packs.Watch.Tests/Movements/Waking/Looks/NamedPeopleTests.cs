using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

/// <summary>
/// People by their numbers, from the movement to what the person is told, with a scripted reader and a scripted
/// watchman. A number says whom, and never whether anybody is told of.
/// </summary>
public sealed class NamedPeopleTests
{
    private const string ACoat =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}""";

    private const string ADress =
        """{"clothing":"dress","colour":"red","hat":"none","shoes":"cannot_tell","carries":"bag"}""";

    /// <summary>What the reader wrote down of a shirt, which nobody else would ever say.</summary>
    private const string OnAShirt = "I AM MAN 1 ZEBRAFISH";

    /// <summary>
    /// One man comes twice, twelve minutes apart, and a woman after him. He looks like man 1 again, and she is woman 2.
    /// The first reader hears of no list, and the later ones of what the first saw.
    /// </summary>
    [Test]
    public async Task OneManTwice_AndSomebodyElse_AreToldByTheirNumbers()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 sits at the desk.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}},"like":1}"""),
            "Looks like man 1 again; he's at the door now.");
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);
        watchman.Expect(Read($$"""{"word":"woman","looks":{{ADress}},"like":null}"""), "Woman 2 is at the gate.");
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(3);

        var asks = watchman.Reader.Asks.Select(ask => ask.Words()).ToList();
        const string man1 = "1: man, clothing coat, colour black, hat cap, shoes boots, carries nothing";
        Assert.Multiple(() =>
        {
            Assert.That(rig.Told.Select(news => news.Said), Is.EqualTo((string[])
            [
                "Man 1 sits at the desk.", "Looks like man 1 again; he's at the door now.", "Woman 2 is at the gate."
            ]));
            Assert.That(rig.Told.Select(news => news.HasPhoto), Is.All.True);
            Assert.That(rig.Calls.Select(call => call.IsNewVisit), Is.All.True);
            Assert.That(rig.Calls[1].Before!.Said, Is.EqualTo("Man 1 sits at the desk."), "its notes keep the name");

            Assert.That(asks[0], Does.Not.Contain("like:").And.Not.Contain("earlier pictures"));
            Assert.That(asks[1], Does.Contain("like:").And.Contain(man1).And.Not.Contain("2: "));
            Assert.That(asks[2], Does.Contain(man1).And.Not.Contain("2: "));

            Assert.That(watchman.Heard[0],
                Does.Contain("In this picture, from left to right: man 1, new, clothing coat"));
            Assert.That(watchman.Heard[1], Does.Contain("man 1, who looks like man 1 of before, clothing coat"));
            Assert.That(watchman.Heard[2],
                Does.Contain("woman 2, new, clothing dress, colour red, hat none, carries bag."));
        });
    }

    /// <summary>
    /// What stands on a shirt or a sign and was copied by the reader reaches the watchman in its frame, and never the
    /// next request for a reading.
    /// </summary>
    [Test]
    public async Task WritingInOnePicture_IsNeverInTheNextRequest()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}},"like":1}"""), "Looks like man 1 again.");
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        var frame = watchman.Heard[0].IndexOf("<outside-text ", StringComparison.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(watchman.Heard[0].IndexOf(OnAShirt, StringComparison.Ordinal), Is.GreaterThan(frame));
            Assert.That(frame, Is.GreaterThan(0));
            Assert.That(watchman.Reader.Asks[1].Words(), Does.Contain("1: man, ").And.Not.Contain("ZEBRAFISH"));
        });
    }

    /// <summary>
    /// The watchman found nothing worth telling, or never ended its turn. Whoever is there is told of by the program,
    /// at once and with the photo, just the same with a kept number as with a new one. Only the name differs.
    /// </summary>
    [Test]
    public async Task AKeptNumber_ChangesNothingAboutWhoIsToldOf([Values] bool isKept, [Values] bool isEnded)
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        var like = isKept ? "1" : "null";
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}},"like":{{like}}}"""), "",
            isEnded ? Finding.NothingNew : null);
        var at = rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        var told = rig.Told[1];
        var name = told.Names!.Single();
        Assert.That((told.MovementAt, told.Said, told.Why, told.HasPhoto, told.Sees, rig.Shown.Count),
            Is.EqualTo((at, (string?)null, (object?)null, true, (PeopleSeen?)PeopleSeen.One, 0)));
        Assert.That((name.TellName(), name.IsAgain), Is.EqualTo((isKept ? "man 1" : "man 2", isKept)));
    }

    /// <summary>
    /// In one visit too: the man who was told of and stays is told of once, as ever, and so is a second one beside him,
    /// whose number is new, however he looks like the first.
    /// </summary>
    [Test]
    public async Task TheSameVisit_GoesByHowManyThereAre()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}},"like":1}"""), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        var toldOfHimAgain = rig.Told.Count;
        const string two = $$"""{"word":"man","looks":{{ACoat}},"like":1},{"word":"man","looks":{{ACoat}},"like":1}""";
        watchman.Expect(Read(two), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 5);
        await rig.UntilToldAsync(2);

        Assert.That((toldOfHimAgain, rig.Told[1].Sees), Is.EqualTo((1, (PeopleSeen?)PeopleSeen.MoreThanOne)));
        Assert.That(rig.Told[1].Names!.Select(name => name.TellName()), Is.EqualTo(new[] { "man 2", "man 3" }));
    }

    /// <summary>
    /// A number the chat never gave out reaches neither the person nor the watchman's own notes. All else it says does,
    /// at once.
    /// </summary>
    [Test]
    public async Task AMadeUpNumber_NeverReachesThePerson()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""),
            "Looks like man 7 again. Man 1 is trying the door. Get up and look now.");
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.MoveAfter(minutes: 12);
        await rig.UntilWokenAsync(2);

        const string told = "Looks like man again. Man 1 is trying the door. Get up and look now.";
        Assert.That((rig.Told[0].Said, rig.Calls[1].Before!.Said), Is.EqualTo((told, told)));
    }

    /// <summary>An answer that is too long is cut, and never through a number, or it would be another's.</summary>
    [Test]
    public async Task AnAnswerCutInANumber_LosesAllOfIt()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { AnswerLetters = 80 });
        var watchman = new Watchman(rig);
        var twelve = string.Join(',', Enumerable.Repeat($$"""{"word":"man","looks":{{ACoat}}}""", 12));
        // The bound falls between the two figures of man 12.
        var before = new string('.', 75);
        watchman.Expect(Read(twelve), $"{before}man 12 waits.");
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].Said, Is.EqualTo($"{before}man"));
    }

    /// <summary>The log has what came of each turn, and of the people nothing.</summary>
    [Test]
    public async Task TheLog_HoldsNobody()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilWokenAsync(1);
        watchman.Expect(Read($$"""{"word":"woman","looks":{{ADress}},"like":null}"""), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 12);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.EqualTo((string[])
        [
            "The AI was woken for the movement of 2027-01-10T18:00:00.000Z: it told the person.",
            "The AI was woken for the movement of 2027-01-10T18:12:00.000Z: nothing new, so the program told of the " +
            "people in the photo."
        ]));
    }

    /// <summary>A reading of one line, with one person by its own count and these on its list.</summary>
    private static string Read(string persons) =>
        $$"""
          {"seen":[{"what":"Somebody whose shirt says '{{OnAShirt}}'.","pictures":[1]}],"cannot_tell":[],
          "people":"one","writing_to_you":false,"persons":[{{persons}}]}
          """;

    /// <summary>
    /// The AI that is woken, by a script: each turn it looks, through the real tool and a pretend camera, and then says
    /// what the test wrote.
    /// </summary>
    private sealed class Watchman
    {
        private readonly AwakeRig _rig;
        private readonly LookTools _tools;
        private readonly List<string> _heard = [];
        private (string Reading, string Said, Finding? Finding) _next;

        /// <summary>One that is woken by this rig.</summary>
        public Watchman(AwakeRig rig)
        {
            _rig = rig;
            Reader = new PretendModel(_ => LookRig.Reply(_next.Reading));
            var camera = new StagedCamera(rig.Clock);
            _tools = new LookTools(rig.Turn, new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, rig.Clock),
                new PictureReader(Reader, ReadingLimits.Default, TimeProvider.System), EventPhotoLimits.Default,
                rig.People);
            rig.Model = (_, stop) => TakeTurnAsync(stop);
        }

        /// <summary>The model that reads the photos.</summary>
        public PretendModel Reader { get; }

        /// <summary>What it was told of each photo.</summary>
        public IReadOnlyList<string> Heard => _heard;

        /// <summary>From now on the reader answers this, and it says this; no finding leaves its turn open.</summary>
        public void Expect(string reading, string said, Finding? finding = Finding.SomethingNew) =>
            _next = (reading, said, finding);

        /// <summary>One turn.</summary>
        private async Task TakeTurnAsync(CancellationToken stop)
        {
            _heard.Add(await _tools.LookNow(cancellationToken: stop));
            if (_next.Finding is { } finding) _rig.Turn.TryConclude(finding, _next.Said, stop);
        }
    }
}

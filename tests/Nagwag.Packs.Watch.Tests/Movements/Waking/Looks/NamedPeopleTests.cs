using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.People;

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

    /// <summary>The man in the coat as a reader that wavers may give him.</summary>
    private const string AShirt =
        """{"clothing":"shirt","colour":"grey","hat":"cannot_tell","shoes":"boots","carries":"nothing"}""";

    /// <summary>A poor picture of him, which shows one thing.</summary>
    private const string OnlyACoat =
        """{"clothing":"coat","colour":"cannot_tell","hat":"cannot_tell","shoes":"cannot_tell","carries":"nothing"}""";

    /// <summary>Somebody in a coat too, who looks otherwise in all else.</summary>
    private const string ARedCoat =
        """{"clothing":"coat","colour":"red","hat":"beanie","shoes":"sandals","carries":"nothing"}""";

    /// <summary>The man in the coat, whom the reader takes for man 1.</summary>
    private const string CoatLikeMan1 = $$"""{"word":"man","looks":{{ACoat}},"match":"on_the_list","like":1}""";

    /// <summary>The same, read as in a shirt.</summary>
    private const string ShirtLikeMan1 = $$"""{"word":"man","looks":{{AShirt}},"match":"on_the_list","like":1}""";

    /// <summary>A woman whom the reader clearly finds nowhere on its list.</summary>
    private const string AnotherWoman =
        $$"""{"word":"woman","looks":{{ADress}},"match":"somebody_else","like":null}""";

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
        watchman.Expect(Read(CoatLikeMan1), "Looks like man 1 again; he's at the door now.");
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);
        watchman.Expect(Read(AnotherWoman), "Woman 2 is at the gate.");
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
        watchman.Expect(Read(CoatLikeMan1), "Looks like man 1 again.");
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
        var match = isKept ? "\"on_the_list\",\"like\":1" : "\"somebody_else\",\"like\":null";
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}},"match":{{match}}}"""), "",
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
        watchman.Expect(Read(CoatLikeMan1), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        var toldOfHimAgain = rig.Told.Count;
        watchman.Expect(Read($"{CoatLikeMan1},{CoatLikeMan1}"), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 5);
        await rig.UntilToldAsync(2);

        Assert.That((toldOfHimAgain, rig.Told[1].Sees), Is.EqualTo((1, (PeopleSeen?)PeopleSeen.MoreThanOne)));
        Assert.That(rig.Told[1].Names!.Select(name => name.TellName()), Is.EqualTo(new[] { "man 1", "man 2" }));
    }

    /// <summary>
    /// Whoever may only look like man 1 may as well be another man. Finding nothing new, or never ending the turn,
    /// keeps nothing quiet then, in one visit and with no more people than before: the program says so, with the photo.
    /// </summary>
    [TestCase("person", ACoat, "Man 1 stands at the gate.", Finding.NothingNew)]
    [TestCase("man", AShirt, "Man 1 stands at the gate.", Finding.NothingNew)]
    [TestCase("man", AShirt, "A man stands at the gate.", Finding.NothingNew)]
    [TestCase("man", AShirt, "Man 1 stands at the gate.", null)]
    public async Task AnUnsureNumber_IsNeverSilent(string word, string looks, string first, Finding? finding)
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), first);
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read($$"""{"word":"{{word}}","looks":{{looks}},"match":"on_the_list","like":1}"""), "",
            finding);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        var told = rig.Told[1];
        var name = told.Names!.Single();
        Assert.That((told.Said, told.HasPhoto, told.Sees, rig.Shown.Count),
            Is.EqualTo(((string?)null, true, (PeopleSeen?)PeopleSeen.One, 0)));
        Assert.That((name.TellName(), name.IsUnsure, name.TellLabel()), Is.EqualTo(("man 1", true, "man 1?")));
        Assert.That(watchman.Heard[1], Does.Contain("may be man 1, or somebody else who looks like him, clothing"));
    }

    /// <summary>
    /// With a count that can't tell, or no photo to open, the unsure number is told all the same, ended turn or not,
    /// and the sensors' line is shown as it would have been.
    /// </summary>
    [TestCase("cannot_tell", Finding.NothingNew, null, true)]
    [TestCase("cannot_tell", null, null, true)]
    [TestCase("one", Finding.NothingNew, "No photo opens on this computer.", false)]
    public async Task AnUnsureNumber_IsToldBesideTheSensorsLine(string count, Finding? finding, string? whyNot,
        bool hasPhoto)
    {
        await using var rig = new AwakeRig();
        rig.Screen.Reason = whyNot;
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        var shown = rig.Shown.Count;
        watchman.Expect(Read(ShirtLikeMan1, count), "", finding);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        var told = rig.Told[1];
        Assert.That(told.Why, Is.Null);
        Assert.That((told.HasPhoto, told.TellsNames, told.Names!.Single().IsUnsure, rig.Shown.Count - shown),
            Is.EqualTo((hasPhoto, true, true, 1)));
    }

    /// <summary>
    /// Of two men who were told of, one is surely like before and one only may be. Both are told of again, each as
    /// what he is, and neither gets the other's number.
    /// </summary>
    [Test]
    public async Task OfTwo_OneUnsureIsEnoughToTellOfBoth()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        const string before = $$"""{"word":"man","looks":{{ACoat}}},{"word":"man","looks":{{ADress}}}""";
        watchman.Expect(Read(before, "more_than_one"), "Man 1 and man 2 wait.");
        rig.Move();
        await rig.UntilToldAsync(1);
        const string other = $$"""{"word":"man","looks":{{ADress}},"match":"on_the_list","like":2}""";
        watchman.Expect(Read($"{ShirtLikeMan1},{other}", "more_than_one"), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        Assert.That(rig.Told[1].Names!.Select(name => (name.TellName(), name.IsUnsure)),
            Is.EqualTo(new[] { ("man 1", true), ("man 2", false) }));
    }

    /// <summary>Words that name him as if it is surely man 1 get the doubt after them.</summary>
    [Test]
    public async Task AnUnsureNumberInItsWords_IsSaidToLookLikeThem()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "A man stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read(ShirtLikeMan1), "Man 1 tries the door.");
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);
        rig.MoveAfter(minutes: 5);
        await rig.UntilWokenAsync(3);

        var before = rig.Calls[2].Before!;
        Assert.That(rig.Told[1].Doubts!.OnlyLooksLike.Select(name => name.TellName()), Is.EqualTo(new[] { "man 1" }));
        Assert.That((before.Said, before.Doubts), Is.EqualTo(("Man 1 tries the door.", rig.Told[1].Doubts)),
            "its note keeps the doubt");
    }

    /// <summary>
    /// Words that leave out somebody unsure don't leave the person without him: the program is given him to say it of.
    /// </summary>
    [TestCase("Woman 2 is at the door.", Finding.SomethingNew, "man 1")]
    [TestCase("I can't make out what they do.", Finding.CannotTell, "man 1")]
    [TestCase("Woman 2 waits with somebody who looks like man 1.", Finding.SomethingNew, "")]
    [TestCase("Man 1 and woman 2 wait.", Finding.SomethingNew, "")]
    public async Task AnUnsureNumberLeftOut_IsAddedByTheProgram(string said, Finding finding, string added)
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{ACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read($"{AnotherWoman},{ShirtLikeMan1}", "more_than_one"), said, finding);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        var also = rig.Told[1].Doubts?.AlsoSees.Select(person => person.TellName()) ?? [];
        Assert.That((rig.Told[1].Said, string.Join(", ", also)), Is.EqualTo((said, added)));
    }

    /// <summary>
    /// The first picture showed little of him, so every later one is unsure. Once the person was told so, he is as
    /// quiet as a sure one while he looks the same, whoever told it, and is told of again when that changes.
    /// </summary>
    [TestCase("", Finding.NothingNew)]
    [TestCase("Man 1 tries the door.", Finding.SomethingNew)]
    [TestCase("Somebody tries the door.", Finding.SomethingNew)]
    public async Task AnUnsureNumber_IsToldOnceWhileItLooksTheSame(string said, Finding finding)
    {
        await using var rig = new AwakeRig();
        var watchman = await TellOfACoatAsync(rig);
        watchman.Expect(Read(CoatLikeMan1), said, finding);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);
        watchman.Expect(Read(CoatLikeMan1), "", Finding.NothingNew);
        for (int turn = 3; turn <= 7; turn++)
        {
            rig.MoveAfter(minutes: 6);
            await rig.UntilWokenAsync(turn);
        }

        var whileTheSame = rig.Told.Count;
        watchman.Expect(Read($$"""{"word":"man","looks":{{ARedCoat}},"match":"on_the_list","like":1}"""), "",
            Finding.NothingNew);
        rig.MoveAfter(minutes: 6);
        await rig.UntilToldAsync(3);

        Assert.That((whileTheSame, rig.Told[2].Names!.Single().IsUnsure), Is.EqualTo((2, true)));
        Assert.That(watchman.Heard[2], Does.Contain("man 1, who looks like man 1 of before"));
    }

    /// <summary>What quiet kept back was told to nobody, so it is still told afterwards.</summary>
    [Test]
    public async Task AnUnsureNumberInQuiet_IsStillToldLater()
    {
        await using var rig = new AwakeRig();
        var watchman = await TellOfACoatAsync(rig);
        watchman.BeforeItsEnd = () => rig.Watch.SetQuiet(true);
        watchman.Expect(Read(CoatLikeMan1), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        watchman.BeforeItsEnd = () => { };
        rig.Watch.SetQuiet(false);
        rig.MoveAfter(minutes: 5);
        await rig.UntilWokenAsync(3);

        Assert.That(rig.Told.Skip(1).Select(news => news.Names!.Single().IsUnsure), Is.EqualTo(new[] { true }));
    }

    /// <summary>A watchman whose first turn told of man 1, of whom the picture showed a coat alone.</summary>
    private static async Task<Watchman> TellOfACoatAsync(AwakeRig rig)
    {
        var watchman = new Watchman(rig);
        watchman.Expect(Read($$"""{"word":"man","looks":{{OnlyACoat}}}"""), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        return watchman;
    }

    /// <summary>The watchman hears the doubt as him, her or them, by what the one of before was called.</summary>
    [TestCase(PersonWord.Man, "man 1, or somebody else who looks like him")]
    [TestCase(PersonWord.Woman, "woman 1, or somebody else who looks like her")]
    [TestCase(PersonWord.Child, "child 1, or somebody else who looks like them")]
    [TestCase(PersonWord.Person, "person 1, or somebody else who looks like them")]
    public void TheWatchman_HearsTheDoubt(PersonWord word, string mayBe)
    {
        var person = new SeenPerson(1, word, Descriptions.Unknown, IsAgain: true, IsUnsure: true);

        var line = $"In this picture, from left to right: may be {mayBe}.";
        Assert.That(PeopleWords.Tell([person]), Is.EqualTo(new[] { line }));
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
        var before = $"{new string('n', 74)} ";
        watchman.Expect(Read(twelve), $"{before}man 12 waits.");
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].Said, Is.EqualTo($"{before}man..."));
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
        watchman.Expect(Read(AnotherWoman), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 12);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.EqualTo((string[])
        [
            "In the photo of 2027-01-10T18:00:00.000Z, number 1: new, nobody to be.",
            "The AI was woken for the movement of 2027-01-10T18:00:00.000Z: it told the person.",
            "In the photo of 2027-01-10T18:12:00.000Z, number 2: new, nobody to be.",
            "The AI was woken for the movement of 2027-01-10T18:12:00.000Z: nothing new, so the program told of the " +
            "people in the photo."
        ]));
    }

    /// <summary>A reading of one line, with this count of its own and these on its list.</summary>
    private static string Read(string persons, string count = "one") =>
        $$"""
          {"seen":[{"what":"Somebody whose shirt says '{{OnAShirt}}'.","pictures":[1]}],"cannot_tell":[],
          "people":"{{count}}","writing_to_you":false,"persons":[{{persons}}]}
          """;
}

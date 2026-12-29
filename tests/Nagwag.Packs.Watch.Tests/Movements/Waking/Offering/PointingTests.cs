using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// The watchman points at things on the photo by their letters, from the reading to the photo the person opens.
/// </summary>
public sealed class PointingTests
{
    private const string Looks =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}""";

    private const string Picture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg";

    /// <summary>
    /// The watchman hears of each thing with its letter, inside the frame of the reader's words. What it tells of is
    /// marked, what it doesn't isn't, and everybody is.
    /// </summary>
    [Test]
    public async Task AThingItTellsOf_IsMarked_AndEverybodyIs()
    {
        await using var rig = new AwakeRig();
        rig.Screen.TakesMarks = true;
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), "Man 1 is at the door. Something lies by the gate (B).");
        rig.Move();
        await rig.UntilToldAsync(1);

        var heard = watchman.Heard.Single();
        var frameEnds = heard.LastIndexOf("</", StringComparison.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(heard, Does.Contain("A: white van, its lights are on\nB: small dark shape, it is new"));
            Assert.That(heard.IndexOf("B: small", StringComparison.Ordinal), Is.LessThan(frameEnds), "in the frame");
            Assert.That(rig.Told[0].Said, Is.EqualTo("Man 1 is at the door. Something lies by the gate (B)."));
            Assert.That(Labels(rig), Is.EqualTo("man 1,B"));
        });
    }

    /// <summary>
    /// A letter that no thing there has is taken out, and the note of what was told has none at all: the next photo has
    /// letters of its own.
    /// </summary>
    [Test]
    public async Task AWrongLetter_IsTakenOut_AndNotesHaveNone()
    {
        await using var rig = new AwakeRig();
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), "A van (A) and a dog (D) are new.");
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        Assert.That((rig.Told[0].Said, rig.Calls[1].Before!.Said),
            Is.EqualTo(("A van (A) and a dog are new.", "A van and a dog are new.")));
    }

    /// <summary>
    /// The watchman hears what the letters are for only when there are some, and after the reader's own words end.
    /// </summary>
    [TestCase(Things, true)]
    [TestCase("[]", false)]
    public async Task TheLetters_AreExplained_OnlyWhenThereAreSome(string marks, bool isExplained)
    {
        await using var rig = new AwakeRig();
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan, marks), "Man 1 is at the door.");
        rig.Move();
        await rig.UntilToldAsync(1);

        var heard = watchman.Heard.Single();
        var ours = heard[heard.LastIndexOf("</", StringComparison.Ordinal)..];
        Assert.That(ours.Contains("Use only a letter you were given.", StringComparison.Ordinal),
            Is.EqualTo(isExplained));
    }

    /// <summary>
    /// On a photo without any letter, a capital in brackets is a word of the watchman's: it stays, in the note and
    /// with no photo to open too. It doesn't matter whether the reader was asked for places.
    /// </summary>
    [Test]
    public async Task WithNoLetters_TheWordsStayWhole([Values] bool givesPlaces, [Values] bool opens)
    {
        const string said = "Man 1 stands at door (D).";
        const string edges = ",\"left\":125,\"top\":200,\"right\":375,\"bottom\":600";
        await using var rig = new AwakeRig();
        if (!opens) rig.Screen.Reason = "No photo opens here.";
        var watchman = givesPlaces ? MakeWatchman(rig) : new Watchman(rig);
        var reading = Read("one", givesPlaces ? AMan : AMan.Replace(edges, ""), "[]");
        watchman.Expect(givesPlaces ? reading : reading.Replace(",\"marks\":[]", ""), said);
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        Assert.That((rig.Told[0].Said, rig.Calls[1].Before!.Said), Is.EqualTo((said, said)));
    }

    /// <summary>Two people were listed and one has a place: the photo opens, and it says that not all have a box.
    /// </summary>
    [Test]
    public async Task TwoPeopleAndOneBox_IsSaid()
    {
        await using var rig = new AwakeRig();
        rig.Screen.TakesMarks = true;
        var watchman = MakeWatchman(rig);
        var other = $$"""{"word":"man","looks":{{Looks}},"left":null,"top":null,"right":null,"bottom":null}""";
        watchman.Expect(Read("more_than_one", $"{AMan},{other}"), "Two men are at the door.");
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((await rig.Offered.TryShowLastAsync(CancellationToken.None)).How,
            Is.EqualTo(ShownPhoto.WithSomethingUnmarked));
    }

    /// <summary>With no photo to open, a letter points nowhere, so the person reads none.</summary>
    [Test]
    public async Task WithNoPhotoToOpen_NoLetterIsSaid()
    {
        await using var rig = new AwakeRig();
        rig.Screen.Reason = "No photo opens here.";
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), "Something lies by the gate (B).");
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].Said, Is.EqualTo("Something lies by the gate."));
    }

    /// <summary>A pointer that the longest answer cuts in two goes whole.</summary>
    [Test]
    public async Task APointerCutInTwo_IsTakenOut()
    {
        const string said = "Something lies by the gate";
        await using var rig = new AwakeRig(WakeLimits.Default with { AnswerLetters = said.Length + 3 });
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), $"{said} (B) and it moves.");
        rig.Move();
        await rig.UntilToldAsync(1);

        // Nothing of the sentence was whole, so it ends at its last whole word and says that it goes on.
        Assert.That(rig.Told[0].Said, Is.EqualTo($"{said}..."));
    }

    /// <summary>When the program itself tells of people, only people are marked.</summary>
    [Test]
    public async Task WhenTheProgramTells_OnlyPeopleAreMarked()
    {
        await using var rig = new AwakeRig();
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), "", Finding.NothingNew);
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told[0].Said, Labels(rig)), Is.EqualTo(((string?)null, "man 1")));
    }

    /// <summary>
    /// Whatever is wrong with places, telling is as it was without them: the same words, the same offer, the same
    /// number of looks.
    /// </summary>
    [TestCase("null", "null")]
    [TestCase("9000", "\"no\"")]
    public async Task WrongPlaces_NeverCostTheTelling(string left, string marks)
    {
        await using var rig = new AwakeRig();
        var watchman = MakeWatchman(rig);
        var man = $$"""{"word":"man","looks":{{Looks}},"left":{{left}},"top":1,"right":2,"bottom":3}""";
        watchman.Expect(Read("one", man, marks), "Man 1 is at the door.");
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told[0].Said, rig.Told[0].HasPhoto, watchman.Reader.Asks.Count, Labels(rig)),
            Is.EqualTo(("Man 1 is at the door.", true, 1, "")));
        Assert.That((await rig.Offered.TryShowLastAsync(CancellationToken.None)).How,
            Is.EqualTo(ShownPhoto.WithNobodyMarked));
    }

    /// <summary>
    /// The copy with the marks is for the person's eyes alone. Every request to a model, one after the copy was opened
    /// too, holds the photo as it was taken, and neither the log nor the notes say what the marks show.
    /// </summary>
    [Test]
    public async Task NoModel_EverGetsTheMarkedCopy()
    {
        await using var rig = new AwakeRig();
        rig.Screen.TakesMarks = true;
        var watchman = MakeWatchman(rig);
        watchman.Expect(Read("one", AMan), "Something lies by the gate (B).");
        rig.Move();
        await rig.UntilToldAsync(1);
        await rig.Offered.TryShowLastAsync(CancellationToken.None);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);
        await rig.UntilWokenAsync(2);

        var taken = File.ReadAllBytes(RepositoryFolder.PathOf(Picture));
        var sent = watchman.Reader.Asks.SelectMany(ask => ask.Messages).SelectMany(message => message.Contents)
            .OfType<DataContent>().Select(picture => picture.Data.ToArray()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Screen.Marked, Has.Count.EqualTo(1), "a marked copy was opened");
            Assert.That(sent, Has.Count.EqualTo(2));
            Assert.That(sent, Is.All.EqualTo(taken));
            Assert.That(watchman.Reader.Asks[1].Words(), Does.Not.Contain("its lights are on"));
            Assert.That(string.Join("\n", rig.Log.Lines), Does.Not.Contain("shape").And.Not.Contain("van"));
        });
    }

    /// <summary>The man in the left half.</summary>
    private const string AMan =
        $$"""{"word":"man","looks":{{Looks}},"left":125,"top":200,"right":375,"bottom":600}""";

    /// <summary>A van and something small, each in its place.</summary>
    private const string Things =
        """
        [{"kind":"vehicle","name":"white van","why":"its lights are on","left":500,"top":100,"right":700,"bottom":300},
        {"kind":"thing","name":"small dark shape","why":"it is new","left":500,"top":400,"right":600,"bottom":500}]
        """;

    /// <summary>What the reader answers.</summary>
    private static string Read(string people, string person, string marks = Things) =>
        $$"""
        {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"{{people}}","writing_to_you":false,
        "persons":[{{person}}],"marks":{{marks}}}
        """;

    /// <summary>The labels on the photo that was offered last.</summary>
    private static string Labels(AwakeRig rig) =>
        string.Join(",", rig.Offered.LastOffer?.Marks?.All.Select(mark => mark.Label) ?? ["none"]);

    /// <summary>A watchman whose reader gives places, on a real picture.</summary>
    private static Watchman MakeWatchman(AwakeRig rig)
    {
        var watchman = new Watchman(rig, new SeenLimits(2576, 4784));
        watchman.Camera.Still = File.ReadAllBytes(RepositoryFolder.PathOf(Picture));
        return watchman;
    }
}

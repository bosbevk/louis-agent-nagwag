using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

/// <summary>
/// What the list of people does beside the reader's own count: it can have more people told of, and never keeps
/// anything from the person. And what the person reads of somebody who only looks like one of before.
/// </summary>
public sealed class ListedPeopleTests
{
    private const string ACoat =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}""";

    private const string AMan = $$"""{"word":"man","looks":{{ACoat}}}""";
    private const string LikeMan1 = $$"""{"word":"man","looks":{{ACoat}},"match":"on_the_list","like":1}""";

    private const string LikeNobody =
        $$"""{"word":"man","looks":{{ACoat}},"match":"somebody_else","like":null}""";

    /// <summary>
    /// The person was told of man 1, and the next photo's reader counts nobody for sure. Whatever it lists, the line of
    /// the sensors is shown and the next movement is looked at at once.
    /// </summary>
    [TestCase("cannot_tell", "")]
    [TestCase("cannot_tell", LikeMan1)]
    [TestCase("none", "")]
    [TestCase("none", LikeMan1)]
    public async Task WithNobodyCounted_TheListKeepsNothingBack(string people, string listed)
    {
        await using var rig = new AwakeRig();
        var watchman = await TellOfMan1Async(rig);
        watchman.Expect(Read(people, listed), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        rig.MoveAfterSeconds(20);
        await rig.UntilWokenAsync(3);

        Assert.That(rig.Shown, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// A turn that never ended, whose photo has nobody for sure and lists only whom the person was told of, has nothing
    /// new. They hear of no failure, and the sensors' line stays.
    /// </summary>
    [Test]
    public async Task ATurnWithNoEnd_AndNobodyCounted_HasNothingNew()
    {
        await using var rig = new AwakeRig();
        var watchman = await TellOfMan1Async(rig);
        watchman.Expect(Read("cannot_tell", LikeMan1), "", null);
        rig.MoveAfter(minutes: 2);
        await rig.UntilAsync(() => rig.Shown.Count > 0, "The sensors' line");
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("never ended its turn")), "The end");

        Assert.That((rig.Told.Count, rig.Shown.Count), Is.EqualTo((1, 1)));
    }

    /// <summary>Somebody the list alone has is told of, and the sensors' line stays beside that.</summary>
    [Test]
    public async Task SomebodyOnTheListAlone_IsToldOfBesides([Values("none", "cannot_tell")] string people,
        [Values(Finding.NothingNew, null)] Finding? finding)
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read(people, AMan), "", finding);
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told[0].Sees, rig.Told[0].HasPhoto, rig.Shown.Count),
            Is.EqualTo(((PeopleSeen?)PeopleSeen.One, true, 1)));
    }

    /// <summary>One man whom the list has twice was told of as one. When a second comes, the person hears it.</summary>
    [Test]
    public async Task OneManListedTwice_NeverHidesTheSecondWhoComes()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        watchman.Expect(Read("one", $"{AMan},{AMan}"), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        watchman.Expect(Read("more_than_one", $"{LikeNobody},{LikeNobody}"), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Told.Select(news => news.Sees), Is.EqualTo(new PeopleSeen?[] { null, PeopleSeen.MoreThanOne }));
    }

    /// <summary>
    /// The AI names somebody who only looks like man 1. Its words stay first and as they are, and the program is given
    /// him to say it of, unless they say it themselves.
    /// </summary>
    [TestCase("Man 1 tries the door. Get up and look now.", "man 1")]
    [TestCase("MAN 1 is back, and man 1 waits.", "man 1")]
    [TestCase("Looks like man 1 again; he's at the door.", "")]
    [TestCase("At the door somebody looks like Man 1.", "")]
    [TestCase("Somebody is at the door.", "")]
    [TestCase("Man 12 is at the door.", "")]
    public async Task SomebodyOfBefore_IsOnlySaidToLookLikeThem(string said, string like)
    {
        await using var rig = new AwakeRig();
        var watchman = await TellOfMan1Async(rig);
        watchman.Expect(Read("one", LikeMan1), said);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        var names = rig.Told[1].Doubts?.OnlyLooksLike.Select(person => person.TellName()) ?? [];
        Assert.That(string.Join(", ", names), Is.EqualTo(like));
        Assert.That(rig.Told[1].Said, Is.EqualTo(said.Replace("Man 12", "Man")));
    }

    /// <summary>
    /// However many there are, three at most are said so of by name, or the line is too long to read. That there are
    /// others is said too, so nobody unsure sounds sure.
    /// </summary>
    [Test]
    public async Task OfACrowd_ThreeAtMost()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        const string all = "Man 1, man 2, man 3 and man 4 wait.";
        watchman.Expect(Read("more_than_one", $"{AMan},{AMan},{AMan},{AMan}"), all);
        rig.Move();
        await rig.UntilToldAsync(1);
        var again = string.Join(',', Enumerable.Range(1, 4).Select(number => LikeMan1.Replace("1}", $"{number}}}")));
        watchman.Expect(Read("more_than_one", again), all);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        var doubts = rig.Told[1].Doubts!;
        Assert.That((rig.Told[0].Doubts, doubts.OnlyLooksLike.Count, doubts.AlsoSees.Count, doubts.HasOthers),
            Is.EqualTo(((object?)null, 3, 0, true)));
    }

    /// <summary>With just three there are no others to speak of.</summary>
    [Test]
    public async Task OfThree_ThereAreNoOthers()
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig);
        const string all = "Man 1, man 2 and man 3 wait.";
        watchman.Expect(Read("more_than_one", $"{AMan},{AMan},{AMan}"), all);
        rig.Move();
        await rig.UntilToldAsync(1);
        var again = string.Join(',', Enumerable.Range(1, 3).Select(number => LikeMan1.Replace("1}", $"{number}}}")));
        watchman.Expect(Read("more_than_one", again), all);
        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        var doubts = rig.Told[1].Doubts!;
        Assert.That((doubts.OnlyLooksLike.Count, doubts.HasOthers), Is.EqualTo((3, false)));
    }

    /// <summary>
    /// A number was given in a turn the person asked quiet in, or in one whose sentence didn't have it. The first time
    /// they do read it he is man 1, and only after that somebody who looks like him.
    /// </summary>
    [Test]
    public async Task ANumberNobodyReadYet_IsNotSaidToBeOfBefore([Values] bool inQuiet)
    {
        await using var rig = new AwakeRig();
        var watchman = new Watchman(rig) { BeforeItsEnd = () => rig.Watch.SetQuiet(inQuiet) };
        watchman.Expect(Read("one", AMan), "Somebody stands at the gate.");
        rig.Move();
        await rig.UntilWokenAsync(1);
        watchman.BeforeItsEnd = () => { };
        rig.Watch.SetQuiet(false);
        watchman.Expect(Read("one", LikeMan1), "", Finding.NothingNew);
        rig.MoveAfter(minutes: 12);
        await rig.UntilWokenAsync(2);
        rig.MoveAfter(minutes: 12);
        await rig.UntilWokenAsync(3);

        var names = rig.Told.Where(news => news.Names is not null).Select(news => news.Names!.Single());
        Assert.That(names.Select(person => (person.TellName(), person.IsAgain)),
            Is.EqualTo(new[] { ("man 1", false), ("man 1", true) }));
    }

    /// <summary>A watchman whose first turn told the person of man 1.</summary>
    private static async Task<Watchman> TellOfMan1Async(AwakeRig rig)
    {
        var watchman = new Watchman(rig);
        watchman.Expect(Read("one", AMan), "Man 1 stands at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        return watchman;
    }

    /// <summary>A reading of one line, with this count and these on its list.</summary>
    private static string Read(string people, string persons) =>
        $$"""
          {"seen":[{"what":"Somebody at the gate.","pictures":[1]}],"cannot_tell":[],
          "people":"{{people}}","writing_to_you":false,"persons":[{{persons}}]}
          """;
}

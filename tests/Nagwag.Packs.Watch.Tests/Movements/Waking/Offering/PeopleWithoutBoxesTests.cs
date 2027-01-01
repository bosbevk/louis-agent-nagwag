using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// A reader counts people, or speaks of them, and doesn't list all of them or says no place. The photo then opens with
/// fewer boxes than the person was told of, which they read, and the log says what was missing.
/// </summary>
public sealed class PeopleWithoutBoxesTests
{
    private const string Looks =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}""";

    private const string Placed =
        $$"""{"word":"man","looks":{{Looks}},"left":125,"top":200,"right":375,"bottom":600}""";

    private const string NotPlaced =
        $$"""{"word":"man","looks":{{Looks}},"left":null,"top":null,"right":null,"bottom":null}""";

    /// <summary>
    /// Each way a reading can fall short, with how the photo opens, how many boxes it has, how many people have a
    /// number and what the log says of it.
    /// </summary>
    [TestCase("more_than_one", "", ShownPhoto.WithNobodyMarked, 0, 0, "counted: more_than_one, listed: 0, boxed: 0")]
    [TestCase("one", "", ShownPhoto.WithNobodyMarked, 0, 0, "counted: one, listed: 0, boxed: 0")]
    [TestCase("none", "", ShownPhoto.WithNoBox, 0, 0, "counted: none, listed: 0, boxed: 0")]
    [TestCase("cannot_tell", "", ShownPhoto.WithNoBox, 0, 0, "counted: cannot_tell, listed: 0, boxed: 0")]
    [TestCase("more_than_one", Placed, ShownPhoto.WithSomethingUnmarked, 1, 1,
        "counted: more_than_one, listed: 1, boxed: 1")]
    [TestCase("one", NotPlaced, ShownPhoto.WithNobodyMarked, 0, 1, "counted: one, listed: 1, boxed: 0")]
    [TestCase("one", Placed, ShownPhoto.Shown, 1, 1, null)]
    public async Task WhoeverHasNoBox_IsSaid_AndLogged(string people, string listed, ShownPhoto how, int boxes,
        int numbers, string? logged)
    {
        await using var rig = new AwakeRig();
        rig.Screen.TakesMarks = true;
        var watchman = Watch(rig);
        watchman.Expect(Read(people, listed), "A man and a woman stand at the gate.");
        rig.Move();
        await rig.UntilToldAsync(1);
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("was woken for")), "The end");

        var shown = await rig.Offered.TryShowLastAsync(CancellationToken.None);

        var lines = rig.Log.Lines.Select(line => line.Text).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(shown.How, Is.EqualTo(how));
            Assert.That(rig.Offered.LastOffer!.Marks!.People, Is.EqualTo(boxes));
            Assert.That(rig.People.List(), Has.Count.EqualTo(numbers));
            Assert.That(lines.Where(line => line.Contains("counted:")),
                logged is null ? Is.Empty : Has.One.Contains(logged));
        });
    }

    /// <summary>
    /// Two people are counted and none is listed, so nobody has a number. They are somebody all the same: the person is
    /// told of more than one, the next look comes, and the line that he is still looking says so too.
    /// </summary>
    [Test]
    public async Task CountedAndNotListed_TheyAreStillSomebody()
    {
        var between = TimeSpan.FromSeconds(14);
        await using var rig = new AwakeRig(WakeLimits.Default with
        {
            NextLookAfter = between,
            StillLookingEvery = TimeSpan.FromSeconds(10)
        });
        var watchman = Watch(rig);
        watchman.Expect(Read("more_than_one", ""), "", Finding.NothingNew);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilToldAsync(1);
        await rig.UntilLookIsSetAsync(14);
        rig.Clock.Advance(between);
        await rig.UntilAsync(() => rig.Signs.Count > 0, "That he is still looking");

        var sign = rig.Signs.Single();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Told.Select(news => (news.Sees, news.HasPhoto)),
                Is.EqualTo(new[] { ((PeopleSeen?)PeopleSeen.MoreThanOne, true) }), "told of once");
            Assert.That(rig.Calls, Has.Count.EqualTo(2), "the next look came by itself");
            Assert.That((sign.Kind, sign.People, sign.Who.Count),
                Is.EqualTo((SignKind.StillLooking, PeopleSeen.MoreThanOne, 0)));
            Assert.That(rig.People.List(), Is.Empty);
        });
    }

    /// <summary>A watchman whose reader gives places, before a camera with a real picture.</summary>
    private static Watchman Watch(AwakeRig rig)
    {
        var watchman = new Watchman(rig, new SeenLimits(2576, 4784));
        watchman.Camera.Still = File.ReadAllBytes(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        return watchman;
    }

    /// <summary>A reading whose line speaks of two people, with this count and these on its list.</summary>
    private static string Read(string people, string persons) =>
        $$"""
          {"seen":[{"what":"A man and a woman at the gate.","pictures":[1]}],"cannot_tell":[],"people":"{{people}}",
          "writing_to_you":false,"persons":[{{persons}}],"marks":[]}
          """;
}

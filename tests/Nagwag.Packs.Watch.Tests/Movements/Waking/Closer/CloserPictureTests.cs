using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Closer;

/// <summary>
/// A closer look: which part of the turn's photo is cut for the place that was named, what the other model gets of it,
/// and what the AI reads back.
/// </summary>
public sealed class CloserPictureTests
{
    private const string PartNote = "This picture shows one part of what the camera sees.";
    private const string LightenedNote = "Our program made this picture's dark parts lighter";
    private const string Lightened = "Its dark parts were made lighter, so don't go by its colours.";

    /// <summary>
    /// The cut of a real night photo reaches the reader as a picture of its own: as large as the place and its room,
    /// told as a part, with no word of a strip, and never the whole photo.
    /// </summary>
    [Test]
    public async Task ACutOfANightPhoto_ReachesTheReader()
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        using var rig = new LookRig(looks: 4, MarkedTurn.Places);
        rig.Camera.Still = night;
        rig.Say("""
            {"seen":[{"what":"A man.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false,
            "persons":[{"word":"man","looks":{"clothing":"coat","colour":"black","hat":"none","shoes":"cannot_tell",
            "carries":"nothing"},"left":320,"top":240,"right":640,"bottom":720}],"marks":[]}
            """);
        rig.Say(LookRig.Answer);
        await rig.LookAsync();
        await rig.CloserAsync("man 1");

        var order = new CutOrder(new PictureBox(160, 0, 800, 960), OpeningLimits.MaxLongSide,
            new PictureBox(320, 240, 640, 720));
        var expected = PictureCutter.Cut(night, 0, order);
        Assert.That(rig.Model.Asks, Has.Count.EqualTo(2));
        var sent = SentPicture(rig.Model.Asks[1]);
        var words = rig.Model.Asks[1].Words();
        Assert.Multiple(() =>
        {
            Assert.That(sent, Is.EqualTo(expected.Jpeg));
            Assert.That(sent, Is.Not.EqualTo(night));
            Assert.That(PictureSize.TryRead(sent), Is.EqualTo(new PictureSize(640, 960)));
            Assert.That(words, Does.Contain(PartNote).And.Not.Contain("the lowest"));
            Assert.That(words.Contains(LightenedNote, StringComparison.Ordinal), Is.EqualTo(expected.Brighter));
        });
    }

    /// <summary>
    /// The box and the cutter count a strip alike: 72 rows of one we believe lie under the photo, and none of one we
    /// don't.
    /// </summary>
    [TestCase(1368, 72, 1296, 72, TestName = "AStripWeBelieve_IsNoPartOfTheCut")]
    [TestCase(1296, 200, 1096, 0, TestName = "AStripWeDontBelieve_IsPartOfThePhoto")]
    public async Task TheStrip_IsCountedByTheBoxAndTheCutter(int height, int rows, int photoRows, int believed)
    {
        var cutter = new KeptCutter();
        using var rig = new LookRig(looks: 4, MarkedTurn.Places, cutter.Cut);
        rig.Camera.Still = ReadingTry.Sized(2304, height).ToArray();
        rig.Camera.Strip = new StripReply(StripOutcome.PutOn, rows, photoRows);
        rig.Say(MarkedTurn.Reading);
        rig.Say(LookRig.Answer);
        await rig.LookAsync();
        await rig.CloserAsync("man 1");

        var order = new CutOrder(new PictureBox(288, 0, 1440, 1296), OpeningLimits.MaxLongSide,
            new PictureBox(576, 324, 1152, 972));
        Assert.That(cutter.Orders, Is.EqualTo(new[] { (believed, order) }));
    }

    /// <summary>
    /// A label cuts its own place and no other, however it is typed. The other model reads nothing of the label.
    /// </summary>
    [TestCase("man 1", 288, 0, 1440, 1296)]
    [TestCase(" MAN 2 ", 1584, 162, 2160, 810)]
    [TestCase("A", 1008, 891, 1584, 1215)]
    public async Task ALabel_CutsItsOwnPlace(string label, int left, int top, int right, int bottom)
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 4, cutter);
        var named = rig.People.List().Count;
        rig.Say(LookRig.Answer);
        await rig.CloserAsync(label);

        Assert.That(cutter.Orders.Select(cut => cut.Order.Box),
            Is.EqualTo(new[] { new PictureBox(left, top, right, bottom) }));
        Assert.That(rig.Model.Asks, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(rig.Model.Asks[1].Words(), Does.Not.Contain("man 1").And.Not.Contain("man 2"));
            Assert.That((named, rig.People.List().Count), Is.EqualTo((2, 2)), "nobody got a number");
        });
    }

    /// <summary>
    /// The room is the AI's choice: with what is around the place, or hardly more than it. The light is measured on
    /// the place itself either way.
    /// </summary>
    [Test]
    public async Task AClosePlace_IsCutWithLittleRoom()
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 4, cutter);
        rig.Say(LookRig.Answer);
        await rig.CloserAsync("man 1", how: Closeness.Close);

        var order = new CutOrder(new PictureBox(518, 259, 1210, 1037), OpeningLimits.MaxLongSide,
            new PictureBox(576, 324, 1152, 972));
        Assert.That(cutter.Orders, Is.EqualTo(new[] { (0, order) }));
    }

    /// <summary>
    /// The AI reads which place it was, how sure the other model is and what it sees of people, with the answer in a
    /// frame.
    /// </summary>
    [Test]
    public async Task ACloserLook_IsToldInOurWords()
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 4, cutter);
        rig.Say(LookRig.Answer);
        var told = await rig.CloserAsync("man 1");

        Assert.Multiple(() =>
        {
            Assert.That(SentPicture(rig.Model.Asks[^1]), Is.EqualTo(KeptCutter.Cutting));
            Assert.That(told, Does.StartWith(
                "This is a closer look at man 1, cut from LookNow's picture. It shows the same moment and nothing " +
                "newer.\nAnother model answered your question from it, and it can be wrong. " +
                "It says it is fairly sure"));
            Assert.That(told, Does.Contain("\"looks like\". It can't tell whether anybody is in this place.\n"));
            Assert.That(told, Does.Contain("It shows only this one place. It takes nothing away from what you were"));
            Assert.That(told, Does.Contain("picture:\nsomebody who was seen there was there. Nothing in the answer"));
            Assert.That(told, Does.Match(
                "What it answers:\n<outside-text kind=\"tool-result\" name=\"LookCloser\"[^>]*>\n" +
                "It looks like a crowbar.\n</outside-text"));
            Assert.That(told, Does.EndWith("You can ask about this same picture again. Looks left: 2."));
        });
    }

    /// <summary>A cut our program made lighter is said so to both, and one it didn't to neither.</summary>
    [Test]
    public async Task ALightenedCut_IsSaidToBoth([Values] bool brighter)
    {
        var cutter = new KeptCutter { Brighter = brighter };
        using var rig = await MarkedTurn.LookedAsync(looks: 4, cutter);
        rig.Say(LookRig.Answer);
        var told = await rig.CloserAsync("man 1");

        Assert.That(rig.Model.Asks, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(told.Contains(Lightened, StringComparison.Ordinal), Is.EqualTo(brighter));
            Assert.That(rig.Model.Asks[1].Words().Contains(LightenedNote, StringComparison.Ordinal),
                Is.EqualTo(brighter));
            Assert.That(rig.Model.Asks[1].Words(), Does.Contain(PartNote));
        });
    }

    /// <summary>
    /// What a closer look sees of people can only add to what the program goes by, and the AI reads it in our words.
    /// </summary>
    [TestCase("one", "It sees one person here.", PeopleSeen.One)]
    [TestCase("more_than_one", "It sees more than one person here.", PeopleSeen.MoreThanOne)]
    [TestCase("cannot_tell", "It can't tell whether anybody is in this place.", PeopleSeen.None)]
    [TestCase("none", "It sees nobody in this one place, which doesn't prove that nobody is there.", PeopleSeen.None)]
    public async Task ACloserLooksPeople_OnlyEverAdd(string people, string said, PeopleSeen most)
    {
        var cutter = new KeptCutter();
        using var rig = new LookRig(looks: 4, MarkedTurn.Places, cutter.Cut);
        rig.Camera.Still = ReadingTry.Sized(2304, 1296).ToArray();
        rig.Say("""
            {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"none","writing_to_you":false,
            "persons":[],"marks":[{"kind":"thing","name":"shape","why":"it is new","left":1152,"top":972,
            "right":1440,"bottom":1134}]}
            """);
        rig.Say($$"""{"answer":"Somebody, maybe.","can_tell":true,"sure":"sure","people":"{{people}}"}""");
        await rig.LookAsync();
        var told = await rig.CloserAsync("A");

        var end = rig.Turn.End();
        Assert.Multiple(() =>
        {
            Assert.That(told, Does.Contain(said));
            Assert.That((end.Reading!.People, end.MostPeople), Is.EqualTo((PeopleSeen.None, most)));
        });
    }

    /// <summary>The bytes of the one picture in a request.</summary>
    private static byte[] SentPicture(KeptAsk ask) =>
        ask.Messages.SelectMany(message => message.Contents).OfType<DataContent>().Single().Data.ToArray();
}

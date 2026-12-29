using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// The first word offers a photo before anybody read where things are on it. The marks of the full reading land on that
/// same offer, and follow the photo when the person opened it already.
/// </summary>
public sealed class LateMarksTests
{
    private const string AFirstWord = """{"count":1,"who":"man","where":"left","sure":true}""";

    private const string AFirstBox = """
        {"count":1,"who":"man","where":"middle","sure":true,"boxes":[{"left":500,"top":200,"right":700,"bottom":600}]}
        """;

    private const string AMan =
        """
        {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false,
        "persons":[{"word":"man","looks":{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots",
        "carries":"nothing"},"left":125,"top":200,"right":375,"bottom":600}],"marks":[]}
        """;

    private const string NobodyPlaced =
        """
        {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false,
        "persons":[],"marks":[]}
        """;

    /// <summary>The marks were there before the yes, so the photo opens with them, and no line follows.</summary>
    [Test]
    public async Task MarksBeforeTheYes_OpenWithThePhoto()
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full);
        full.SetResult(await LookRig.Reply(AMan));
        await rig.UntilAsync(() => rig.Offered.LastOffer?.Marks is not null, "The marks");

        var shown = await rig.Offered.TryShowLastAsync(CancellationToken.None);

        Assert.That((shown.How, rig.Screen.Handed.Count, rig.Screen.Marked.Count, rig.Followed.Count),
            Is.EqualTo((ShownPhoto.Shown, 0, 1, 0)));
        Assert.That(rig.Offered.LastOffer!.Marks!.All.Single().Words, Is.EqualTo("black coat"));
    }

    /// <summary>
    /// How somebody holds themselves stands after what they wear, in a word of ours. What the photo needs no word for
    /// is left out, and an answer that is none of the form's choices costs itself alone.
    /// </summary>
    [TestCase("\"standing\"", "black coat, standing")]
    [TestCase("\"sitting\"", "black coat, sitting")]
    [TestCase("\"lying\"", "black coat, lying down")]
    [TestCase("\"bent_down\"", "black coat, bent down")]
    [TestCase("\"walking\"", "black coat, walking")]
    [TestCase("\"climbing\"", "black coat")]
    [TestCase("\"leaving\"", "black coat")]
    [TestCase("\"cannot_tell\"", "black coat")]
    [TestCase("\"a thief\"", "black coat")]
    [TestCase("7", "black coat")]
    public async Task APosture_StandsAfterTheClothing(string posture, string words)
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full);
        full.SetResult(await LookRig.Reply(AMan.Replace("\"left\"", $"\"posture\":{posture},\"left\"")));
        await rig.UntilAsync(() => rig.Offered.LastOffer?.Marks is not null, "The marks");

        Assert.That(rig.Offered.LastOffer!.Marks!.All.Select(mark => (mark.Title, mark.Words)),
            Is.EqualTo(new[] { ("man 1", words) }));
    }

    /// <summary>
    /// A first look that gives a box opens the photo with it at once, while the full reading still runs. That reading's
    /// marks then take its place, and one that places nobody takes nothing away.
    /// </summary>
    [TestCase(AMan, 125 / 1280.0)]
    [TestCase(NobodyPlaced, 0.5)]
    public async Task ABoxAtFirstSight_IsThereAtOnce_UntilTheFullMarksCome(string reading, double left)
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full, AFirstBox);

        await rig.Offered.TryShowLastAsync(CancellationToken.None);
        var (marked, label) = (rig.Screen.Marked.Count, rig.Offered.LastOffer!.Marks!.TellLabels());
        full.SetResult(await LookRig.Reply(reading));
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("was woken for")), "The end");

        Assert.That((marked, label), Is.EqualTo((1, "man")));
        Assert.That(rig.Offered.LastOffer.Marks!.All.Single().Mark.Area.Left, Is.EqualTo(left).Within(0.001));
    }

    /// <summary>
    /// The first look counts two and gives one of them a box, and the full reading lists nobody. That one box stays, on
    /// the first word's offer and on the turn's own of the same photo, and that somebody has none is still said.
    /// </summary>
    [Test]
    public async Task AReadingThatListsNobody_TakesNoBoxAndNobodyAway(
        [Values("none", "cannot_tell", "more_than_one")] string people, [Values] bool isToldAgain)
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full, AFirstBox.Replace("\"count\":1", "\"count\":2"),
            isToldAgain ? "They stand at the gate." : "");
        full.SetResult(await LookRig.Reply(NobodyPlaced.Replace("\"one\"", $"\"{people}\"")));
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("was woken for")), "The end");

        var shown = await rig.Offered.TryShowLastAsync(CancellationToken.None);

        Assert.That((rig.Offered.Count, rig.Offered.LastOffer!.Marks!.People, shown.How),
            Is.EqualTo((isToldAgain ? 2 : 1, 1, ShownPhoto.WithSomethingUnmarked)));
    }

    /// <summary>
    /// The first look took a dog for a man. When the full reading says it is an animal, that box goes and nobody is
    /// missed. When it can't tell, the box stays, and so it does when somebody's box only has the animal in it.
    /// The full reading's picture is larger, so 640 there is the box's 500.
    /// </summary>
    [TestCase("dog", 640, 0, ShownPhoto.WithNoBox)]
    [TestCase("cannot_tell", 640, 1, ShownPhoto.Shown)]
    [TestCase("dog", 800, 1, ShownPhoto.Shown)]
    public async Task ABoxRoundAnAnimal_DoesNotStay(string kind, int left, int boxes, ShownPhoto how)
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full, AFirstBox);
        var entry = $$"""
                      "persons":[{"kind":"{{kind}}","word":"person","looks":{"clothing":"cannot_tell",
                      "colour":"yellow","hat":"none","shoes":"cannot_tell","carries":"nothing"},"left":{{left}},
                      "top":256,"right":896,"bottom":768}]
                      """;
        full.SetResult(await LookRig.Reply(
            NobodyPlaced.Replace("\"one\"", "\"none\"").Replace("\"persons\":[]", entry)));
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("was woken for")), "The end");

        var shown = await rig.Offered.TryShowLastAsync(CancellationToken.None);

        Assert.That((rig.Offered.LastOffer!.Marks!.People, shown.How), Is.EqualTo((boxes, how)));
    }

    /// <summary>
    /// The yes came first, so the photo opens at once as it is. Its marked copy follows with one line, once, and asked
    /// for again it opens with the marks.
    /// </summary>
    [Test]
    public async Task TheYesBeforeTheMarks_OpensTwice_WithOneLine()
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full);
        await rig.Offered.TryShowLastAsync(CancellationToken.None);
        Assert.That((rig.Screen.Handed.Count, rig.Screen.Marked.Count), Is.EqualTo((1, 0)));

        full.SetResult(await LookRig.Reply(AMan));
        await rig.UntilAsync(() => rig.Followed.Count > 0, "The marked copy");
        await rig.UntilWokenAsync(1);
        await rig.Offered.TryShowLastAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Followed, Is.EqualTo(new[] { new OpenedPhoto(ShownPhoto.Shown, IsMarked: true) }));
            Assert.That((rig.Screen.Handed.Count, rig.Screen.Marked.Count), Is.EqualTo((1, 2)));
            Assert.That(rig.Screen.Marked[0].Photo, Is.SameAs(rig.Screen.Handed[0]));
            Assert.That(rig.Told, Has.Count.EqualTo(1), "nothing was offered again");
        });
    }

    /// <summary>When nobody could be placed no second window opens, and that nobody is marked is told.</summary>
    [Test]
    public async Task NobodyPlaced_OpensNothingMore_AndIsSaid()
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full);
        await rig.Offered.TryShowLastAsync(CancellationToken.None);

        full.SetResult(await LookRig.Reply(NobodyPlaced));
        await rig.UntilAsync(() => rig.Followed.Count > 0, "What has no mark");

        Assert.That(rig.Followed, Is.EqualTo(new[] { new OpenedPhoto(ShownPhoto.WithNobodyMarked) }));
        Assert.That((rig.Screen.Handed.Count, rig.Screen.Marked.Count), Is.EqualTo((1, 0)));
    }

    /// <summary>What keeps the marked copy away: nothing opens and nothing is said.</summary>
    public enum Hindrance
    {
        /// <summary>The person never asked to see the photo.</summary>
        NotOpened,

        /// <summary>They asked for quiet.</summary>
        Quiet,

        /// <summary>The chat ended.</summary>
        ChatEnded,

        /// <summary>The reading failed.</summary>
        ReadingFailed
    }

    /// <summary>In each of these nothing opens by itself.</summary>
    [Test]
    public async Task WhenItMayNot_NothingFollows([Values] Hindrance hindrance)
    {
        var full = new TaskCompletionSource<ChatResponse>();
        await using var rig = await OfferAsync(full);
        if (hindrance != Hindrance.NotOpened) await rig.Offered.TryShowLastAsync(CancellationToken.None);
        if (hindrance == Hindrance.Quiet) rig.Watch.SetQuiet(true);
        if (hindrance == Hindrance.ChatEnded) await rig.Watch.DisposeAsync();

        if (hindrance == Hindrance.ReadingFailed) full.SetException(new InvalidOperationException("no"));
        else full.SetResult(await LookRig.Reply(AMan));
        if (hindrance != Hindrance.ChatEnded) await rig.UntilWokenAsync(1);
        await Task.Delay(TimeSpan.FromMilliseconds(100));

        Assert.That((rig.Screen.Marked.Count, rig.Followed.Count), Is.EqualTo((0, 0)));
    }

    /// <summary>A waking whose first word offered its photo, while the full reading of it waits for the test.</summary>
    /// <param name="full">What the full reading says, once the test lets it.</param>
    /// <param name="word">What the first look says; one with a box in it is counted in thousandths.</param>
    /// <param name="said">What the AI then says of it; nothing new when it says nothing.</param>
    private static async Task<AwakeRig> OfferAsync(TaskCompletionSource<ChatResponse> full, string word = AFirstWord,
        string said = "")
    {
        var camera = new StagedCamera
        {
            Still = File.ReadAllBytes(RepositoryFolder.PathOf(
                "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"))
        };
        var photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, camera.Clock);
        var firstLimits = ReadingLimits.Default with { Places = word == AFirstWord ? null : new Thousandths() };
        var first = new PictureReader(PretendModel.Saying(word), firstLimits, TimeProvider.System);
        var rig = new AwakeRig(visitIsTold: false,
            first: _ => new FirstLook(photographer, first, EventPhotoLimits.Default));
        rig.Screen.TakesMarks = true;
        var second = new PictureReader(new PretendModel(stop => full.Task.WaitAsync(stop)),
            ReadingLimits.Default with { Places = new SeenLimits(2576, 4784) }, TimeProvider.System);
        var tools = new LookTools(rig.Turn, photographer, second, EventPhotoLimits.Default, rig.People);
        rig.Model = async (_, stop) =>
        {
            await tools.LookNow("", stop);
            rig.Turn.TryConclude(said.Length == 0 ? Finding.NothingNew : Finding.SomethingNew, said, stop);
        };

        rig.Move();
        await rig.UntilToldAsync(1);
        return rig;
    }
}

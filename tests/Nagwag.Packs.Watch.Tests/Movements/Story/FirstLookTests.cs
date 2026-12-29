using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Waking;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Story;

/// <summary>
/// The first word about a new visit, with a pretend camera and pretend models: one for the first small copy, one for
/// the look the AI has at the same photo.
/// </summary>
public class FirstLookTests
{
    private const string AMan = """{"count":1,"who":"man","where":"left","sure":true}""";
    private const string Nobody = """{"count":0,"who":"person","where":"middle","sure":true}""";
    private const int Side = 512;

    /// <summary>A real picture, since a smaller copy of it is made.</summary>
    private static readonly byte[] WidePhoto = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    [Test]
    public async Task FirstLook_SendsOneSmallPhoto_AndAsksForNoThinking()
    {
        var first = PretendModel.Saying(AMan);
        var (rig, camera) = Rig(first);
        await using var _ = rig;
        LookOnlyOnce(rig, () => first.Asks.Count == 1);

        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(first.Asks, Has.Count.EqualTo(1));
        var ask = first.Asks[0];
        var pictures = ask.Messages.SelectMany(message => message.Contents).OfType<DataContent>().ToList();
        Assert.That(pictures, Has.Count.EqualTo(1));
        var small = PictureSize.TryRead(pictures[0].Data.Span)!;
        Assert.That(Math.Max(small.Width, small.Height), Is.EqualTo(Side));
        Assert.That(ask.Options!.Tools, Is.Null);
        Assert.That(ask.Options.Reasoning?.Effort, Is.EqualTo(ReasoningEffort.None));
        Assert.That(camera.Stills, Has.Count.EqualTo(1), "the AI looked at the same photo");
    }

    [Test]
    public async Task WhoIsThere_IsToldAtOnce_WhileTheAiStillLooks()
    {
        var (rig, _) = Rig(PretendModel.Saying(AMan));
        await using var disposing = rig;
        var release = new TaskCompletionSource();
        rig.Model = async (_, stop) => await release.Task.WaitAsync(stop);

        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].First, Is.EqualTo(new FirstSight(1, FirstWho.Man, FirstPlace.Left, Sure: true)));
        Assert.That(rig.Told[0].HasPhoto, Is.True);
        release.SetResult();
    }

    [Test]
    public async Task ALaterLine_NeverRepeatsIt()
    {
        var (rig, camera) = Rig(PretendModel.Saying(AMan), Finding.NothingNew);
        await using var _ = rig;
        LookOnlyOnce(rig, () => rig.Told.Count == 1);

        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(rig.Told.Select(news => news.First?.Who), Is.EqualTo(new FirstWho?[] { FirstWho.Man }));
        Assert.That(camera.Stills, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task NobodyAtFirstSight_IsNeverTold_AndTheTurnGoesOn()
    {
        var first = PretendModel.Saying(Nobody);
        var (rig, camera) = Rig(first);
        await using var _ = rig;
        LookOnlyOnce(rig, () => first.Asks.Count == 1);

        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(first.Asks, Has.Count.EqualTo(1));
        Assert.That(rig.Told.Select(news => news.Said), Is.EqualTo(new[] { "A man stands at the gate." }));
        Assert.That(camera.Stills, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task AFirstReadingThatFails_CostsNothing()
    {
        var first = PretendModel.Failing(new InvalidOperationException("no"));
        var (rig, camera) = Rig(first);
        await using var _ = rig;
        LookOnlyOnce(rig, () => first.Asks.Count == 1);

        rig.Move();
        // Not until it was woken: the failure has a log line of its own before the turn's.
        await rig.UntilToldAsync(1);

        Assert.That(first.Asks, Has.Count.EqualTo(1));
        Assert.That(rig.Told.Select(news => news.Said), Is.EqualTo(new[] { "A man stands at the gate." }));
        Assert.That(camera.Stills, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A model that always thinks may turn down a request for no thinking. It is then asked with the least there is,
    /// and every later visit is asked so at once.
    /// </summary>
    [Test]
    public async Task AModelThatTurnsDownNoThinking_IsAskedWithTheLeast_AndRemembered()
    {
        PretendModel first = null!;
        first = new PretendModel(_ => first.Asks[^1].Options!.Reasoning!.Effort == ReasoningEffort.None
            ? Task.FromException<ChatResponse>(new HttpRequestException("no", null, HttpStatusCode.BadRequest))
            : LookRig.Reply(AMan));
        var (rig, _) = Rig(first);
        await using var disposing = rig;
        LookOnlyOnce(rig, () => rig.Told.Count(news => news.First is not null) == rig.Calls.Count);

        rig.Move();
        await rig.UntilAsync(() => rig.Told.Count == 2, "The end of the first visit's turn");
        rig.MoveAfter(minutes: 15);
        await rig.UntilAsync(() => rig.Calls.Count == 2 && rig.Told.Count(news => news.First is not null) == 2,
            "The second visit");

        Assert.That(first.Asks.Select(ask => ask.Options!.Reasoning!.Effort), Is.EqualTo(new ReasoningEffort?[]
        {
            ReasoningEffort.None, ReasoningEffort.Low, ReasoningEffort.Low
        }));
        Assert.That(rig.Log.Lines.Count(line => line.Text.Contains("thinking", StringComparison.Ordinal)),
            Is.EqualTo(1));
    }

    [Test]
    public async Task WithNoWayToLook_NothingIsSent()
    {
        var first = PretendModel.Saying(AMan);
        var (rig, camera) = Rig(first, canLook: false);
        await using var _ = rig;
        rig.Model = (_, _) => Task.CompletedTask;

        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(first.Asks, Is.Empty);
        Assert.That(camera.Stills, Is.Empty);
    }

    /// <summary>
    /// A first look that hangs never holds back what the AI ended its turn with, and one that comes after that says
    /// nothing any more.
    /// </summary>
    [Test]
    public async Task AFirstLookThatHangs_HoldsNothingBack_AndSaysNothingLater()
    {
        var answer = new TaskCompletionSource<ChatResponse>();
        var (rig, _) = Rig(new PretendModel(_ => answer.Task));
        await using var disposing = rig;

        var began = Stopwatch.StartNew();
        rig.Move();
        await rig.UntilAsync(() => rig.Told.Count == 1 || began.Elapsed > TimeSpan.FromSeconds(5), "The AI's word");
        var atOnce = rig.Told.Count;
        answer.SetResult(await LookRig.Reply(AMan));
        await rig.UntilWokenAsync(1);
        await Task.Delay(TimeSpan.FromMilliseconds(100));

        Assert.That(atOnce, Is.EqualTo(1), "told at once");
        Assert.That(rig.Told.Select(news => news.Said), Is.EqualTo(new[] { "A man stands at the gate." }));
    }

    /// <summary>
    /// When the AI has nothing to tell of the photo, never read or with nobody in it by its reader, the first look may
    /// be the only one that saw somebody. So it finishes, and is told.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WhenTheAiSawNobody_TheFirstLookStillFinishes(bool wasRead)
    {
        var answer = new TaskCompletionSource<ChatResponse>();
        var first = new PretendModel(_ => answer.Task);
        var (rig, _) = Rig(first);
        await using var disposing = rig;
        rig.Model = (_, _) => wasRead
            ? rig.SayAsync("", Finding.NothingNew, PeopleSeen.None)
            : Task.CompletedTask;

        rig.Move();
        await rig.UntilAsync(() => first.Asks.Count == 1 && rig.Calls.Count == 1, "Both looks");
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        answer.SetResult(await LookRig.Reply(AMan));
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].First?.Who, Is.EqualTo(FirstWho.Man));
    }

    /// <summary>Quiet asked for while the photo is taken: nothing of it goes to a model.</summary>
    [Test]
    public async Task QuietAskedForDuringTheStill_SendsNothing()
    {
        var first = PretendModel.Saying(AMan);
        var (rig, camera) = Rig(first);
        await using var _ = rig;
        camera.StillTakes = TimeSpan.FromSeconds(3);

        rig.Move();
        await rig.UntilAsync(() => camera.Stills.Count == 1, "The still");
        rig.Watch.SetQuiet(true);
        await camera.PassAsync(TimeSpan.FromSeconds(3));
        await rig.UntilWokenAsync(1);
        await Task.Delay(TimeSpan.FromMilliseconds(100));

        Assert.That((first.Asks.Count, rig.Told.Count), Is.EqualTo((0, 0)));
    }

    /// <summary>Quiet asked for while a model reads the photo breaks that request off.</summary>
    [Test]
    public async Task QuietAskedForWhileItReads_BreaksTheRequestOff()
    {
        var first = PretendModel.Silent();
        var (rig, _) = Rig(first);
        await using var disposing = rig;

        rig.Move();
        await rig.UntilAsync(() => first.Asks.Count == 1, "The first reading");
        rig.Watch.SetQuiet(true);
        var asked = Stopwatch.StartNew();
        await rig.UntilAsync(() => first.Asks[0].Stop.IsCancellationRequested || asked.Elapsed.TotalSeconds > 5,
            "The end of the request");

        Assert.That(asked.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)));
    }

    [Test]
    public async Task QuietAskedForWhileItReads_TellsNothing()
    {
        var answer = new TaskCompletionSource<ChatResponse>();
        var first = new PretendModel(_ => answer.Task);
        var (rig, _) = Rig(first);
        await using var disposing = rig;
        var isAsked = false;
        // ReSharper disable once AccessToModifiedClosure
        LookOnlyOnce(rig, () => isAsked);

        rig.Move();
        await rig.UntilAsync(() => first.Asks.Count == 1, "The first reading");
        rig.Watch.SetQuiet(true);
        isAsked = true;
        answer.SetResult(await LookRig.Reply(AMan));
        await rig.UntilWokenAsync(1);

        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>Has the AI's own look begin only once this holds, since a real one is slower than the first.</summary>
    private static void LookOnlyOnce(AwakeRig rig, Func<bool> holds)
    {
        var look = rig.Model;
        rig.Model = async (call, stop) =>
        {
            await rig.UntilAsync(holds, "What the AI's look waits for");
            await look(call, stop);
        };
    }

    /// <summary>
    /// A waking with a first look in it, on one camera. The AI looks as its tool does and then ends with this finding.
    /// </summary>
    private static (AwakeRig Rig, StagedCamera Camera) Rig(PretendModel first, Finding finding = Finding.SomethingNew,
        bool canLook = true)
    {
        var camera = new StagedCamera { Still = WidePhoto };
        var photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, camera.Clock);
        var reader = new PictureReader(first, ReadingLimits.Default with { FirstSide = Side }, TimeProvider.System,
            refusalOf: AwakeRig.RefusalOf);
        var rig = new AwakeRig(canLook: canLook, visitIsTold: false,
            first: _ => new FirstLook(photographer, reader, EventPhotoLimits.Default));
        var second = new PictureReader(PretendModel.Saying(LookRig.Reading), ReadingLimits.Default,
            TimeProvider.System);
        var tools = new LookTools(rig.Turn, photographer, second, EventPhotoLimits.Default, rig.People);
        rig.Model = async (_, stop) =>
        {
            await tools.LookNow("", stop);
            var words = finding == Finding.NothingNew ? "" : "A man stands at the gate.";
            rig.Turn.TryConclude(finding, words, stop);
        };
        return (rig, camera);
    }
}

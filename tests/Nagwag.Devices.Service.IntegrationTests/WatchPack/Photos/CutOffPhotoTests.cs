using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;

/// <summary>
/// A photo the Eye cut off because its state changed is asked for once more, and once only, each ask with its own time.
/// No refusal without a code is asked for again.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class CutOffPhotoTests
{
    /// <summary>What a model that reads the photo answers about it.</summary>
    private const string Reading =
        """{"seen":[],"cannot_tell":[],"people":"nobody","writing_to_you":false}""";

    /// <summary>A refusal that says to ask again, though no state changed.</summary>
    private const string Busy = "The camera is taking a picture. Ask again once it has taken it.";

    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9];

    /// <summary>How long a photo may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Somebody is noticed while the camera takes a photo in its watch, so the waking cuts that one off. It is asked
    /// for once more by itself, and one photo opens, for the tool that shows it and the one that has it read alike.
    /// </summary>
    [TestCase(false, TestName = "APhotoCutOffByTheWaking_IsAskedOnceMore_AndOpens")]
    [TestCase(true, TestName = "APhotoToRead_CutOffByTheWaking_IsAskedOnceMore_AndOpens")]
    public async Task APhotoCutOffByTheWaking_IsAskedOnceMore_AndOpens(bool isRead)
    {
        await using var eye = await PretendEye.StartAsync(picturesInWatching: true);
        using var photos = new PretendPhotos();
        var settings = new Dictionary<string, string?> { [PictureConsent.Setting] = "true" };

        await BenchChat.RunAsync(new ScriptedModel(), settings, photos, async chat =>
        {
            var held = eye.Camera.HoldNextPicture();
            var asking = isRead ? chat.DescribeViewAsync(Reading) : chat.ShowPhotoAsync();
            await held.WaitAsync(Patience);
            await eye.NoticeSomeoneAsync();
            var told = await asking.WaitAsync(Patience);

            Assert.Multiple(() =>
            {
                Assert.That(told.Read, Does.StartWith("The photo was handed to the person's screen."));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(2), "the one cut off, and one more");
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
            });
        });
    }

    /// <summary>
    /// A refusal with no code, by the state the Eye is in, or with a code that can't be read, is told in the Eye's own
    /// words after one ask, even when those words say to ask again.
    /// </summary>
    [TestCase(null)]
    [TestCase("""{"nagwag/refusal":{"code":"state_refused"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"STATE_CHANGED"}}""")]
    [TestCase("""{"nagwag/refusal":"state_changed"}""")]
    [TestCase("""{"nagwag/refusal":{"code":"state_changed","times":9}}""")]
    public async Task ARefusalThatIsntACutOff_IsAskedOnce(string? meta)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Refusal = Busy;
        eye.RefusalMeta = meta is null ? null : JsonNode.Parse(meta)!.AsObject();

        var failure = await FailureOfAsync(eye, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.Refused));
            Assert.That(failure?.Said, Is.EqualTo(Busy));
            AssertAsked(eye, takes: 1);
        });
    }

    /// <summary>
    /// A photo that is cut off both times is told as cut off after exactly two asks, with nothing of what the Eye said.
    /// </summary>
    [Test]
    public async Task ASecondCutOff_IsToldAsOne()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();

        var failure = await FailureOfAsync(eye, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.CutOff));
            Assert.That(failure?.Said, Is.Null);
            AssertAsked(eye, takes: 2);
        });
    }

    /// <summary>Whatever goes wrong with the second ask is told as that, and there is no third.</summary>
    [TestCase(false, PhotoFailure.Refused, Busy, TestName = "ASecondAskRefused_IsToldInTheEyesWords")]
    [TestCase(true, PhotoFailure.EyeLost, null, TestName = "ASecondAskThatBreaksOff_LosesTheEye")]
    public async Task ASecondAskThatFails_IsToldAsWhatItIs(bool breaksOff, PhotoFailure why, string? said)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();
        OnTheSecondAsk(eye, (context, next) =>
        {
            eye.Refusal = Busy;
            eye.RefusalMeta = null;
            if (!breaksOff) return next(context);
            context.Abort();
            return Task.CompletedTask;
        });

        var failure = await FailureOfAsync(eye, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(why));
            Assert.That(failure?.Said, Is.EqualTo(said));
            AssertAsked(eye, takes: 2);
        });
    }

    /// <summary>
    /// Each ask has the whole time anew: these two answers would be too late together, and each comes in time.
    /// </summary>
    [Test]
    public async Task TwoSlowAsks_EachHaveTheirOwnTime()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();
        eye.Stage(RequestMethods.ToolsCall, async (context, next) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1.2), context.RequestAborted);
            await next(context);
        });

        var failure = await FailureOfAsync(eye, PhotoLimits.Default with { Time = TimeSpan.FromSeconds(2) });

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.CutOff));
            AssertAsked(eye, takes: 2);
        });
    }

    /// <summary>
    /// A person who leaves once the first ask was cut off gets their own stop back, and no picture is fetched for them.
    /// </summary>
    [Test]
    public async Task AStopAtTheSecondAsk_ComesBackAsOne()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();
        using var leaving = new CancellationTokenSource();
        OnTheSecondAsk(eye, async (context, next) =>
        {
            await leaving.CancelAsync();
            await StagedEye.NeverAnswerAsync(context, next);
        });
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        // Less than the photo's own time, so a stop that nobody heard shows as this wait's end.
        Assert.That(async () => await photographer.TakeAsync(leaving.Token).WaitAsync(Patience),
            Throws.InstanceOf<OperationCanceledException>());
        AssertAsked(eye, takes: 2);
    }

    /// <summary>Has this happen when the Eye is asked for a picture the second time.</summary>
    private static void OnTheSecondAsk(StagedEye eye, Func<HttpContext, RequestDelegate, Task> happens) =>
        eye.Stage(RequestMethods.ToolsCall, (context, next) =>
            eye.CountOf(RequestMethods.ToolsCall) == 2 ? happens(context, next) : next(context));

    /// <summary>Why this Eye gave no photo within these limits, or none when it gave one.</summary>
    private static async Task<PhotoFailedException?> FailureOfAsync(StagedEye eye, PhotoLimits limits)
    {
        try
        {
            await new EyePhotographer(eye.Address, limits).TakeAsync(CancellationToken.None).WaitAsync(Patience);
            return null;
        }
        catch (PhotoFailedException failure)
        {
            return failure;
        }
    }

    /// <summary>Holds how often an Eye was asked to take a picture, and that none was fetched.</summary>
    private static void AssertAsked(StagedEye eye, int takes)
    {
        Assert.That(eye.CountOf(RequestMethods.ToolsCall), Is.EqualTo(takes), "pictures asked for");
        Assert.That(eye.CountOf(RequestMethods.ResourcesRead), Is.Zero, "fetches asked for");
    }
}

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;

/// <summary>
/// Taking a photo over a real connection. The device service gives the true answers, and a staged Eye gives each one a
/// true Eye can't be made to give.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyePhotographerTests
{
    /// <summary>
    /// How long a photo may take before the test gives up on it, less than the program itself would wait.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>How long a thing may take that should be over at once.</summary>
    private static readonly TimeSpan AtOnce = TimeSpan.FromSeconds(3);

    /// <summary>The program's own limits, but for a time a test can wait out.</summary>
    private static readonly PhotoLimits ShortTime = PhotoLimits.Default with { Time = TimeSpan.FromSeconds(2) };

    private static readonly byte[] Picture = JpegOf([1, 2, 3]);

    /// <summary>Each way an Eye can take a request and not finish its answer.</summary>
    private static readonly TestCaseData[] NeverFinished =
    [
        Unfinished("NeverFinished_ThePicture", RequestMethods.ToolsCall, StagedEye.NeverAnswerAsync),
        Unfinished("NeverFinished_TheFetch", RequestMethods.ResourcesRead, StagedEye.NeverAnswerAsync),
        Unfinished("NeverFinished_HalfTheFetch", RequestMethods.ResourcesRead, StopHalfwayAsync)
    ];

    /// <summary>
    /// Two photos in a row are each the one that was just taken, byte for byte. Both are of one size, so an old one
    /// would show nowhere else.
    /// </summary>
    [Test]
    public async Task TwoPhotosInARow_AreEachTheOneJustTaken()
    {
        var other = JpegOf([4, 5, 6]);
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        eye.Camera.Show(Picture);
        var first = await TakeAsync(photographer);
        eye.Camera.Show(other);
        var second = await TakeAsync(photographer);

        Assert.Multiple(() =>
        {
            Assert.That(first.Jpeg.ToArray(), Is.EqualTo(Picture));
            Assert.That(second.Jpeg.ToArray(), Is.EqualTo(other));
            Assert.That(eye.Camera.Taken, Has.Count.EqualTo(2), "one picture was taken for each photo");
        });
    }

    /// <summary>The Eye's own sentence comes with its photo, whole.</summary>
    [Test]
    public async Task ThePhoto_ComesWithTheEyesSentence()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        await eye.Camera.FaceAsync(new AimAngles(-17, 4));

        var photo = await TakeAsync(new EyePhotographer(eye.Address, PhotoLimits.Default));

        Assert.That(photo.Said,
            Does.Match(@"^Taken at \d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ, facing pan -17 and tilt 4 degrees\.\z"));
    }

    /// <summary>An Eye that only watches takes no picture for a caller, and its own words come back.</summary>
    [Test]
    public async Task AnEyeThatOnlyWatches_RefusesInItsOwnWords()
    {
        await using var eye = await PretendEye.StartAsync();

        var failure = await FailureOfAsync(eye.Address, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.Refused));
            Assert.That(failure?.Said, Is.EqualTo(
                "camera_capture_frame isn't allowed while the camera is in Watching, so nothing was asked."));
            Assert.That(eye.Camera.Taken, Is.Empty);
        });
    }

    /// <summary>
    /// The largest picture a camera's settings allow, 8 MiB exactly, comes back whole from the device service under the
    /// program's own limits.
    /// </summary>
    [Test]
    public async Task TheLargestPicture_ComesBackWhole()
    {
        const int largest = 8 * 1024 * 1024;
        var middle = new byte[largest - JpegOf([]).Length];
        new Random(8).NextBytes(middle);
        var picture = JpegOf(middle);
        Assert.That(picture, Has.Length.EqualTo(largest));
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        eye.Camera.Show(picture);

        var photo = await TakeAsync(new EyePhotographer(eye.Address, PhotoLimits.Default));

        // Compared as a whole: byte by byte, NUnit would take far longer over it than the photo did.
        Assert.That(photo.Jpeg.Span.SequenceEqual(picture), Is.True, $"{photo.Jpeg.Length} bytes came back");
    }

    /// <summary>
    /// A picture the Eye no longer has when it is fetched is gone, and no other is taken for it. An earlier version of
    /// the protocol says so with a code of its own, and an Eye that is slow to open is talked to in that one.
    /// </summary>
    [TestCase(false, TestName = "APictureNoLongerHeld_IsGone")]
    [TestCase(true, TestName = "APictureNoLongerHeld_InAnEarlierVersion_IsGone")]
    public async Task APictureNoLongerHeld_IsGone(bool earlier)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.HasLetGo = true;
        if (earlier) eye.SpeakAnEarlierVersion();

        var failure = await FailureOfAsync(eye.Address, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.Gone));
            Assert.That(failure?.Said, Is.Null);
            // The Eye's answer names the address, so an answer kept underneath would show here.
            Assert.That(failure?.ToString(), Does.Contain(nameof(PhotoFailedException)));
            Assert.That(failure?.ToString(), Does.Not.Contain("nagwag://"));
            AssertAsked(eye, takes: 1, fetches: 1);
        });
    }

    /// <summary>An Eye that breaks off at either request is lost, and it isn't asked again.</summary>
    [TestCase(RequestMethods.ToolsCall, 0, TestName = "ABrokenLine_WhileTaking_LosesTheEye")]
    [TestCase(RequestMethods.ResourcesRead, 1, TestName = "ABrokenLine_WhileFetching_LosesTheEye")]
    public async Task ABrokenLine_LosesTheEye(string method, int fetches)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(method, (context, _) =>
        {
            context.Abort();
            return Task.CompletedTask;
        });

        var failure = await FailureOfAsync(eye.Address, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.EyeLost));
            AssertAsked(eye, takes: 1, fetches);
        });
    }

    /// <summary>
    /// Whatever answers in the Eye's place and doesn't speak as one is no Eye, and no other kind of error comes out.
    /// </summary>
    [TestCase(RequestMethods.ToolsCall, 0, TestName = "AnAnswerOfNoEyes_WhileTaking_LosesTheEye")]
    [TestCase(RequestMethods.ResourcesRead, 1, TestName = "AnAnswerOfNoEyes_WhileFetching_LosesTheEye")]
    public async Task AnAnswerOfNoEyes_LosesTheEye(string method, int fetches)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(method, (context, _) =>
        {
            context.Response.ContentType = "application/json";
            return context.Response.WriteAsync("this is no answer of an Eye's");
        });

        var failure = await FailureOfAsync(eye.Address, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.EyeLost));
            AssertAsked(eye, takes: 1, fetches);
        });
    }

    /// <summary>With no Eye at the address it is lost too.</summary>
    [Test]
    public async Task WithNobodyThere_TheEyeIsLost()
    {
        // Taken and never listened on, so the port stays ours and no other program can answer there.
        using var taken = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        taken.Bind(new IPEndPoint(IPAddress.Loopback, 0));

        var failure = await FailureOfAsync(new Uri($"http://{taken.LocalEndPoint}/mcp"), PhotoLimits.Default);

        Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.EyeLost));
    }

    /// <summary>
    /// An Eye that sends the caller on to another address, at either request, isn't followed there, and that address
    /// hears nothing. Asked directly, it gives its photo.
    /// </summary>
    [TestCase(RequestMethods.ToolsCall, 0, TestName = "ARedirect_WhileTaking_IsNotFollowed")]
    [TestCase(RequestMethods.ResourcesRead, 1, TestName = "ARedirect_WhileFetching_IsNotFollowed")]
    public async Task ARedirect_IsNotFollowed(string method, int fetches)
    {
        await using var second = await StagedEye.StartAsync(Picture);
        await using var first = await StagedEye.StartAsync(Picture);
        first.Stage(method, (context, _) =>
        {
            context.Response.Redirect(second.Address.AbsoluteUri, permanent: false, preserveMethod: true);
            return Task.CompletedTask;
        });

        // A redirect is followed inside the call, so once that has ended nobody goes there any more.
        var failure = await FailureOfAsync(first.Address, PhotoLimits.Default);
        var heardFromTheFirst = second.Heard;
        var asked = await TakeAsync(new EyePhotographer(second.Address, PhotoLimits.Default));

        Assert.Multiple(() =>
        {
            AssertAsked(first, takes: 1, fetches);
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.EyeLost));
            Assert.That(heardFromTheFirst, Is.Zero, "the second address heard a request");
            Assert.That(asked.Jpeg.ToArray(), Is.EqualTo(Picture), "asked directly, the second address answers");
            Assert.That(second.Heard, Is.GreaterThan(0));
        });
    }

    /// <summary>
    /// A reply counts with all that is wrapped round the picture. The larger picture here fits in the cap as text to
    /// its last byte, so the wrapping alone takes it over.
    /// </summary>
    [TestCase(48_000, null, TestName = "AReplyJustUnderTheCap_IsRead")]
    [TestCase(49_152, PhotoFailure.TooBig, TestName = "AReplyJustOverTheCap_IsNot")]
    public async Task AReply_IsReadUpToTheCap(int bytes, PhotoFailure? expected)
    {
        var picture = JpegOf(new byte[bytes - JpegOf([]).Length]);
        await using var eye = await StagedEye.StartAsync(picture);
        byte[] came = [];
        PhotoFailure? why = null;

        try
        {
            var limits = PhotoLimits.Default with { ReplyBytes = 64 * 1024 };
            came = (await TakeAsync(new EyePhotographer(eye.Address, limits))).Jpeg.ToArray();
        }
        catch (PhotoFailedException failure)
        {
            why = failure.Why;
        }

        Assert.Multiple(() =>
        {
            Assert.That(why, Is.EqualTo(expected));
            Assert.That(came, Is.EqualTo(expected is null ? picture : Array.Empty<byte>()));
            AssertAsked(eye, takes: 1, fetches: 1);
        });
    }

    /// <summary>
    /// An Eye that hears a request and never finishes its answer is given up on once the time is up, and closing the
    /// connection takes no time of its own.
    /// </summary>
    [TestCaseSource(nameof(NeverFinished))]
    public async Task AnAnswerNeverFinished_IsGivenUpOn(string method, Func<HttpContext, RequestDelegate, Task> happens)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.KeepASession();
        eye.Stage(method, happens);
        var waited = Stopwatch.StartNew();

        var failure = await FailureOfAsync(eye.Address, ShortTime);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.TimedOut));
            Assert.That(waited.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(1.5)), "it gave up too soon");
            Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(3.5)), "it gave up too late");
            Assert.That(eye.CountOf(method), Is.EqualTo(1));
        });
    }

    /// <summary>The time counts from the opening on, so an Eye that never finishes that is given up on too.</summary>
    [Test]
    public async Task AnOpeningNeverFinished_IsGivenUpOn()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();

        var failure = await FailureOfAsync(new Uri($"http://{silent.LocalEndpoint}/mcp"), ShortTime);

        Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.TimedOut));
    }

    /// <summary>The time is for the whole photo: two answers, each in time, can still be too late together.</summary>
    [Test]
    public async Task TwoSlowAnswers_AreTooLateTogether()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, AnswerSlowlyAsync);
        eye.Stage(RequestMethods.ResourcesRead, AnswerSlowlyAsync);

        var failure = await FailureOfAsync(eye.Address, ShortTime);

        Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.TimedOut));
    }

    /// <summary>
    /// A person who stops waiting isn't told of a failure: their own cancellation comes back to them, and nothing more
    /// is asked.
    /// </summary>
    [Test]
    public async Task ACallersOwnCancellation_ComesBackAsOne()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        using var leaving = new CancellationTokenSource();
        eye.Stage(RequestMethods.ToolsCall, async (context, next) =>
        {
            await leaving.CancelAsync();
            await StagedEye.NeverAnswerAsync(context, next);
        });
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        Assert.That(async () => await photographer.TakeAsync(leaving.Token).WaitAsync(Patience),
            Throws.InstanceOf<OperationCanceledException>());
        AssertAsked(eye, takes: 1, fetches: 0);
    }

    /// <summary>
    /// A person can stop while the Eye is still being reached. It is over at once, and the connection closes with it.
    /// </summary>
    [Test]
    public async Task AStopWhileTheEyeIsOpening_EndsAtOnce()
    {
        // It takes the call and never says a word, so the opening goes on until somebody ends it.
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var address = new Uri($"http://{silent.LocalEndpoint}/mcp");
        using var leaving = new CancellationTokenSource();

        var arrives = silent.AcceptTcpClientAsync();
        var taking = new EyePhotographer(address, PhotoLimits.Default).TakeAsync(leaving.Token);
        await Task.WhenAny(arrives, taking).WaitAsync(Patience);
        await leaving.CancelAsync();

        Assert.That(async () => await taking.WaitAsync(AtOnce), Throws.InstanceOf<OperationCanceledException>());
        using var line = await arrives.WaitAsync(AtOnce);
        Assert.That(async () => await ReadToItsEndAsync(line).WaitAsync(AtOnce), Throws.Nothing,
            "the connection stayed open");
    }

    /// <summary>
    /// When a person stopped and the time is up as well, it is their own stop that is told, never a time that ran out.
    /// </summary>
    [Test]
    public async Task ACallersStop_ComesBeforeTheTime()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        var noTime = PhotoLimits.Default with { Time = TimeSpan.FromMilliseconds(1) };
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();

        Assert.That(async () => await new EyePhotographer(eye.Address, noTime).TakeAsync(stopped.Token),
            Throws.InstanceOf<OperationCanceledException>());
        AssertAsked(eye, takes: 0, fetches: 0);
    }

    /// <summary>What an Eye sends for its picture is looked at before it is given on.</summary>
    [Test]
    public async Task WhatIsNoJpeg_IsNoPhoto()
    {
        await using var eye = await StagedEye.StartAsync("a program, by its looks"u8.ToArray());

        var failure = await FailureOfAsync(eye.Address, PhotoLimits.Default);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.NotAPhoto));
            AssertAsked(eye, takes: 1, fetches: 1);
        });
    }

    /// <summary>A case, under this name, of an Eye that does this when it is asked for that.</summary>
    private static TestCaseData Unfinished(string name, string method,
        Func<HttpContext, RequestDelegate, Task> happens) => new TestCaseData(method, happens).SetName(name);

    /// <summary>A JPEG by its start and its end, with this between them.</summary>
    private static byte[] JpegOf(byte[] middle) => [0xFF, 0xD8, 0xFF, .. middle, 0xFF, 0xD9];

    /// <summary>Begins an answer and never ends it.</summary>
    private static async Task StopHalfwayAsync(HttpContext context, RequestDelegate next)
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("{\"jsonrpc\":");
        await context.Response.Body.FlushAsync();
        await StagedEye.NeverAnswerAsync(context, next);
    }

    /// <summary>Gives the true answer after more than half the short time.</summary>
    private static async Task AnswerSlowlyAsync(HttpContext context, RequestDelegate next)
    {
        await Task.Delay(TimeSpan.FromSeconds(1.2), context.RequestAborted);
        await next(context);
    }

    /// <summary>Reads until the caller has closed the line, politely or not.</summary>
    private static async Task ReadToItsEndAsync(TcpClient line)
    {
        try
        {
            await line.GetStream().CopyToAsync(Stream.Null);
        }
        catch (IOException)
        {
            // A line that is cut is closed too.
        }
    }

    /// <summary>The photo this one takes.</summary>
    private static Task<EyePhoto> TakeAsync(EyePhotographer photographer) =>
        photographer.TakeAsync(CancellationToken.None).WaitAsync(Patience);

    /// <summary>Why the Eye at this address gave no photo within these limits, or none when it gave one.</summary>
    private static async Task<PhotoFailedException?> FailureOfAsync(Uri address, PhotoLimits limits)
    {
        try
        {
            await TakeAsync(new EyePhotographer(address, limits));
            return null;
        }
        catch (PhotoFailedException failure)
        {
            return failure;
        }
    }

    /// <summary>Holds how often an Eye was asked to take a picture, and to give one.</summary>
    private static void AssertAsked(StagedEye eye, int takes, int fetches)
    {
        Assert.That(eye.CountOf(RequestMethods.ToolsCall), Is.EqualTo(takes), "pictures asked for");
        Assert.That(eye.CountOf(RequestMethods.ResourcesRead), Is.EqualTo(fetches), "fetches asked for");
    }
}

using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos.Turns;

/// <summary>
/// The Eye takes one photo at a time, so a person's own and one that opens by itself are asked for one after the other,
/// over a real connection. One by itself is asked for only when a last look allows it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PhotoTurnTests
{
    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9];
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(2);

    /// <summary>How long one by itself may take from its ask on.</summary>
    private static readonly TimeSpan Try = TimeSpan.FromSeconds(1);

    /// <summary>
    /// One by itself gives up on an ask that hangs. A person's own photo still waits until the Eye had its whole time
    /// to answer that ask, and then comes.
    /// </summary>
    [Test]
    public async Task APersonsOwn_WaitsForOneByItself_AndThenComes()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, (context, next) => eye.CountOf(RequestMethods.ToolsCall) == 1
            ? StagedEye.NeverAnswerAsync(context, next)
            : next(context));
        var limits = PhotoLimits.Default with { UntilAnswered = Short };
        var photographer = new EyePhotographer(eye.Address, limits);

        var since = Stopwatch.StartNew();
        var byItself = photographer.TakeByItselfAsync(Patience, Try, new StagedGuard(), CancellationToken.None);
        await UntilAsync(() => eye.CountOf(RequestMethods.ToolsCall) == 1);
        var own = photographer.TakeAsync(CancellationToken.None);

        Assert.That(Assert.CatchAsync<PhotoFailedException>(() => byItself)!.Why, Is.EqualTo(PhotoFailure.TimedOut));
        Assert.That(own.IsCompleted, Is.False);
        Assert.That((await own.WaitAsync(Patience)).Jpeg.ToArray(), Is.EqualTo(Picture));
        // A little less than that time, since a timer may fire some milliseconds early.
        Assert.That(since.Elapsed, Is.GreaterThan(Short - TimeSpan.FromMilliseconds(100)));
    }

    /// <summary>
    /// One by itself that waits behind a person's own gives up when its time is over, with nothing asked for it, and
    /// theirs goes on.
    /// </summary>
    [Test]
    public async Task OneByItself_GivesUpBehindAPersonsOwn()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, StagedEye.NeverAnswerAsync);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        using var stop = new CancellationTokenSource();
        var own = photographer.TakeAsync(stop.Token);
        await UntilAsync(() => eye.CountOf(RequestMethods.ToolsCall) == 1);
        var guard = new StagedGuard();

        var failed = Assert.CatchAsync<PhotoFailedException>(() =>
            photographer.TakeByItselfAsync(Short, Short, guard, CancellationToken.None));

        Assert.That(failed!.Why, Is.EqualTo(PhotoFailure.CameraBusy));
        Assert.That((guard.Looks, guard.Asks), Is.EqualTo((0, 0)));
        Assert.That(own.IsCompleted, Is.False);
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => own);
    }

    /// <summary>
    /// One by itself that the Eye cut off is asked for once more and not again, with a look before each ask. One the
    /// Eye refused is asked for once.
    /// </summary>
    [Test]
    public async Task OneByItself_IsAskedForTwice_OnlyWhenItWasCutOff([Values] bool isCutOff)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        if (isCutOff) eye.CutOffEveryPicture();
        else eye.Refusal = "Too warm to take one now.";
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        var guard = new StagedGuard();

        var failed = Assert.CatchAsync<PhotoFailedException>(() =>
            photographer.TakeByItselfAsync(Patience, Patience, guard, CancellationToken.None));

        var asks = isCutOff ? 2 : 1;
        Assert.That(failed!.Why, Is.EqualTo(isCutOff ? PhotoFailure.CutOff : PhotoFailure.Refused));
        Assert.That((eye.CountOf(RequestMethods.ToolsCall), guard.Looks, guard.Asks), Is.EqualTo((asks, asks, asks)));
    }

    /// <summary>
    /// When the look before the second try says no, breaks or doesn't come back in time, the camera isn't asked again
    /// and the photo stays the one that was cut off.
    /// </summary>
    [TestCase("no")]
    [TestCase("breaks")]
    [TestCase("hangs")]
    public async Task WithNoYesToASecondTry_TheFirstCutOffStands(string look)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();
        var guard = new StagedGuard((number, ending) => (number, look) switch
        {
            (1, _) => Task.FromResult(true),
            (_, "no") => Task.FromResult(false),
            (_, "breaks") => throw new InvalidOperationException(),
            _ => HangAsync(ending)
        });
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var failed = Assert.CatchAsync<PhotoFailedException>(() =>
            photographer.TakeByItselfAsync(Short, Short, guard, CancellationToken.None).WaitAsync(Patience));

        Assert.That(failed!.Why, Is.EqualTo(PhotoFailure.CutOff));
        Assert.That((eye.CountOf(RequestMethods.ToolsCall), guard.Asks), Is.EqualTo((1, 1)));
    }

    /// <summary>Whoever stops it between the two tries gets that at once, and the camera isn't asked again.</summary>
    [Test]
    public async Task AStop_BetweenTheTwoTries_EndsIt()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.CutOffEveryPicture();
        using var stop = new CancellationTokenSource();
        // The look before the second try comes back with a yes only once it was stopped.
        var guard = new StagedGuard(async (number, _) =>
        {
            if (number == 2) await stop.CancelAsync();
            return true;
        });
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var began = Stopwatch.GetTimestamp();
        Assert.CatchAsync<OperationCanceledException>(() =>
            photographer.TakeByItselfAsync(Patience, Patience, guard, stop.Token).WaitAsync(Patience));

        Assert.That(Stopwatch.GetElapsedTime(began), Is.LessThan(TimeSpan.FromSeconds(3)));
        Assert.That((eye.CountOf(RequestMethods.ToolsCall), guard.Asks), Is.EqualTo((1, 1)));
    }

    /// <summary>When the last look says no, the Eye hears nothing at all, and the next photo has its turn.</summary>
    [Test]
    public async Task WhenTheLookSaysNo_TheEyeHearsNothing()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var guard = new StagedGuard((_, _) => Task.FromResult(false));
        var none = await photographer.TakeByItselfAsync(Patience, Patience, guard, CancellationToken.None);
        var heard = eye.Heard;
        var own = await photographer.TakeAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.That(none, Is.Null);
        Assert.That(heard, Is.Zero);
        Assert.That(own.Jpeg.ToArray(), Is.EqualTo(Picture));
    }

    /// <summary>Whoever stops one that still waits for its turn gets that at once.</summary>
    [Test]
    public async Task AStop_EndsTheWaitForATurn()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, StagedEye.NeverAnswerAsync);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        using var stop = new CancellationTokenSource();
        var first = photographer.TakeAsync(stop.Token);
        await UntilAsync(() => eye.CountOf(RequestMethods.ToolsCall) == 1);
        using var stopSecond = new CancellationTokenSource();
        var second = photographer.TakeByItselfAsync(Patience, Patience, new StagedGuard(), stopSecond.Token);

        var began = Stopwatch.GetTimestamp();
        await stopSecond.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => second);

        Assert.That(Stopwatch.GetElapsedTime(began), Is.LessThan(Short));
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => first);
    }

    /// <summary>
    /// While a photo by itself looks again and again for the Eye's event, nobody has the camera's turn, so a photo a
    /// person asks for comes at once.
    /// </summary>
    [Test]
    public async Task YourPhoto_DuringTheLooks_DoesNotWaitForThem()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        var limits = EventPhotoLimits.Default with
        {
            LookEvery = EventPhotoLimits.LookEveryRange.Most,
            LookFor = EventPhotoLimits.LookForRange.Most
        };
        var reads = 0;
        var unread = new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), readAtUtc: null,
            MissingTemperature.Unreadable, limits: null);
        var noEvent = HealthRead.Of(new HealthReply(OperatingState.Watching, Readiness.Ready, [], null, [],
            [DevicePart.CameraModule], SwitchState.Off, null,
            new WarmthReply(DateTimeOffset.UtcNow, [unread], camera: null)));
        var hold = new PhotoLock(noEvent, () =>
        {
            Interlocked.Increment(ref reads);
            return Task.FromResult(noEvent);
        });
        await using var byItself = EventPhotos.Start(
            (guard, stop) => photographer.TakeByItselfAsync(limits.UntilAsked, limits.Try, guard, stop),
            new OpenScreen(), hold, _ => { }, new PhotoLog(NullLogger.Instance), limits, TimeProvider.System);
        byItself.Hear(new Notice.Movement(DateTimeOffset.UtcNow,
            NoticingSensors.MotionSensor | NoticingSensors.Radar));
        await UntilAsync(() => Volatile.Read(ref reads) == 1);

        var since = Stopwatch.StartNew();
        await photographer.TakeAsync(CancellationToken.None).WaitAsync(Patience);
        var took = since.Elapsed;

        Assert.That(took, Is.LessThan(limits.LookEvery - TimeSpan.FromMilliseconds(500)));
        // The looking did go on, or theirs would have had nothing to wait for.
        await UntilAsync(() => Volatile.Read(ref reads) == 2);
        Assert.That(eye.CountOf(RequestMethods.ToolsCall), Is.EqualTo(1), "theirs alone");
    }

    /// <summary>A look that never comes back by itself.</summary>
    private static async Task<bool> HangAsync(CancellationToken ending)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, ending);
        return true;
    }

    /// <summary>Waits until this holds, and fails when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds()) await Task.Delay(TimeSpan.FromMilliseconds(10), over.Token);
    }

    /// <summary>A screen a photo could open on, and that no test here gives one.</summary>
    private sealed class OpenScreen : IPhotoScreen
    {
        /// <inheritdoc />
        public string? WhyNot() => null;

        /// <inheritdoc />
        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("No photo comes here.");

        /// <inheritdoc />
        public void ShowPeopleUnknown() => throw new InvalidOperationException("No photo is read here.");
    }
}

using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Service.Tests.Control;

namespace Nagwag.Devices.Service.Tests.FastPhotos;

/// <summary>
/// The one owner of an open camera: it opens it once, never holds it longer than it was told, and never takes back
/// that it let it go.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WatchedCameraTests
{
    /// <summary>
    /// The loop asked twice and then froze. The camera was opened once, and closes by itself with nobody's help.
    /// </summary>
    [Test]
    public async Task ALoopThatStops_LeavesNoCameraOpen()
    {
        using var rig = new WatchedRig();
        rig.Watched.Keep(rig.In(10));
        await rig.OpenAsync();
        var whileAsked = (rig.Camera.Openings, rig.Camera.Closings);

        rig.Pass(5);
        await rig.UntilNoneBecauseAsync(GapReason.CameraClosed);

        Assert.That(whileAsked, Is.EqualTo((1, 0)));
        Assert.That((rig.Camera.Openings, rig.Camera.Closings), Is.EqualTo((1, 1)));
    }

    /// <summary>Let go while it still opens, the camera is closed and gives nobody a photo.</summary>
    [Test]
    public async Task LetGoWhileItOpens_ItCloses()
    {
        using var rig = new WatchedRig();
        rig.Watched.Keep(rig.In(10));
        await ControllerRig.UntilAsync(() => rig.Camera.Openings == 1, "the opening");

        rig.Watched.LetGo(LetGoWhy.State);

        await rig.UntilNoneBecauseAsync(GapReason.CameraClosed);
        await ControllerRig.UntilAsync(() => rig.Camera.Closings == 1, "the closing");
    }

    /// <summary>
    /// The camera never heard that it was let go. Whatever is asked after that doesn't reach it either, so it falls
    /// silent for it and it closes by itself.
    /// </summary>
    [Test]
    public async Task ALostLetGo_IsNeverTakenBack()
    {
        var deaf = new DeafCamera();
        using var rig = new WatchedRig(deaf);
        rig.Watched.Keep(rig.In(10));
        await ControllerRig.UntilAsync(() => deaf.Words == 1, "the word that follows an opening");
        rig.Watched.Keep(rig.In(10));
        var before = deaf.Words;

        rig.Watched.LetGo(LetGoWhy.Asked);
        rig.Watched.Keep(rig.In(10));

        Assert.That((before, deaf.Words), Is.EqualTo((2, 2)));
        Assert.That(rig.Watched.WhyNone, Is.EqualTo(GapReason.CameraClosed));
        await ControllerRig.UntilAsync(() => deaf.LetGoes == 1, "the let-go");
    }

    /// <summary>
    /// A watch asked for again while the camera still opens keeps the opening going, and the camera then stays until
    /// that newest moment. Not asked for again, the opening is called off ten seconds after the last time.
    /// </summary>
    [TestCase(1)]
    [TestCase(10)]
    public async Task AnOpening_FollowsTheNewestWord(int thenPasses)
    {
        var opening = new TaskCompletionSource();
        var deaf = new DeafCamera(opening.Task);
        using var rig = new WatchedRig(deaf);
        rig.Watched.Keep(rig.In(10));
        await ControllerRig.UntilAsync(() => deaf.Openings == 1, "the opening");
        rig.Pass(9);
        rig.Watched.Keep(rig.In(10));
        rig.Pass(thenPasses);

        if (thenPasses == 10)
        {
            await ControllerRig.UntilAsync(() => deaf.IsCalledOff, "the opening called off");
            opening.SetResult();
            return;
        }

        Assert.That(deaf.IsCalledOff, Is.False);
        opening.SetResult();
        await ControllerRig.UntilAsync(() => deaf.Words == 1, "the word that follows an opening");
        Assert.That(deaf.HeldUntil.FindTimeLeft(rig.Clock), Is.EqualTo(TimeSpan.FromSeconds(9)));
    }

    /// <summary>Let go just as it opened, too late to call the opening off, it is closed all the same.</summary>
    [Test]
    public async Task LetGoJustAsItOpened_ItIsClosed()
    {
        var opening = new TaskCompletionSource();
        var deaf = new DeafCamera(opening.Task);
        using var rig = new WatchedRig(deaf);
        rig.Watched.Keep(rig.In(10));
        await ControllerRig.UntilAsync(() => deaf.Openings == 1, "the opening");
        Assert.That(rig.Watched.WhyNone, Is.EqualTo(GapReason.CameraOpening), "an opening was taken for a fault");

        rig.Watched.LetGo(LetGoWhy.State);
        opening.SetResult();

        await ControllerRig.UntilAsync(() => deaf.LetGoes == 1, "the let-go");
    }

    /// <summary>
    /// Somebody else has the camera open. That one keeps it, this one is told once in the log and rests ten seconds
    /// between its tries.
    /// </summary>
    [Test]
    public async Task ASecondOwner_IsRefused_AndToldOnce()
    {
        using var rig = new WatchedRig();
        var opening = rig.Camera.OpenAsync(rig.In(60), CancellationToken.None);
        rig.Pass(0.5);
        var other = await opening;

        for (var tries = 0; tries < 2; tries++)
        {
            rig.Watched.Keep(rig.In(10));
            await rig.UntilNoneBecauseAsync(GapReason.CameraFailed);
            await ControllerRig.UntilAsync(() => rig.Log.Lines.Count == 1, "the line in the log");
            for (var second = 0; second < 10; second++)
            {
                other.HoldOn(rig.In(60));
                rig.Pass(1);
            }
        }

        Assert.That((rig.Camera.Openings, rig.Camera.Closings), Is.EqualTo((1, 0)));
        Assert.That(rig.Log.Lines.Single().Text,
            Does.StartWith("Opening, holding or closing the camera for a watch broke with no part at fault"));
    }

    /// <summary>
    /// Wanted again while it still rests after its last closing, the camera stays closed. The log says so once, as
    /// information and with the time left, and the camera opens as soon as the rest is over.
    /// </summary>
    [Test]
    public async Task WantedWhileItRests_TheLogSaysSoOnce()
    {
        using var rig = new WatchedRig();
        await rig.OpenAsync();
        rig.Watched.LetGo(LetGoWhy.Asked);

        await ControllerRig.UntilAsync(() =>
        {
            rig.Watched.Keep(rig.In(10));
            return rig.Log.Lines.Count > 0;
        }, "the line in the log");
        rig.Pass(4);
        rig.Watched.Keep(rig.In(10));
        var whileItRests = rig.Camera.Openings;
        rig.Pass(1);
        await rig.OpenAsync();

        var line = rig.Log.Lines.Single();
        Assert.That(line.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(line.Text, Does.Contain("its rest ends in 5 s").And.Contain("no half-second photos"));
        Assert.That((whileItRests, rig.Camera.Openings), Is.EqualTo((1, 2)));
    }

    /// <summary>A camera that gets too warm closes itself, says so, and isn't opened while it is.</summary>
    [Test]
    public async Task TooWarm_ItCloses_AndStaysClosed()
    {
        using var rig = new WatchedRig();
        await rig.OpenAsync();

        rig.Camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated));
        rig.Pass(0.5);
        await rig.UntilNoneBecauseAsync(GapReason.Heat);
        rig.Pass(60);
        rig.Watched.Keep(rig.In(10));
        await rig.UntilNoneBecauseAsync(GapReason.CameraFailed);

        Assert.That((rig.Camera.Openings, rig.Camera.Closings), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// A camera that opens at once, or when this has ended whoever calls it off, gives no photo and never hears that it
    /// is let go.
    /// </summary>
    private sealed class DeafCamera(Task? opening = null) : IStaysOpen, IOpenCamera
    {
        private int _openings;
        private int _words;
        private int _letGoes;
        private CancellationToken _callOff;

        /// <summary>Whether its opening was called off, which it doesn't listen to.</summary>
        public bool IsCalledOff => _callOff.IsCancellationRequested;

        /// <summary>The moment it was last told to stay open until.</summary>
        public SteadyMoment HeldUntil { get; private set; }

        /// <summary>How often somebody began to open it.</summary>
        public int Openings => Volatile.Read(ref _openings);

        /// <summary>How often somebody said to hold on.</summary>
        public int Words => Volatile.Read(ref _words);

        /// <summary>How often somebody let it go.</summary>
        public int LetGoes => Volatile.Read(ref _letGoes);

        /// <inheritdoc />
        public bool CanStayOpen => true;

        /// <inheritdoc />
        public Task<OpenCameraEnd> Ended { get; } = new TaskCompletionSource<OpenCameraEnd>().Task;

        /// <inheritdoc />
        public async Task<IOpenCamera> OpenAsync(SteadyMoment until, CancellationToken cancellationToken)
        {
            _callOff = cancellationToken;
            Interlocked.Increment(ref _openings);
            await (opening ?? Task.CompletedTask);
            return this;
        }

        /// <inheritdoc />
        public bool HoldOn(SteadyMoment until)
        {
            HeldUntil = until;
            Interlocked.Increment(ref _words);
            return true;
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<CameraFrame> ReadPicturesAsync(
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Ended.WaitAsync(cancellationToken);
            yield break;
        }

        /// <inheritdoc />
        public Task<OpenCameraEnd> LetGoAsync(LetGoWhy why)
        {
            Interlocked.Increment(ref _letGoes);
            return Ended;
        }
    }
}

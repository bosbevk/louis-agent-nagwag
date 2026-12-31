using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Frames.Strip;

/// <summary>The turn that puts strips on, over a painter the test plays, on a clock the test moves.</summary>
internal sealed class FrameStripRig
{
    /// <summary>Longer than anything here takes in real time.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>How long a painter holds on when nobody lets it go, far longer than any wait here.</summary>
    public static readonly TimeSpan Hold = TimeSpan.FromMinutes(5);

    /// <summary>Long enough in real time to see that a call still waits.</summary>
    private static readonly TimeSpan AMoment = TimeSpan.FromMilliseconds(100);

    private static readonly DateTimeOffset Taken = new(2026, 12, 24, 12, 35, 59, TimeSpan.Zero);

    /// <summary>
    /// The turn, over this painter, with a log that keeps its lines and the clock the test moves unless others are
    /// given.
    /// </summary>
    public FrameStripRig(
        Func<CancellationToken, PaintedStrip> paint,
        Func<DateTimeOffset, StripWords>? words = null,
        ILogger<FrameStrip>? log = null,
        TaskScheduler? scheduler = null,
        TimeProvider? clock = null)
    {
        Painter = new StandInPainter(paint);
        Strip = new FrameStrip(
            Painter, words ?? (taken => new StripWords($"{taken:O}", true)), StripLimits.Default, clock ?? Clock,
            log ?? Log)
        {
            Scheduler = scheduler ?? TaskScheduler.Default
        };
    }

    /// <summary>The painter the test plays.</summary>
    public StandInPainter Painter { get; }

    /// <summary>What the tests are about.</summary>
    public FrameStrip Strip { get; }

    /// <summary>The clock, which stands still until the test moves it.</summary>
    public DeadlineClock Clock { get; } = new(Taken);

    /// <summary>What was logged.</summary>
    public RecordingLogger<FrameStrip> Log { get; } = new();

    /// <summary>A photo with its strip, as the painter gives it.</summary>
    public static PaintedStrip Painted { get; } = new(new byte[] { 0xFF, 0xD8, 7, 7, 0xFF, 0xD9 }, 61, 1296);

    /// <summary>
    /// The strip of a device that doesn't know its time zone, for a test about something else: every photo comes as it
    /// was.
    /// </summary>
    public static FrameStrip CreateWordless() =>
        new(new StandInPainter(_ => Painted), words: null, StripLimits.Default, TimeProvider.System,
            NullLogger<FrameStrip>.Instance);

    /// <summary>A photo of this many bytes, with a reading of its own.</summary>
    public static CameraFrame Photo(int bytes = 5) =>
        new(new byte[bytes], Taken, new PictureReading(2.6, FocusResult.Found, 9672));

    /// <summary>
    /// Asks for a strip, for a call that came in just now unless told when, and fails rather than hang when nothing
    /// comes.
    /// </summary>
    public Task<FrameWithStrip> PutOnAsync(
        CameraFrame photo, CancellationToken token = default, long? calledAt = null) =>
        Strip.PutOnAsync(photo, calledAt ?? Strip.NoteCall(), token).WaitAsync(Patience, CancellationToken.None);

    /// <summary>Asks for the strip of a photo nobody waits for.</summary>
    public Task<FrameWithStrip> PutOnIfFreeAsync(CameraFrame photo) =>
        Strip.PutOnIfFreeAsync(photo, Strip.NoteCall(), CancellationToken.None).WaitAsync(Patience);

    /// <summary>
    /// Moves the clock to the end of the wait of a photo whose drawing has begun, two seconds unless told otherwise,
    /// and sees that it comes then and no sooner.
    /// </summary>
    public async Task<TPhoto> RunOutOfTimeAsync<TPhoto>(Task<TPhoto> waiting, TimeSpan? drawingMayTake = null)
    {
        await Painter.WaitUntilBegunAsync().ConfigureAwait(false);
        var limit = drawingMayTake ?? TimeSpan.FromSeconds(2);
        await UntilAsync(() => Clock.CountSet(limit) > 0, "no limit was set").ConfigureAwait(false);

        Clock.Advance(limit - TimeSpan.FromMilliseconds(1));
        await Task.Delay(AMoment).ConfigureAwait(false);
        Assert.That(waiting.IsCompleted, Is.False, "the photo came before its time was over");

        Clock.Advance(TimeSpan.FromMilliseconds(1));
        return await waiting.ConfigureAwait(false);
    }

    /// <summary>
    /// Asks until a photo has its strip, since the turn is given back a moment after the painter ends.
    /// </summary>
    public async Task<FrameWithStrip> UntilOneHasItsStripAsync()
    {
        FrameWithStrip? last = null;
        var since = Stopwatch.GetTimestamp();
        while (last is not { HasStrip: true } && Stopwatch.GetElapsedTime(since) < Patience)
        {
            last = await PutOnAsync(Photo()).ConfigureAwait(false);
            await Task.Yield();
        }

        Assert.That(last?.HasStrip, Is.True, "the turn never came back");
        return last!;
    }

    /// <summary>Waits until this holds, and fails with these words when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds, string otherwise)
    {
        var since = Stopwatch.GetTimestamp();
        while (!holds() && Stopwatch.GetElapsedTime(since) < Patience)
            await Task.Delay(1).ConfigureAwait(false);

        Assert.That(holds(), Is.True, otherwise);
    }
}

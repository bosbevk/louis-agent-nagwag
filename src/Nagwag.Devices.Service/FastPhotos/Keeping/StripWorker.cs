using System.Threading.Channels;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Warming;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Messages.Strip;
using Nagwag.Devices.Service.Messages.Strip.Holes;

namespace Nagwag.Devices.Service.FastPhotos.Keeping;

/// <summary>
/// Draws the strips under a watch's photos, one after another, beside the camera, so a slow drawing never holds up the
/// next photo. It shares the one turn with every other photo's strip, and lets a caller's photo go first.
/// </summary>
internal sealed class StripWorker(
    KeptPictures kept,
    FrameStrip strip,
    StripWarmUp warmUp,
    StartupSignal signal,
    TimeProvider clock,
    ILogger<StripWorker> logger) : BackgroundService
{
    // One wake waits at most, since one is enough for any number of photos.
    private readonly Channel<bool> _wakes = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private long _drawn;

    /// <summary>How long it waits before it tries a photo again whose turn another one had.</summary>
    public static TimeSpan PauseWhileBusy { get; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Says that a photo waits for its strip.</summary>
    public void Wake() => _wakes.Writer.TryWrite(true);

    /// <summary>
    /// Warms the drawing up once the service has started, then draws whatever waits each time it is woken, until the
    /// service stops.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await signal.WaitUntilOpenAsync(stoppingToken);
            await warmUp.WarmAsync(() => _wakes.Reader.TryPeek(out _), stoppingToken);
            await foreach (var _ in _wakes.Reader.ReadAllAsync(stoppingToken))
                while (kept.TryTakeForStrip(out var number, out var frame))
                    await DrawAsync(number, frame, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service's stop, which is no failure.
        }
    }

    /// <summary>
    /// Draws one photo's strip and hands the photo back, however that ends, since readers wait for it.
    /// </summary>
    private async Task DrawAsync(KeptNumber number, CameraFrame frame, CancellationToken stoppingToken)
    {
        var begun = strip.NoteCall();
        FrameWithStrip drawn;
        try
        {
            drawn = await strip.PutOnIfFreeAsync(frame, begun, stoppingToken);
        }
        catch (Exception)
        {
            // Only the service's stop ends a drawing so, and nobody may wait for this photo any more.
            kept.NoteStripFailed(number);
            throw;
        }

        kept.FinishStrip(number, drawn);
        if (drawn.HasStrip) _drawn++;

        // It would be handed the same photo again at once, and ask as fast as the computer can.
        if (drawn.WasTurnTaken) await Task.Delay(PauseWhileBusy, clock, stoppingToken);
        else TellHowLong(clock.GetElapsedTime(begun));
    }

    /// <summary>Tells how long this one took, two a second, so only a log set to show such lines has them.</summary>
    private void TellHowLong(TimeSpan took)
    {
        var strips = new WatchStripTookHoles((long)took.TotalMilliseconds, _drawn, kept.LostToStrips);
        logger.LogDebug("{Strip}", MessageText.Format(StripMessage.WatchStripTook, strips));
    }
}

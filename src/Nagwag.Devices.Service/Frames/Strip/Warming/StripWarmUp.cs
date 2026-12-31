using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Messages.Strip;
using Nagwag.Devices.Service.Messages.Strip.Holes;

namespace Nagwag.Devices.Service.Frames.Strip.Warming;

/// <summary>
/// Draws strips under a made-up picture before the first real photo comes, since a program's first drawings take
/// several times as long as its later ones. Nobody gets such a picture, and only how long each took is told.
/// </summary>
internal sealed class StripWarmUp(
    IStripPainter painter, int width, int height, TimeProvider clock, ILogger<StripWarmUp> logger)
{
    /// <summary>The most pictures it draws.</summary>
    public const int MostDrawings = 5;

    /// <summary>The longest it lasts. A drawing still going then is told to stop and isn't waited for.</summary>
    public static TimeSpan Longest { get; } = TimeSpan.FromSeconds(10);

    /// <summary>A drawing that took at least this share of the one before is as fast as they get.</summary>
    private const double SteadyShare = 0.75;

    /// <summary>
    /// Draws until the drawings are as fast as they get, or a real photo waits. Only a cancelled call throws.
    /// </summary>
    public async Task WarmAsync(Func<bool> isPhotoWaiting, CancellationToken cancellationToken)
    {
        using var overdue = new CancellationTokenSource(Longest, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, overdue.Token);
        var untilEnded = either.Token;
        try
        {
            // On a thread of its own and with a painter of its own, so no caller's photo ever waits for it.
            var drawing = Task.Factory.StartNew(() => DrawAll(isPhotoWaiting, untilEnded), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            TellHowItWent(await drawing.WaitAsync(untilEnded));
        }
        catch (Exception failure)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var failed = new WarmUpFailedHoles(failure.GetType().Name);
            logger.LogWarning("{Strip}", MessageText.Format(StripMessage.WarmUpFailed, failed));
        }
    }

    /// <summary>Draws one picture after another, throws each away and gives how long each took.</summary>
    private List<TimeSpan> DrawAll(Func<bool> isPhotoWaiting, CancellationToken untilEnded)
    {
        var photo = MadeUpPhoto.Make(width, height);
        var words = new StripLabel(TimeZoneInfo.Utc, isPretend: true).WordsFor(DateTimeOffset.UnixEpoch);
        List<TimeSpan> took = [];
        while (took.Count < MostDrawings && !IsSteady(took) && !isPhotoWaiting())
        {
            var begun = clock.GetTimestamp();
            _ = painter.Paint(photo, words, untilEnded);
            took.Add(clock.GetElapsedTime(begun));
        }

        return took;
    }

    /// <summary>Whether the last drawing was hardly faster than the one before it.</summary>
    private static bool IsSteady(List<TimeSpan> took) =>
        took is [.., var before, var last] && last >= before * SteadyShare;

    /// <summary>Tells how long the first and the last took, unless a real photo came before any was drawn.</summary>
    private void TellHowItWent(List<TimeSpan> took)
    {
        if (took is not [var first, ..]) return;

        var warmedUp = new WarmedUpHoles(took.Count, (long)first.TotalMilliseconds, (long)took[^1].TotalMilliseconds);
        logger.LogInformation("{Strip}", MessageText.Format(StripMessage.WarmedUp, warmedUp));
    }
}

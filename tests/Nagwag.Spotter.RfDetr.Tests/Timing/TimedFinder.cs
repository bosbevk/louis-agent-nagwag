using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Spotter.RfDetr.Tests.Timing;

/// <summary>A finder that finds nobody, and takes as long for a look as the test says.</summary>
/// <param name="clock">The clock its looks take their time on.</param>
/// <param name="takes">How long the look at this photo takes, by the photo's number.</param>
internal sealed class TimedFinder(SkippingClock clock, Func<long, TimeSpan> takes) : ISpotter, IAsyncDisposable
{
    /// <summary>Whether it was let go.</summary>
    public bool IsLetGo { get; private set; }

    /// <summary>What it throws in place of an answer; none when it answers.</summary>
    public Exception? Fault { get; init; }

    /// <inheritdoc />
    public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        if (Fault is not null) return Task.FromException<SpotterAnswer>(Fault);

        clock.Advance(takes(photo.Number));
        return Task.FromResult<SpotterAnswer>(new Spotted(photo.Number, null, [], false, photo.Care, []));
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        IsLetGo = true;
        return ValueTask.CompletedTask;
    }
}

using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Spotter.RfDetr.Tests.Timing;

/// <summary>A clock on which every pause is over at once, with its time passed.</summary>
internal sealed class SkippingClock : FakeTimeProvider
{
    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        Advance(dueTime);
        return timer;
    }
}

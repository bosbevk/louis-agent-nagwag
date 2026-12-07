using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The test's clock, broken for one length of wait: it throws its own failure when asked for a timer that long, and
/// makes every other timer as the fake clock does.
/// </summary>
internal sealed class BrokenClock(TimeSpan brokenFor) : FakeTimeProvider(ControllerRig.NineAtNight)
{
    /// <summary>The failure the clock throws, so a test can tell it from any other.</summary>
    public InvalidOperationException Failure { get; } = new("the clock can't make this timer");

    /// <summary>Throws for a timer of the broken length, and makes any other.</summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        dueTime == brokenFor ? throw Failure : base.CreateTimer(callback, state, dueTime, period);
}

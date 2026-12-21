using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Presence.Radar.Loop;

/// <summary>
/// How long to wait before the radar's lost link is opened again: the first delay after a link that carried frames,
/// then twice the last wait after each loss in a row, up to the longest.
/// </summary>
/// <remarks>
/// Retry with exponential backoff: a radar that is unplugged or broken is tried less and less often, so its port is
/// never hammered, while a short drop, the usual loss, is tried again soon.
/// </remarks>
internal sealed class ReopenBackoff(PresenceLimits limits)
{
    private const int Growth = 2;

    // The last wait given since the link last carried a frame; none before the first.
    private TimeSpan? _last;

    /// <summary>The wait before the next try, which makes the one after it longer.</summary>
    public TimeSpan TakeDelay()
    {
        var delay = _last is { } last ? Grown(last) : limits.ReopenFirstDelay;
        _last = delay;
        return delay;
    }

    /// <summary>Starts the waits again from the first, once the link has carried a frame.</summary>
    public void Reset() => _last = null;

    /// <summary>Twice the last wait, never past the longest, capped before it grows so it never overflows.</summary>
    private TimeSpan Grown(TimeSpan last) =>
        last > limits.ReopenMaxDelay / Growth ? limits.ReopenMaxDelay : last * Growth;
}

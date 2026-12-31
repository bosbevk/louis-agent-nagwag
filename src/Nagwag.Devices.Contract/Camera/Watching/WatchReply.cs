using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Camera.Watching;

/// <summary>
/// What the Eye answers a program that asks for a watch: what it may have of the camera, why that isn't everything, and
/// since when that is so.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WatchReply
{
    /// <summary>An answer. Anything but open needs its reason, and open has none; the rest is refused.</summary>
    public WatchReply(WatchState state, WatchReason? reason, DateTimeOffset sinceUtc)
    {
        if (state is WatchState.Open == reason.HasValue)
            throw new ArgumentException(null, nameof(reason));

        State = state;
        Reason = reason;
        SinceUtc = sinceUtc;
    }

    /// <summary>What the watch may have of the camera.</summary>
    public WatchState State { get; }

    /// <summary>Why that isn't an open camera; none when it is.</summary>
    public WatchReason? Reason { get; }

    /// <summary>
    /// The Eye's time of day as this state, for this reason, began. That clock can be set meanwhile, so the time until
    /// now is no measure of how long it has been so.
    /// </summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset SinceUtc { get; }
}

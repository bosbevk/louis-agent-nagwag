using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking.Missing;

/// <summary>
/// A movement that began and ended while the Eye couldn't be heard. No answer tells of it any more, but the Eye keeps
/// its newest event, and that is owed a look.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
internal static class UnheardMovement
{
    /// <summary>
    /// Once the Eye answers again after a silence, asks it for its newest event, and has a look follow at once when
    /// that is one nobody heard of. An Eye that doesn't say is asked again after the next thing it is heard to say.
    /// </summary>
    public static async Task FindAsync(AwakeParts parts, VisitBook visit, TimeProvider clock, CancellationToken stop)
    {
        // What moves now gets its look anyway, and so does a movement that waits already.
        if (!visit.MayHaveMissed || !parts.CanLook || !parts.Hold.CanEverAsk || visit.HasMoved) return;

        var (isKnown, found) = await parts.Hold.FindNewEventAsync(stop);
        if (isKnown) visit.MayHaveMissed = false;
        if (found is null) return;

        var by = found.NoticedBy.Aggregate(NoticingSensors.None, (all, part) => all | SensorOf(part));
        var now = clock.GetUtcNow();
        // The Eye has a clock of its own, which may be a little ahead of this one.
        var at = found.NoticedAtUtc < now ? found.NoticedAtUtc : now;
        visit.Missed.Note(new Moved(at, by), NoLook.EyeAway, wakesTheAi: false);
        visit.LookByItself(now, TimeSpan.Zero);
    }

    /// <summary>The sensor this part of the Eye is; none for any other part.</summary>
    private static NoticingSensors SensorOf(DevicePart part) => part switch
    {
        DevicePart.HeatSensor => NoticingSensors.MotionSensor,
        DevicePart.Radar => NoticingSensors.Radar,
        _ => NoticingSensors.None
    };
}

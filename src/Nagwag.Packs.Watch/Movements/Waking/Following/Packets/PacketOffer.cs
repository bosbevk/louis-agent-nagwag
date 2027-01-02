using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>An ordinary look's still that a burst may follow, with all the burst goes by.</summary>
/// <param name="First">The still.</param>
/// <param name="Stills">The burst's own stills, which a look during it takes, and can stop.</param>
/// <param name="MovementAt">When the movement began that the look was for.</param>
/// <param name="EventAt">When the look began, by the steady clock.</param>
/// <param name="SensorsQuiet">Whether the sensors died down since then.</param>
/// <param name="Sensors">What they say now, also after they died down in between; none while nobody knows.</param>
/// <param name="Quiet">The person asks for quiet.</param>
/// <param name="QuietChanges">How often quiet was asked for or lifted right before the look began.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PacketOffer(EyePhoto First, BurstStills Stills, DateTimeOffset MovementAt, long EventAt,
    Func<bool> SensorsQuiet, Func<SensorsNow?> Sensors, CancellationToken Quiet, int QuietChanges)
{
    /// <summary>
    /// Who is there in the visit the burst begins in, which all its packets count for; none where no person finder
    /// looks.
    /// </summary>
    public VisitVerdicts? Visit { get; init; }

    /// <summary>Whether something outside the burst ended it, so another may take its place.</summary>
    public bool IsCalledOff() => Quiet.IsCancellationRequested || Stills.StoppedFor is not null;

    /// <summary>Whether a sensor notices something now.</summary>
    public bool SensorsNotice() => Sensors() is SensorsNow.Notices;

    /// <summary>
    /// Whether every sensor is heard and none notices anything. One that can't be heard never counts as that.
    /// </summary>
    public bool SensorsSaySoNobodyMoves() => Sensors() is SensorsNow.Nothing;
}

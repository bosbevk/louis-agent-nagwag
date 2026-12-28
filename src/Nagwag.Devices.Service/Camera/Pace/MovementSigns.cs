using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Camera.Pace;

/// <summary>
/// The signs of a movement in the sensors' readings, whoever reads them. It tells the callers' pace each time one says
/// that a movement begins or that its picture is due.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class MovementSigns(CallersPace pace, TimeProvider clock)
{
    /// <summary>
    /// How far apart the two sensors may notice something and still mean one movement. A movement is over once neither
    /// has noticed anything for as long.
    /// </summary>
    private static readonly TimeSpan Together = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();
    private long? _radarAt;
    private long? _heatAt;
    private bool _bothNoticed;

    /// <summary>
    /// Reads the halves of one reading that count, before anybody is told what they say.
    /// </summary>
    public void Read(PresenceReply kept)
    {
        if (SaysAPictureIsDue(kept.Radar is { Detected: true }, kept.Heat is { Detected: true }))
            pace.Quicken();
    }

    /// <summary>
    /// Whether what the radar and the heat sensor notice begins a movement, is noticed by both, or is somebody both
    /// noticed whom the radar still sees.
    /// </summary>
    private bool SaysAPictureIsDue(bool byRadar, bool byHeat)
    {
        if (!byRadar && !byHeat) return false;

        lock (_gate)
        {
            var begins = !IsRecent(_radarAt) && !IsRecent(_heatAt);
            if (begins) _bothNoticed = false;

            var now = clock.GetTimestamp();
            if (byRadar) _radarAt = now;
            if (byHeat) _heatAt = now;

            var together = IsRecent(_radarAt) && IsRecent(_heatAt);
            _bothNoticed |= together;

            // One sensor that says yes for hours may be a loose wire, so alone it only begins a movement. The heat
            // sensor feels nobody who stands still, so once both noticed somebody the radar alone goes on for them.
            return begins || together || (_bothNoticed && byRadar);
        }
    }

    /// <summary>Whether a sensor noticed something at this moment or not long before now.</summary>
    private bool IsRecent(long? noticedAt) => noticedAt is { } at && clock.GetElapsedTime(at) <= Together;
}

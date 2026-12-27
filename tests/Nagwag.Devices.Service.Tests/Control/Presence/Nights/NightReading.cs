using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// One reading of a made-up night: what the sensors that count say, whether the Eye has failed, and how far the clock
/// was set back just before it.
/// </summary>
internal sealed record NightReading(PresenceReply Kept, bool HasFailed, TimeSpan SetBack)
{
    /// <summary>Whether the check of its parts still runs, so an Eye that has just mended is still in Boot.</summary>
    public bool IsBeingChecked { get; init; }

    /// <summary>Whether the radar counts, so its nobody is really nobody.</summary>
    public bool RadarCounts => Kept.Radar is not null;

    /// <summary>Whether a sensor that counts senses somebody.</summary>
    public bool SensesSomebody => Kept.Radar is { Detected: true } || Kept.Heat is { Detected: true };

    /// <summary>Whether the clock was set back just before it.</summary>
    public bool IsAfterASetBack => SetBack > TimeSpan.Zero;
}

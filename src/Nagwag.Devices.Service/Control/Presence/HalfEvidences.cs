using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>What each half of a kept presence reading said, for the line a presence change writes.</summary>
public static class HalfEvidences
{
    /// <summary>What the radar said, or not counted when its half wasn't kept.</summary>
    public static HalfEvidence Of(RadarReading? radar) => Of(radar?.Detected);

    /// <summary>What the heat sensor said, or not counted when its half wasn't kept.</summary>
    public static HalfEvidence Of(HeatReading? heat) => Of(heat?.Detected);

    /// <summary>What a half said, from whether it sensed someone, or not counted when it said nothing.</summary>
    private static HalfEvidence Of(bool? detected) => detected switch
    {
        true => HalfEvidence.Seen,
        false => HalfEvidence.NotSeen,
        null => HalfEvidence.NotCounted
    };
}

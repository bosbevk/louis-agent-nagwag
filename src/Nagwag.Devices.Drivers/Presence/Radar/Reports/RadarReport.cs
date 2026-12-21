namespace Nagwag.Devices.Drivers.Presence.Radar.Reports;

/// <summary>
/// One report the radar sent, checked whole: what it sees, how far the moving and the still target are with their
/// energies, and the distance it detects at.
/// </summary>
/// <param name="TargetState">What the radar says it sees.</param>
/// <param name="MovingCentimetres">How far the moving target is.</param>
/// <param name="MovingEnergy">How strong the moving target's echo is, 0 to 100.</param>
/// <param name="StillCentimetres">How far the still target is.</param>
/// <param name="StillEnergy">How strong the still target's echo is, 0 to 100.</param>
/// <param name="DetectionCentimetres">The distance the radar detects at.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RadarReport(
    RadarTargetState TargetState,
    int MovingCentimetres,
    int MovingEnergy,
    int StillCentimetres,
    int StillEnergy,
    int DetectionCentimetres)
{
    private const double CentimetresPerMetre = 100;

    /// <summary>Whether the radar is watching the room, not busy with its own noise detection.</summary>
    public bool IsOk => TargetState <= RadarTargetState.MovingAndStill;

    /// <summary>Whether the radar sees someone, moving or still.</summary>
    public bool SeesSomeone => TargetState is RadarTargetState.Moving or RadarTargetState.Still
        or RadarTargetState.MovingAndStill;

    /// <summary>The distance the radar detects at, in metres; a measured distance, even 0.</summary>
    public double DetectionMetres => DetectionCentimetres / CentimetresPerMetre;
}

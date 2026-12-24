namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>The real part a bench case drives, which its fixture names so the gate can judge it.</summary>
public enum BenchPart
{
    /// <summary>The Eye's camera.</summary>
    Camera,

    /// <summary>The two presence sensors, the PIR and the radar.</summary>
    Presence
}

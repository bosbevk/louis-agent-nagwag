namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>How far a round of the heat watch gets before it hangs for good.</summary>
public enum StuckRound
{
    /// <summary>It hangs before it has read the Pi's chip.</summary>
    BeforeItsReading,

    /// <summary>It hangs once it has told of the Pi's chip, over the rest of what a round does.</summary>
    AfterItsReading
}

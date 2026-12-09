namespace Nagwag.Devices.Emulators.Lights;

/// <summary>Each call the pretend lights answer that a test can hold or fail; the inhibit is never one.</summary>
public enum LightsCall
{
    /// <summary>A switch of the output.</summary>
    Switch,

    /// <summary>The read-back of the output.</summary>
    ReadOutput,

    /// <summary>The read of the current and the board's temperature.</summary>
    Read
}

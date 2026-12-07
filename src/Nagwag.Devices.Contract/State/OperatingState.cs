using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.State;

/// <summary>
/// The camera's nine operating states, as Rev L names them, each with the name it travels by. The camera keeps its
/// own state; the siren's board keeps the farm's armed state, which is none of these.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public enum OperatingState
{
    /// <summary>Starting up: the camera checks its parts and moves nothing until they answer.</summary>
    [WireName("boot")] Boot,

    /// <summary>Waiting for something to happen, sweeping its view when it pans.</summary>
    [WireName("watching")] Watching,

    /// <summary>A sensor woke it: it pauses and looks at the event that drives it.</summary>
    [WireName("detection")] Detection,

    /// <summary>The event was accepted for a closer look, and the camera checks whether it is real.</summary>
    [WireName("verification")] Verification,

    /// <summary>The event was confirmed, and the camera follows its target.</summary>
    [WireName("tracking")] Tracking,

    /// <summary>The target came close enough to be spoken to.</summary>
    [WireName("interaction")] Interaction,

    /// <summary>
    /// A danger was confirmed, or an authorised person asked for alert mode, and it holds until cleared.
    /// </summary>
    [WireName("alert")] Alert,

    /// <summary>The event is over: the camera holds its view for a while, then returns to straight ahead.</summary>
    [WireName("recovery")] Recovery,

    /// <summary>A part it needs has failed: it holds the head still and keeps sensing with what still works.</summary>
    [WireName("fault")] Fault
}

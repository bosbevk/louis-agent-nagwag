using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Service.Control.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// One thing for the camera's controller to read, by where it came from. What the controller's own work made carries
/// the ticket of the state that made it; what the board and the health register say carries none.
/// </summary>
/// <remarks>
/// A closed set of records, one per source, so the controller reads each by its shape and a source can't send a
/// ticket it shouldn't have. A stamped input is a fencing token: it may change the camera only in the state that
/// authorised the work which made it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public abstract record ControlInput
{
    /// <summary>Only the records below are inputs.</summary>
    private ControlInput()
    {
    }

    /// <summary>
    /// An input the controller's own work made, such as Boot's check or Recovery's clock, in the state it was made in.
    /// </summary>
    public sealed record Made(StateInput Input, StateTicket Ticket) : ControlInput;

    /// <summary>
    /// A change the presence sensors' readings made, in the state they were taken in, with what the reading that made
    /// it noticed, and when.
    /// </summary>
    public sealed record Sensed(PresenceChange Change, StateTicket Ticket, Sighting Sighting) : ControlInput;

    /// <summary>An outcome or an alert control from the event flow.</summary>
    public sealed record FromFlow(FlowInput Input) : ControlInput;

    /// <summary>The device's readiness changed.</summary>
    public sealed record HealthChanged(HealthRegister.ReadinessReport Report) : ControlInput;
}

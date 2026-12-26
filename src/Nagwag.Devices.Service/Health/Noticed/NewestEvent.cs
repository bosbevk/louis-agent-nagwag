using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.Health.Noticed;

/// <summary>
/// Holds the newest event the camera opened, for the health page to read, and nothing of the ones before it. It is
/// empty until the first one, and again after a restart.
/// </summary>
public sealed class NewestEvent
{
    // One finished record, swapped whole: the event ledger alone writes it, and a reader on another thread always sees
    // an event with its own time and sensors.
    private volatile NoticedEvent? _newest;

    /// <summary>Puts a newly opened event in the place of the one before it.</summary>
    public void Open(NoticedEvent noticed) => _newest = noticed;

    /// <summary>Hears which event drives the camera from now on, or that none does.</summary>
    public void Drive(DeviceEventId? driving)
    {
        if (_newest is { } newest)
            _newest = newest with { IsDriving = newest.EventId == driving };
    }

    /// <summary>The newest event as it stands in this state, or nothing before the first.</summary>
    public NoticedEvent? In(OperatingState state)
    {
        // The state changes a moment before the ledger hears of it, so the ledger's yes counts only in a state an event
        // can drive in.
        return _newest is { } newest
            ? newest with { IsDriving = newest.IsDriving && DrivingStates.Includes(state) }
            : null;
    }
}

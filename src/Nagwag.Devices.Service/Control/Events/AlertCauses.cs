using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// The open reasons for the camera to be in Alert: one for each event whose danger was confirmed, and one for each
/// authorised request. The first danger is the alert's focus until its cause ends; a request is a cause but never
/// the focus, since it names no event to look at.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class AlertCauses
{
    // The dangers in the order they came, so the oldest left is the focus.
    private readonly List<DeviceEventId> _dangers = [];
    private readonly HashSet<AlertRequestId> _requests = [];

    /// <summary>The event the alert looks at, or none while only requests are open.</summary>
    public DeviceEventId? Focus => _dangers.Count == 0 ? null : _dangers[0];

    /// <summary>How many causes are open.</summary>
    public int Count => _dangers.Count + _requests.Count;

    /// <summary>Whether this event's danger is an open cause.</summary>
    public bool Holds(DeviceEventId danger) => _dangers.Contains(danger);

    /// <summary>Whether this request is an open cause.</summary>
    public bool Holds(AlertRequestId request) => _requests.Contains(request);

    /// <summary>Adds an event's danger after any already open; one already open stays one cause.</summary>
    public void AddDanger(DeviceEventId danger)
    {
        if (!Holds(danger))
            _dangers.Add(danger);
    }

    /// <summary>Ends an event's danger, if it was open.</summary>
    public bool Release(DeviceEventId danger) => _dangers.Remove(danger);

    /// <summary>Adds an authorised request as a cause.</summary>
    public void Open(AlertRequestId request) => _requests.Add(request);

    /// <summary>Ends a request's cause, if it was open.</summary>
    public bool Release(AlertRequestId request) => _requests.Remove(request);
}

using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Service.Control.Events;

/// <summary>
/// The alert requests the board has cleared, so a request that arrives after its own clear can't open Alert. It is
/// its own store, handed to the ledger, and today it lives in memory: a ledger made again over it keeps its markers,
/// but a restart of the process does not.
/// </summary>
/// <remarks>
/// An Idempotent Receiver's memory of what it has seen, kept apart from the ledger so the place it is kept can
/// change, to a file bounded by the board's epoch, without the ledger's rules changing with it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ClosedRequests
{
    private readonly HashSet<AlertRequestId> _closed = [];

    /// <summary>Whether the board has cleared this request.</summary>
    public bool IsClosed(AlertRequestId request) => _closed.Contains(request);

    /// <summary>Marks the request cleared, for good; marking it again changes nothing.</summary>
    public void Close(AlertRequestId request) => _closed.Add(request);
}

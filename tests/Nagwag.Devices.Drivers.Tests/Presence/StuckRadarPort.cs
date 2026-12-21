using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// A radar port whose one link hangs on everything: a read never answers, whatever its token says, and a close never
/// finishes, as a serial adapter that has locked up. It says when it was opened and when a close was asked.
/// </summary>
internal sealed class StuckRadarPort : IRadarSerialPort, IRadarConnection
{
    private readonly TaskCompletionSource _never = new();
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _closeAsked = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once the link was opened.</summary>
    public Task Opened => _opened.Task;

    /// <summary>Done once someone asked the link to close.</summary>
    public Task CloseAsked => _closeAsked.Task;

    /// <summary>Gives its one link, which is itself.</summary>
    public Task<IRadarConnection> OpenAsync(CancellationToken cancellationToken)
    {
        _opened.TrySetResult();
        return Task.FromResult<IRadarConnection>(this);
    }

    /// <summary>Never answers.</summary>
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        await _never.Task;
        return 0;
    }

    /// <summary>Notes that a close was asked, and never finishes it.</summary>
    public ValueTask DisposeAsync()
    {
        _closeAsked.TrySetResult();
        return new ValueTask(_never.Task);
    }
}

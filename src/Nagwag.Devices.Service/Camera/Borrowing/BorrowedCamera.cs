namespace Nagwag.Devices.Service.Camera.Borrowing;

/// <summary>
/// The camera, borrowed for one photo with settings of its own: whoever has it stops when its token says so, and can
/// tell afterwards whether that was to give way to a job that comes first.
/// </summary>
public sealed class BorrowedCamera : IDisposable
{
    // Never disposed, since a job may call it off just as its photo ends. It holds no timer, so nothing is left behind.
    private readonly CancellationTokenSource _calledOff = new();
    private readonly CancellationTokenSource _joined;

    /// <summary>The camera, lent to this call for as long as the state it was let in under lasts.</summary>
    internal BorrowedCamera(CancellationToken callToken, CancellationToken lease) =>
        _joined = CancellationTokenSource.CreateLinkedTokenSource(callToken, lease, _calledOff.Token);

    /// <summary>Ends with the call, with its state, or when the camera is needed.</summary>
    public CancellationToken Token => _joined.Token;

    /// <summary>Whether another job called this photo off.</summary>
    public bool HasGivenWay => _calledOff.IsCancellationRequested;

    /// <summary>Lets go of the call's token and its state's lease.</summary>
    public void Dispose() => _joined.Dispose();

    /// <summary>
    /// Calls the photo off, and never waits for it to stop. A second time, or after its end, it does nothing.
    /// </summary>
    internal void CallOff()
    {
        // What was registered on the token runs on another thread, so nothing slow there holds up the job that waits.
        _ = _calledOff.CancelAsync();
    }
}

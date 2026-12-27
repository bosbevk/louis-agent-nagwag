using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Camera.Heat;

/// <summary>
/// The switch of the camera's power, with no camera. It is off, as a resting camera's is, until a test shows it
/// otherwise, and a test can make it refuse, fail or hang.
/// </summary>
/// <remarks>
/// Fowler's fake, at the switch's port, so the reader that will stand over the real one runs over it unchanged.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendCameraPower : ICameraPower
{
    private readonly Lock _gate = new();
    private CameraPowerStatus _shown = CameraPowerStatus.Off;
    private bool _readsFail;
    private HungCall? _hungRead;
    private int _startedReads;

    /// <summary>How many reads it was asked for, one that hangs included.</summary>
    public int StartedReads
    {
        get
        {
            lock (_gate)
                return _startedReads;
        }
    }

    /// <inheritdoc />
    public Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken)
    {
        // Not under the gate, so a test can still switch it while a read hangs.
        Begin()?.Wait();

        return Task.FromResult(Answer());
    }

    /// <summary>Shows it on or off from now on, or neither, as a switch that can't be read does.</summary>
    public void Show(CameraPowerStatus status)
    {
        lock (_gate) (_shown, _readsFail) = (status, false);
    }

    /// <summary>Makes every read throw, as nobody expects of it, until it is shown again.</summary>
    public void FailReads()
    {
        lock (_gate) _readsFail = true;
    }

    /// <summary>
    /// Makes the next read hold its caller's thread until the test lets it go, whatever its token says, as one that is
    /// stuck in the kernel would.
    /// </summary>
    public HungCall HangRead()
    {
        var hung = new HungCall();
        lock (_gate) _hungRead = hung;

        return hung;
    }

    /// <summary>Counts one more read, and takes the hang meant for it, so it holds only one.</summary>
    private HungCall? Begin()
    {
        lock (_gate)
        {
            _startedReads++;
            var hung = _hungRead;
            _hungRead = null;

            return hung;
        }
    }

    /// <summary>Answers one read, with what it was last shown.</summary>
    private CameraPowerStatus Answer()
    {
        lock (_gate)
            return _readsFail ? throw new IOException() : _shown;
    }
}

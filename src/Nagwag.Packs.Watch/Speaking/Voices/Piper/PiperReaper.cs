using System.ComponentModel;

namespace Nagwag.Packs.Watch.Speaking.Voices.Piper;

/// <summary>Ends a Piper and sees it gone, or keeps one that won't go, so no other is started beside it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
internal sealed class PiperReaper(TimeSpan reapBound, TimeProvider clock) : IDisposable
{
    private readonly Lock _gate = new();
    private bool _isLetGo;
    private IPiperChild? _kept;

    /// <summary>Whether one that couldn't be ended may still run. One seen gone is let go of.</summary>
    public bool HoldsAChild
    {
        get
        {
            lock (_gate)
            {
                if (_kept is null) return false;
                try
                {
                    if (!_kept.HasExited) return true;
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
                {
                    // The system couldn't confirm its exit, so another Piper must wait.
                    return true;
                }

                _kept.Dispose();
                _kept = null;
                return false;
            }
        }
    }

    /// <summary>Ends this one and says whether it was gone in time. One that wasn't is kept.</summary>
    public async Task<bool> EndAsync(IPiperChild child)
    {
        // The time starts before the kill, so one that shrugs it off is never waited for any longer.
        using var bound = new CancellationTokenSource(reapBound, clock);
        try
        {
            child.Kill();
            await child.WaitForExitAsync(bound.Token);
        }
        catch (Exception)
        {
            // Out of time, or the system couldn't say. Nobody saw it go, so it may still run.
            Keep(child);
            return false;
        }

        child.Dispose();
        return true;
    }

    /// <summary>Lets go of the one it kept.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _isLetGo = true;
            _kept?.Dispose();
            _kept = null;
        }
    }

    /// <summary>
    /// Holds on to one that wouldn't go. Once the reaper is let go of nobody would look, so it isn't kept.
    /// </summary>
    private void Keep(IPiperChild child)
    {
        lock (_gate)
        {
            if (_isLetGo) child.Dispose();
            else _kept = child;
        }
    }
}

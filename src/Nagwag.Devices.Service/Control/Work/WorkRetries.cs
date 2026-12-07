namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// How long a state's work rests before it is tried again after a failure: 1, 2 and then 4 seconds. The fourth
/// failure earns no pause, so the work is held until the state changes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public static class WorkRetries
{
    /// <summary>The pause after each failure that is tried again, in order.</summary>
    private static readonly TimeSpan[] Pauses =
        [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];

    /// <summary>The pause after this many failures in a row, or none once the work should be held.</summary>
    public static bool TryFindPause(int failures, out TimeSpan pause)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(failures);

        pause = failures <= Pauses.Length ? Pauses[failures - 1] : TimeSpan.Zero;
        return failures <= Pauses.Length;
    }
}

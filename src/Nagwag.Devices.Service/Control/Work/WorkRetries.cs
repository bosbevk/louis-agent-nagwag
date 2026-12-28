namespace Nagwag.Devices.Service.Control.Work;

/// <summary>
/// How long a state's work rests before it is tried again after a failure: 1, 2 and then 4 seconds, and 4 for every
/// try after those. Once it has been tried again as often as it may, the work is held until the state changes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public static class WorkRetries
{
    /// <summary>The pause after each failure, in order, the last standing for every one after it.</summary>
    private static readonly TimeSpan[] Pauses =
        [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];

    /// <summary>
    /// The pause after this many failures in a row, or none once the work, tried again this often, should be held.
    /// </summary>
    public static bool TryFindPause(int failures, int triesAgain, out TimeSpan pause)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(failures);

        bool isTriedAgain = failures <= triesAgain;
        pause = isTriedAgain ? Pauses[Math.Min(failures, Pauses.Length) - 1] : TimeSpan.Zero;
        return isTriedAgain;
    }
}

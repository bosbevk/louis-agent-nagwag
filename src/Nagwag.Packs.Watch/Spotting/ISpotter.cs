using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting;

/// <summary>
/// Draws boxes round the people and animals on one photo. An answer with no box says only that none was found, never
/// that nobody is there.
/// </summary>
/// <remarks>
/// Strategy: each way of finding boxes is one of these, so whoever asks never knows which one it has, and the limits
/// on time and on how many look at once are written once, round any of them.
/// </remarks>
public interface ISpotter
{
    /// <summary>
    /// What it found on this photo. It may throw when it can't look, and a caller who calls it off gets
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken);

    /// <summary>
    /// Forgets what earlier photos showed, for a new watch or a camera that was turned. It never waits for a look, and
    /// one that keeps nothing between photos has nothing to do; one round another passes it on.
    /// </summary>
    void Forget()
    {
    }
}

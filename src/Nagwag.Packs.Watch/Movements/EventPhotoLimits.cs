namespace Nagwag.Packs.Watch.Movements;

/// <summary>How often a photo may open by itself, and how long one may keep others waiting.</summary>
/// <param name="Between">The least time from one that opened to the next movement that may bring another.</param>
/// <param name="Time">
/// How long one may take in all, from waiting for its turn to the whole picture. With <paramref name="LetGo"/> it
/// stays under the 10 seconds after which the Eye by default calls its camera broken, so a photo a person asked for
/// meets a camera let go, not one called broken. It is well under what theirs gets, so theirs still comes after it.
/// </param>
/// <param name="LetGo">
/// How long the Eye has to let its camera go once one was given up, before the next photo is asked for.
/// </param>
/// <param name="End">The longest the end waits for one that hangs, such as a disk that no longer answers.</param>
public sealed record EventPhotoLimits(TimeSpan Between, TimeSpan Time, TimeSpan LetGo, TimeSpan End)
{
    /// <summary>The limits a program runs with.</summary>
    public static EventPhotoLimits Default { get; } = new(
        Between: TimeSpan.FromMinutes(1),
        Time: TimeSpan.FromSeconds(8),
        LetGo: TimeSpan.FromSeconds(1),
        End: TimeSpan.FromSeconds(1));
}

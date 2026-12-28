using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Movements;

/// <summary>
/// How often a photo may open by itself, how long the Eye has to open its event for one, and how long one may keep
/// others waiting.
/// </summary>
/// <param name="Between">
/// The least time from the end of one the camera was asked for to the next movement that may bring another.
/// </param>
/// <param name="LookEvery">How long to wait before looking again whether the Eye has opened its event.</param>
/// <param name="LookFor">
/// How long after a movement was heard to go on looking for its event. The Eye notices by rules of its own, so its
/// event may come a little after the movement was heard here.
/// </param>
/// <param name="Time">
/// How long one may take in all, from waiting for its turn to the whole picture. With <paramref name="LetGo"/> it
/// stays under the 10 seconds after which the Eye by default calls its camera broken, so a photo a person asked for
/// meets a camera let go, not one called broken. It is well under what theirs gets, so theirs still comes after it.
/// </param>
/// <param name="LetGo">
/// How long the Eye has to let its camera go once one was given up, before the next photo is asked for.
/// </param>
/// <param name="End">The longest the end waits for one that hangs, such as a disk that no longer answers.</param>
public sealed record EventPhotoLimits(TimeSpan Between, TimeSpan LookEvery, TimeSpan LookFor, TimeSpan Time,
    TimeSpan LetGo, TimeSpan End)
{
    /// <summary>
    /// The limits a program runs with. The first three are a person's to set; the rest are held to the Eye's own
    /// deadline and to how fast a chat has to end.
    /// </summary>
    public static EventPhotoLimits Default { get; } = new(
        Between: TimeSpan.FromMinutes(1),
        LookEvery: TimeSpan.FromSeconds(1),
        LookFor: TimeSpan.FromSeconds(3),
        Time: TimeSpan.FromSeconds(8),
        LetGo: TimeSpan.FromSeconds(1),
        End: TimeSpan.FromSeconds(1));

    /// <summary>How short or long a person may make the time between two.</summary>
    public static AllowedRange<TimeSpan> BetweenRange { get; } =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10));

    /// <summary>The bounds of the wait before the next look.</summary>
    public static AllowedRange<TimeSpan> LookEveryRange { get; } =
        new(TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(2));

    /// <summary>The bounds of how long to go on looking.</summary>
    public static AllowedRange<TimeSpan> LookForRange { get; } =
        new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10));
}

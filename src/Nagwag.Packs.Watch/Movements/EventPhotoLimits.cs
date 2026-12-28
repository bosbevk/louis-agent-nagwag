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
/// <param name="UntilAsked">
/// How long one may take until the camera is asked: its turn, the look at the Eye and the opening of the connection. It
/// begins again before each ask, and is part of how long a person's own photo may have to wait for its turn.
/// </param>
/// <param name="Try">How long one ask and its fetch may take together, from the ask to the whole picture.</param>
/// <param name="End">The longest the end waits for one that hangs, such as a disk that no longer answers.</param>
public sealed record EventPhotoLimits(TimeSpan Between, TimeSpan LookEvery, TimeSpan LookFor, TimeSpan UntilAsked,
    TimeSpan Try, TimeSpan End)
{
    /// <summary>
    /// The limits a program runs with. The first three are a person's to set; the rest are held to how long a person
    /// may have to wait for their own photo and to how fast a chat has to end.
    /// </summary>
    public static EventPhotoLimits Default { get; } = new(
        Between: TimeSpan.FromMinutes(1),
        LookEvery: TimeSpan.FromSeconds(1),
        LookFor: TimeSpan.FromSeconds(3),
        UntilAsked: TimeSpan.FromSeconds(8),
        Try: TimeSpan.FromSeconds(15),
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

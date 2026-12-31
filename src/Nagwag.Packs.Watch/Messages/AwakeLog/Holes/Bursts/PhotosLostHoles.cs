namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;

/// <summary>
/// When the ordinary photo before a burst was taken, in UTC as ISO 8601, how many photos the Eye had none of and why,
/// in fixed words, and how many went to no model since newer ones came.
/// </summary>
public sealed record PhotosLostHoles(string PhotoAtUtc, long Missing, string Why, int LeftOut);

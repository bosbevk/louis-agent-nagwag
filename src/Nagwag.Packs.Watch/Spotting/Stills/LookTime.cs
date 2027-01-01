namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>When the spotter began with a photo, and how long it was at it.</summary>
/// <param name="BeganAt">When, on the steady clock.</param>
/// <param name="Took">How long, without the wait behind somebody else's look.</param>
internal readonly record struct LookTime(long BeganAt, TimeSpan Took);

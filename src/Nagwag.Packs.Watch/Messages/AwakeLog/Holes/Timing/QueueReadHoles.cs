namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Timing;

/// <summary>What one read of the Eye's queue brought, and how long it took.</summary>
/// <param name="Photos">How many photos came.</param>
/// <param name="Bytes">What they weigh together.</param>
/// <param name="Milliseconds">How long the read took.</param>
/// <param name="Newest">How old the newest of them was once it was here, in milliseconds, or that none came.</param>
/// <param name="Camera">Whether the camera was open or closed when something moved, as far as the watch knows.</param>
public sealed record QueueReadHoles(int Photos, long Bytes, long Milliseconds, string Newest, string Camera);

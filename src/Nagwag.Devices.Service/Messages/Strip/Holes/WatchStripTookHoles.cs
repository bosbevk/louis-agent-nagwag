namespace Nagwag.Devices.Service.Messages.Strip.Holes;

/// <summary>
/// How many milliseconds a watch's photo waited for its strip to be drawn, how many got one since the start, and how
/// many were lost for want of one.
/// </summary>
public sealed record WatchStripTookHoles(long Took, long Drawn, long Lost);

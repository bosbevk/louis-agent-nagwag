namespace Nagwag.Devices.Service.Messages.Settings.Holes.Feed;

/// <summary>
/// A start refused for a stop's deadline the open camera's program may pass while it ends: the deadline by its key, and
/// the longest that ending may take, with the end of the watch over the camera's heat.
/// </summary>
public sealed record EndingOutlastsStopHoles(string DeadlineKey, TimeSpan Deadline, TimeSpan Longest);

namespace Nagwag.Devices.Service.Messages.Settings.Holes.Feed;

/// <summary>
/// A start refused for a deadline a camera that is kept open may pass while it proves itself: the deadline by its key,
/// and the longest that proof may take, with the waits before it and the ending of its program after it.
/// </summary>
public sealed record OpeningOutlastsDeadlineHoles(string DeadlineKey, TimeSpan Deadline, TimeSpan Longest);

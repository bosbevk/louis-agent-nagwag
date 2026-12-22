namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>
/// A start refused for a deadline a working camera may pass: the deadline and the still's time, each by its key, and
/// the longest that still may hold its caller.
/// </summary>
public sealed record StillOutlastsDeadlineHoles(
    string DeadlineKey,
    TimeSpan Deadline,
    string TimeoutKey,
    TimeSpan Timeout,
    TimeSpan Longest);

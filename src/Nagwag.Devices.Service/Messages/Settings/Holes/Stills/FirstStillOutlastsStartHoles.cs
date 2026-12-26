namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>
/// A start refused for a deadline the camera's first still may pass: the deadline and the still's time, each by its
/// key, and the longest that still may hold the start, the wait for an older camera program included.
/// </summary>
public sealed record FirstStillOutlastsStartHoles(
    string DeadlineKey,
    TimeSpan Deadline,
    string TimeoutKey,
    TimeSpan Timeout,
    TimeSpan Longest);

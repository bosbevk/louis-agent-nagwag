namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>
/// A start refused for a stop's deadline a stuck still may pass: the deadline by its key, and the longest that still
/// may take to be cleaned up.
/// </summary>
public sealed record StillOutlastsStopHoles(string DeadlineKey, TimeSpan Deadline, TimeSpan Longest);

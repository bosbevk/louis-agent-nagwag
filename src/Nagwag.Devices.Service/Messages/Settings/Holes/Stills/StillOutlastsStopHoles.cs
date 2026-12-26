namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>
/// A start refused for a stop's deadline a still under way may pass: the deadline by its key, and the longest any still
/// may take, the clean-up of a stuck one included.
/// </summary>
public sealed record StillOutlastsStopHoles(string DeadlineKey, TimeSpan Deadline, TimeSpan Longest);

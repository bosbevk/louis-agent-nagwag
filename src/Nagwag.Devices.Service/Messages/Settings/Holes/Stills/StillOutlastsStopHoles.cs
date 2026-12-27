namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>
/// A start refused for a stop's deadline a still under way may pass: the deadline by its key, and the longest such a
/// stop may take, with the clean-up of a stuck still and the end of the watch over the camera's heat.
/// </summary>
public sealed record StillOutlastsStopHoles(string DeadlineKey, TimeSpan Deadline, TimeSpan Longest);

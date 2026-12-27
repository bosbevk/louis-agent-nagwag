namespace Nagwag.Devices.Service.Messages.Settings.Ranges.Holes;

/// <summary>A setting's key and value, and the two ends of the range it missed.</summary>
public sealed record SettingOutsideRangeHoles(string Key, object Value, object Least, object Most);

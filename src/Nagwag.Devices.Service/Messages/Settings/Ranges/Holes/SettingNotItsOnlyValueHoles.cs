namespace Nagwag.Devices.Service.Messages.Settings.Ranges.Holes;

/// <summary>A setting's key and value, and the one value it may be.</summary>
public sealed record SettingNotItsOnlyValueHoles(string Key, object Value, object Only);

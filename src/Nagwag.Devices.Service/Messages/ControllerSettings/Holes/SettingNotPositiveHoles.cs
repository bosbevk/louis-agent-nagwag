namespace Nagwag.Devices.Service.Messages.ControllerSettings.Holes;

/// <summary>
/// A start refused for a controller number of zero or less: the setting's name, and its value as written.
/// </summary>
public sealed record SettingNotPositiveHoles(string Setting, string Value);

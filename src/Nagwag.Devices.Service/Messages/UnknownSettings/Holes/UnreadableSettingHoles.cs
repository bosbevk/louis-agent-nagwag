namespace Nagwag.Devices.Service.Messages.UnknownSettings.Holes;

/// <summary>A start refused for a setting nothing can read: its whole key.</summary>
public sealed record UnreadableSettingHoles(string Key);

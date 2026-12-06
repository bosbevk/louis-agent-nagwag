namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>A start refused for a setting that would open an address: the setting's key.</summary>
public sealed record OpeningSettingHoles(string Key);

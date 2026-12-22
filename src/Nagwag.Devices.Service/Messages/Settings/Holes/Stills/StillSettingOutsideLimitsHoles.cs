namespace Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

/// <summary>A start refused for a still's setting outside the camera's own limits: its key.</summary>
public sealed record StillSettingOutsideLimitsHoles(string Key);

namespace Nagwag.Devices.Service.Messages.Settings.Holes.Feed;

/// <summary>A start refused for a setting a camera that is kept open can't take: its key.</summary>
public sealed record FeedSettingOutsideLimitsHoles(string Key);

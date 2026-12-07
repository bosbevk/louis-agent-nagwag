namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>
/// A start refused for a capability none of whose parts was given: those parts, as "radar or heat_sensor".
/// </summary>
public sealed record RequiredCapabilityMissingHoles(string Parts);

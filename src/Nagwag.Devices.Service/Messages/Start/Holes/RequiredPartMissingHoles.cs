namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>
/// A start refused for a part the device needs that wasn't given: the part, by the name it travels by.
/// </summary>
public sealed record RequiredPartMissingHoles(string Part);

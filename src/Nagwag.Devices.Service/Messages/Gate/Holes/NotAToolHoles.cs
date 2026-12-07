namespace Nagwag.Devices.Service.Messages.Gate.Holes;

/// <summary>A call for a name that isn't one of the device's tools: the name as it came.</summary>
public sealed record NotAToolHoles(string Tool);

namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>A start refused for a device id that isn't a plain name: the id as set.</summary>
public sealed record DeviceIdNotPlainHoles(string Id);

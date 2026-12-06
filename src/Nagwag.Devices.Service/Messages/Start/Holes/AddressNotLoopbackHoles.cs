namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>A start stopped because the server listened beyond this machine: the address it listened on.</summary>
public sealed record AddressNotLoopbackHoles(string Address);

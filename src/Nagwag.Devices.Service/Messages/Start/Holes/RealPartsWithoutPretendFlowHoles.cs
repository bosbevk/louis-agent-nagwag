namespace Nagwag.Devices.Service.Messages.Start.Holes;

/// <summary>A build refused for real drivers beside another flow: their parts' wire names, joined.</summary>
public sealed record RealPartsWithoutPretendFlowHoles(string Parts);

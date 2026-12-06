namespace Nagwag.Devices.Service.Messages.Speech.Holes;

/// <summary>A sentence cut off at the deadline: how many seconds it had spoken.</summary>
public sealed record CutOffHoles(int Seconds);

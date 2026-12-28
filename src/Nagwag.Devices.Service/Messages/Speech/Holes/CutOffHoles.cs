namespace Nagwag.Devices.Service.Messages.Speech.Holes;

/// <summary>An utterance cut off at the deadline: how many seconds it had spoken.</summary>
public sealed record CutOffHoles(double Seconds);

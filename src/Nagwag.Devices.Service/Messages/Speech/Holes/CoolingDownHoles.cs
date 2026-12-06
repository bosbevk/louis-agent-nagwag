namespace Nagwag.Devices.Service.Messages.Speech.Holes;

/// <summary>An utterance refused while the speaker rests: the whole seconds left, rounded up.</summary>
public sealed record CoolingDownHoles(int SecondsLeft);

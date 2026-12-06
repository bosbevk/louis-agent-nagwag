namespace Nagwag.Devices.Service.Messages.Speech.Holes;

/// <summary>A sentence refused while the speaker rests: the whole seconds left, rounded up.</summary>
public sealed record CoolingDownHoles(int SecondsLeft);

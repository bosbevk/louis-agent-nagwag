namespace Nagwag.Devices.Service.Messages.TimedOut.Holes;

/// <summary>The parts a call was refused for, while an earlier call to them still runs past its deadline.</summary>
public sealed record CallRefusedWhileOverdueHoles(string Parts);

namespace Nagwag.Bench.AlertEye.Messages.Holes;

/// <summary>One order the head got: which one it was, and where it was sent, in degrees.</summary>
public sealed record OrderHoles(int Number, int Pan, int Tilt);

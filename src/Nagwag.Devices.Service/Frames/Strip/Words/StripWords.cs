namespace Nagwag.Devices.Service.Frames.Strip.Words;

/// <summary>What the strip says beside its name: when the photo was taken, and whether the camera is pretend.</summary>
public sealed record StripWords(string TakenAt, bool IsPretend);

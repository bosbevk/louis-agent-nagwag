namespace Nagwag.Devices.Service.Messages.Strip.Holes;

/// <summary>A strip that couldn't be drawn: the kind of error, never its words, which may tell of it.</summary>
public sealed record StripFailedHoles(string Error);

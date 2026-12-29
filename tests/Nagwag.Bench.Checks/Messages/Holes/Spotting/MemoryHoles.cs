namespace Nagwag.Bench.Checks.Messages.Holes.Spotting;

/// <summary>The program's private memory after so many photos, and .NET's own objects in it, in megabytes.</summary>
public sealed record MemoryHoles(long Photos, long Private, long Managed);

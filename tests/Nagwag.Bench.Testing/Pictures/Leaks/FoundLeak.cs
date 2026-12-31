namespace Nagwag.Bench.Testing.Pictures.Leaks;

/// <summary>One thing of a photo that was found, and in which part of the request.</summary>
public sealed record FoundLeak(string Part, PhotoLeak Leak);

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>Where the photos of a watch come from.</summary>
/// <param name="OpenAsync">Opens a line to the Eye.</param>
/// <param name="NumberNext">Gives the next photo its place among all this chat had of the camera.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record StreamSource(Func<CancellationToken, Task<IWatchLine>> OpenAsync, Func<long> NumberNext);

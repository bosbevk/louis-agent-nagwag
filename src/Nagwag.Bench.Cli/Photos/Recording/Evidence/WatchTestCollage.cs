using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Photos.Recording.Evidence;

/// <summary>
/// The collage used in an action request, none when its photos went one by one, the originals in their order, and any
/// failure.
/// </summary>
internal sealed record WatchTestCollage(string? Collage, IReadOnlyList<WatchTestTile> Prior, ReadingFailure? Failure);

using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Photos.Recording.Evidence;

/// <summary>The image used in an action request, its originals in tile order, and any failure.</summary>
internal sealed record WatchTestCollage(string Collage, IReadOnlyList<WatchTestTile> Prior, ReadingFailure? Failure);

namespace Nagwag.Bench.Cli.Photos.Recording.Evidence;

/// <summary>The number drawn above a tile and the original still it refers to in the test index.</summary>
internal sealed record WatchTestTile(long CaptureSequence, long TileNumber);

namespace Nagwag.Bench.Cli.Photos.Recording.Evidence;

/// <summary>One JPEG to publish beside the test index that names it.</summary>
internal sealed record WatchTestImage(string FileName, ReadOnlyMemory<byte> Jpeg);

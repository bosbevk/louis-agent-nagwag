using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>A zip file a person fetched, and which files are taken out of it.</summary>
/// <param name="Path">Where the person has it.</param>
/// <param name="Sha256">The SHA-256 of the one we know, in small letters.</param>
/// <param name="Inside">Where in it the files are, in the zip's own way of writing it.</param>
/// <param name="Files">The files.</param>
public sealed record UnpackSource(string Path, string Sha256, string Inside, IReadOnlyList<PinnedFile> Files);

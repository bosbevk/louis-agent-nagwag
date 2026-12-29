namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>One file we know to the byte: its name, its length and its SHA-256 in small letters.</summary>
public sealed record PinnedFile(string Name, long Length, string Sha256);
